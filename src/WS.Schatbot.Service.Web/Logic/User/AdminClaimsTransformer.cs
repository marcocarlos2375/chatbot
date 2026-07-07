using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using WS.Schatbot.Service.Web.Repository.Database;

namespace WS.Schatbot.Service.Web.Logic.User;

public class AdminClaimsTransformer : IClaimsTransformation
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AdminClaimsTransformer> _logger;

    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public AdminClaimsTransformer(IServiceScopeFactory scopeFactory, IMemoryCache cache, ILogger<AdminClaimsTransformer> logger)
    {
        _scopeFactory = scopeFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
            return principal;

        var userName = principal.Identity.Name;
        if (string.IsNullOrEmpty(userName))
            return principal;

        if (principal.HasClaim(ClaimTypes.Role, "Admin"))
            return principal;

        try
        {
            var cacheKey = $"admin:{userName}";
            if (!_cache.TryGetValue(cacheKey, out bool isAdmin))
            {
                using var scope = _scopeFactory.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<IUserRoleRepository>();
                isAdmin = await repository.IsAdminAsync(userName);
                _cache.Set(cacheKey, isAdmin, new MemoryCacheEntryOptions
                {
                    SlidingExpiration = CacheDuration
                });
            }

            if (isAdmin)
            {
                var clonedIdentity = new ClaimsIdentity(principal.Identity);
                clonedIdentity.AddClaim(new Claim(ClaimTypes.Role, "Admin"));
                _logger.LogDebug("Added Admin claim for {UserName}", userName);
                return new ClaimsPrincipal(clonedIdentity);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to check admin status for {UserName}", userName);
        }

        return principal;
    }
}
