using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using NLog;
using NLog.Web;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Hubs;
using WS.Schatbot.Service.Web.Logic.Auth;
using WS.Schatbot.Service.Web.Logic.Chat;
using WS.Schatbot.Service.Web.Logic.Chat.Tools;
using WS.Schatbot.Service.Web.Logic.Products;
using WS.Schatbot.Service.Web.Logic.KnowledgeBase;
using WS.Schatbot.Service.Web.Logic.Ticket;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Logic.User;
using WS.Schatbot.Service.Web.Mapper;
using WS.Schatbot.Service.Web.Middleware;
using WS.Schatbot.Service.Web.Model.User;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Repository.FileStorage;
using WS.Schatbot.Service.Web.Repository.VectorStore;
using WS.Schatbot.Service.Web.Services;
using WS.Schatbot.Service.Web.Services.Email;
using Minio;
using Qdrant.Client;

var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

try
{
    logger.Info("Starting WS.Schatbot.Service.Web");

    // Load .env — search CWD first, then walk up to solution root
    var dir = Directory.GetCurrentDirectory();
    string? envFile = null;
    for (var d = new DirectoryInfo(dir); d != null; d = d.Parent)
    {
        var candidate = Path.Combine(d.FullName, ".env");
        if (File.Exists(candidate)) { envFile = candidate; break; }
    }
    if (envFile != null)
        DotNetEnv.Env.NoClobber().Load(envFile);

    var builder = WebApplication.CreateBuilder(args);

    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    // Configuration binding
    builder.Services.Configure<AppSettings>(builder.Configuration.GetSection(AppSettings.SectionName));
    builder.Services.AddOptions<OpenAiSettings>()
        .Bind(builder.Configuration.GetSection(OpenAiSettings.SectionName))
        .Validate(settings =>
            !string.IsNullOrWhiteSpace(settings.ApiKey) &&
            !settings.ApiKey.StartsWith("ENC[", StringComparison.Ordinal),
            "OpenAI:ApiKey must be set via user secrets or environment variables.")
        .ValidateOnStart();
    builder.Services.Configure<RagSettings>(builder.Configuration.GetSection(RagSettings.SectionName));
    builder.Services.Configure<RateLimitSettings>(builder.Configuration.GetSection(RateLimitSettings.SectionName));
    builder.Services.Configure<MaintenanceSettings>(builder.Configuration.GetSection(MaintenanceSettings.SectionName));

    // Caching
    builder.Services.AddMemoryCache();

    // Database
    builder.Services.AddDbContext<SchatbotDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

    // Authentication — JWT Bearer
    builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));
    builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection(SmtpSettings.SectionName));

    var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                NameClaimType = ClaimTypes.Email
            };
            // Allow JWT via SignalR query string
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    var accessToken = context.Request.Query["access_token"];
                    var path = context.HttpContext.Request.Path;
                    if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                        context.Token = accessToken;
                    return Task.CompletedTask;
                }
            };
        });
    builder.Services.AddAuthorization();

    // Claims transformation — adds "Admin" role claim from DB
    builder.Services.AddTransient<IClaimsTransformation, AdminClaimsTransformer>();

    // Stream cancellation
    builder.Services.AddSingleton<StreamCancellationService>();

    // Background services
    builder.Services.AddHostedService<ChatSessionCleanupService>();

    // Rate limiting (per authenticated user, falling back to IP)
    var rateLimitSettings = builder.Configuration.GetSection(RateLimitSettings.SectionName).Get<RateLimitSettings>() ?? new RateLimitSettings();
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        options.AddPolicy("chat-message", context =>
            RateLimitPartition.GetSlidingWindowLimiter(
                partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                factory: _ => new SlidingWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    PermitLimit = rateLimitSettings.ChatMessagePermitsPerMinute,
                    QueueLimit = 0
                }
            )
        );

        options.AddPolicy("ticket-create", context =>
            RateLimitPartition.GetSlidingWindowLimiter(
                partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                factory: _ => new SlidingWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    PermitLimit = rateLimitSettings.TicketCreatePermitsPerMinute,
                    QueueLimit = 0
                }
            )
        );

        options.AddPolicy("ai-classify", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    Window = TimeSpan.FromMinutes(1),
                    PermitLimit = rateLimitSettings.ClassifyPermitsPerMinute,
                    QueueLimit = 0
                }
            )
        );
    });

    // Localization — supports `de` (default) and `en`. Source order: Accept-Language
    // header → ?culture=… query string → .AspNetCore.Culture cookie.
    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        var cultures = new[] { new CultureInfo("de"), new CultureInfo("en") };
        options.DefaultRequestCulture = new RequestCulture("de");
        options.SupportedCultures = cultures;
        options.SupportedUICultures = cultures;
        options.RequestCultureProviders =
        [
            new AcceptLanguageHeaderRequestCultureProvider(),
            new QueryStringRequestCultureProvider(),
            new CookieRequestCultureProvider()
        ];
    });

    // SignalR
    builder.Services.AddSignalR();

    // CORS
    var appSettings = builder.Configuration.GetSection(AppSettings.SectionName).Get<AppSettings>();
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins(appSettings?.AllowedCorsOrigins ?? Array.Empty<string>())
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // AutoMapper
    builder.Services.AddAutoMapper(typeof(MappingProfile));

    // Repositories
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IChatRepository, ChatRepository>();
    builder.Services.AddScoped<ITicketRepository, TicketRepository>();
    builder.Services.AddScoped<IKnowledgeBaseRepository, KnowledgeBaseRepository>();
    builder.Services.AddScoped<IUserRoleRepository, UserRoleRepository>();
    builder.Services.AddScoped<ISystemPromptRepository, SystemPromptRepository>();
    builder.Services.AddScoped<IOpenAiRepository, OpenAiRepository>();
    builder.Services.AddScoped<IEmbeddingRepository, EmbeddingRepository>();
    builder.Services.AddScoped<IRagDocumentRepository, RagDocumentRepository>();

    // Qdrant
    var ragSettings = builder.Configuration.GetSection(RagSettings.SectionName).Get<RagSettings>() ?? new RagSettings();
    builder.Services.AddSingleton(_ => new QdrantClient(ragSettings.QdrantHost, ragSettings.QdrantPort));
    builder.Services.AddScoped<IVectorStoreRepository, QdrantVectorStoreRepository>();

    // Minio
    builder.Services.AddSingleton<IMinioClient>(_ =>
        new MinioClient()
            .WithEndpoint(ragSettings.MinioEndpoint)
            .WithCredentials(ragSettings.MinioAccessKey, ragSettings.MinioSecretKey)
            .WithSSL(ragSettings.MinioUseSsl)
            .Build());
    builder.Services.AddScoped<IFileStorageRepository, MinioFileStorageRepository>();

    // Email
    builder.Services.AddScoped<IEmailService, EmailService>();

    // Logic
    builder.Services.AddScoped<IAuthLogic, AuthLogic>();
    builder.Services.AddScoped<IUserLogic, UserLogic>();
    builder.Services.AddScoped<IKnowledgeBaseLogic, KnowledgeBaseLogic>();
    builder.Services.AddScoped<ITicketLogic, TicketLogic>();
    builder.Services.AddScoped<IChatLogic, ChatLogic>();

    // Outbound HTTP for chat tools that hit external APIs (e.g. Open-Meteo weather).
    builder.Services.AddHttpClient();

    // Chat tools (model-callable). Add a new IChatTool implementation here to expose it.
    builder.Services.AddScoped<IChatTool, CreateTicketTool>();
    builder.Services.AddScoped<IChatTool, SearchKnowledgeBaseTool>();
    builder.Services.AddScoped<IChatTool, ListMyTicketsTool>();
    builder.Services.AddScoped<IChatTool, GetTicketTool>();
    builder.Services.AddScoped<IChatTool, UpdateTicketTool>();
    builder.Services.AddScoped<IChatTool, FindEmployeesTool>();
    builder.Services.AddScoped<IChatTool, GetCurrentDateTimeTool>();
    builder.Services.AddScoped<IChatTool, GetWeatherTool>();
    builder.Services.AddSingleton<IProductCatalog, ProductCatalog>();
    builder.Services.AddScoped<IChatTool, SearchProductsTool>();
    builder.Services.AddScoped<IChatToolRegistry, ChatToolRegistry>();
    builder.Services.AddScoped<ISystemPromptLogic, SystemPromptLogic>();
    builder.Services.AddScoped<IDocumentParser, DocumentParser>();
    builder.Services.AddScoped<ITextChunker, TextChunker>();
    builder.Services.AddScoped<IRagIngestionLogic, RagIngestionLogic>();
    builder.Services.AddScoped<IRagSearchLogic, RagSearchLogic>();

    // Health checks
    builder.Services.AddHealthChecks()
        .AddSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")!);

    // Swagger
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    builder.Services.AddControllers();

    var app = builder.Build();

    // Seed initial admins
    await SeedInitialAdminsAsync(app, appSettings?.InitialAdmins ?? Array.Empty<string>(), logger);

    // Ensure Qdrant collection exists (non-fatal if Qdrant is down)
    await EnsureQdrantCollectionAsync(app, logger);

    // Ensure Minio bucket exists (non-fatal if Minio is down)
    await EnsureMinioBucketAsync(app, logger);

    app.UseMiddleware<ExceptionMiddleware>();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseHttpsRedirection();
    app.UseRequestLocalization();
    app.UseCors();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseRateLimiter();
    app.MapControllers();
    app.MapHub<ChatHub>("/hubs/chat");
    app.MapHealthChecks("/health");

    logger.Info("WS.Schatbot.Service.Web startup complete");
    app.Run();
}
catch (Exception ex)
{
    logger.Fatal(ex, "Application terminated unexpectedly");
    throw;
}
finally
{
    LogManager.Shutdown();
}

