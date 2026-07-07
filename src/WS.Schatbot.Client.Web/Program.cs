using Microsoft.AspNetCore.Components.Authorization;
using NLog;
using NLog.Extensions.Logging;
using WS.Schatbot.Client.Web.Areas.Admin.Logic;
using WS.Schatbot.Client.Web.Areas.Admin.Repository;
using WS.Schatbot.Client.Web.Areas.Auth.Repository;
using WS.Schatbot.Client.Web.Areas.Chat.Logic;
using WS.Schatbot.Client.Web.Areas.Chat.Repository;
using WS.Schatbot.Client.Web.Areas.Employee.Repository;
using WS.Schatbot.Client.Web.Areas.KnowledgeBase.Logic;
using WS.Schatbot.Client.Web.Areas.KnowledgeBase.Repository;
using WS.Schatbot.Client.Web.Areas.Ticket.Logic;
using WS.Schatbot.Client.Web.Areas.Ticket.Repository;
using WS.Schatbot.Client.Web.Components;
using WS.Schatbot.Client.Web.Services;

var logger = LogManager.GetCurrentClassLogger();

try
{
    logger.Info("Starting WS.Schatbot.Client.Web");

    var builder = WebApplication.CreateBuilder(args);

    builder.Logging.ClearProviders();
    builder.Logging.AddNLog();

    builder.Services.AddRazorComponents()
        .AddInteractiveServerComponents();

    builder.Services.AddScoped<AuthService>();
    builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<AuthService>());
    builder.Services.AddScoped<AuthorizedHttpClient>();
    builder.Services.AddScoped<LanguageService>();
    builder.Services.AddCascadingAuthenticationState();
    builder.Services.AddAuthorizationCore();

    builder.Services.AddHttpClient("SchatbotApi", client =>
    {
        client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7000/");
    });

    // Repositories
    builder.Services.AddScoped<IAuthRepository, AuthRepository>();
    builder.Services.AddScoped<IChatRepository, ChatRepository>();
    builder.Services.AddScoped<ITicketRepository, TicketRepository>();
    builder.Services.AddScoped<IKnowledgeBaseRepository, KnowledgeBaseRepository>();
    builder.Services.AddScoped<IAdminRepository, AdminRepository>();
    builder.Services.AddScoped<IRagDocumentRepository, RagDocumentRepository>();
    builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();

    // Logic
    builder.Services.AddScoped<ChatPageLogic>();
    builder.Services.AddScoped<TicketPageLogic>();
    builder.Services.AddScoped<KnowledgeBasePageLogic>();
    builder.Services.AddScoped<AdminPageLogic>();
    builder.Services.AddScoped<SystemPromptPageLogic>();
    builder.Services.AddScoped<RagDocumentPageLogic>();

    // State
    builder.Services.AddScoped<UserStateService>();
    builder.Services.AddScoped<ToastService>();

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseAntiforgery();

    app.MapRazorComponents<App>()
        .AddInteractiveServerRenderMode()
        .AllowAnonymous();

    logger.Info("WS.Schatbot.Client.Web startup complete");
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
