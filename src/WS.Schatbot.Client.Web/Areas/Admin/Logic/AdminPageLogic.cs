using WS.Schatbot.Client.Web.Areas.Admin.Model;
using WS.Schatbot.Client.Web.Areas.Admin.Repository;

namespace WS.Schatbot.Client.Web.Areas.Admin.Logic;

public class AdminPageLogic
{
    private readonly IAdminRepository _repository;
    private readonly ILogger<AdminPageLogic> _logger;

    public List<UserRoleViewModel> AdminUsers { get; } = new();
    public bool IsLoading { get; private set; }
    public string? ErrorMessage { get; private set; }
    public event Action? StateChanged;

    public AdminPageLogic(IAdminRepository repository, ILogger<AdminPageLogic> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        ErrorMessage = null;
        StateChanged?.Invoke();

        try
        {
            var dtos = await _repository.GetAdminsAsync(cancellationToken);
            AdminUsers.Clear();
            AdminUsers.AddRange(dtos.Select(d => new UserRoleViewModel
            {
                UserName = d.UserName,
                Role = d.Role,
                CreatedAt = d.CreatedAt
            }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load admin users");
            ErrorMessage = "Failed to load admin list.";
        }
        finally
        {
            IsLoading = false;
            StateChanged?.Invoke();
        }
    }

    public async Task SetAdminAsync(string userName, CancellationToken cancellationToken = default)
    {
        try
        {
            await _repository.SetAdminAsync(userName, cancellationToken);
            await LoadAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to grant admin to {UserName}", userName);
            ErrorMessage = $"Failed to grant admin to {userName}.";
            StateChanged?.Invoke();
        }
    }

    public async Task RevokeAdminAsync(string userName, CancellationToken cancellationToken = default)
    {
        try
        {
            await _repository.RevokeAdminAsync(userName, cancellationToken);
            AdminUsers.RemoveAll(u => u.UserName == userName);
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to revoke admin from {UserName}", userName);
            ErrorMessage = $"Failed to revoke admin from {userName}.";
            StateChanged?.Invoke();
        }
    }
}