static async Task SeedInitialAdminsAsync(WebApplication app, string[] initialAdmins, Logger logger)
{
    if (initialAdmins.Length == 0) return;

    try
    {
        using var scope = app.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IUserRoleRepository>();

        foreach (var userName in initialAdmins)
        {
            if (string.IsNullOrWhiteSpace(userName)) continue;

            var existing = await repository.GetByUserNameAsync(userName);
            if (existing is null)
            {
                await repository.CreateAsync(new UserRole
                {
                    UserName = userName,
                    Role = "Admin",
                    CreatedBy = "system"
                });
                logger.Info("Seeded initial admin: {UserName}", userName);
            }
        }
    }
    catch (Exception ex)
    {
        logger.Warn(ex, "Failed to seed initial admins (DB may not be ready yet)");
    }
}

static async Task EnsureQdrantCollectionAsync(WebApplication app, Logger logger)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var vectorStore = scope.ServiceProvider.GetRequiredService<IVectorStoreRepository>();
        await vectorStore.EnsureCollectionExistsAsync();
        logger.Info("Qdrant collection verified");
    }
    catch (Exception ex)
    {
        logger.Warn(ex, "Failed to initialize Qdrant collection (Qdrant may not be running)");
    }
}

static async Task EnsureMinioBucketAsync(WebApplication app, Logger logger)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var fileStorage = scope.ServiceProvider.GetRequiredService<IFileStorageRepository>();
        await fileStorage.EnsureBucketExistsAsync();
        logger.Info("Minio bucket verified");
    }
    catch (Exception ex)
    {
        logger.Warn(ex, "Failed to initialize Minio bucket (Minio may not be running)");
    }
}
