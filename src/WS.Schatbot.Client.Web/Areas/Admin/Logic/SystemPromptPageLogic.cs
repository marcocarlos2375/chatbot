using WS.Schatbot.Client.Web.Areas.Admin.Repository;
using WS.Schatbot.Interface.DTO.SystemPrompt;

namespace WS.Schatbot.Client.Web.Areas.Admin.Logic;

public class SystemPromptPageLogic
{
    private readonly IAdminRepository _repository;
    private readonly ILogger<SystemPromptPageLogic> _logger;

    public List<SystemPromptDto> Prompts { get; } = new();
    public bool IsLoading { get; private set; }
    public string? ErrorMessage { get; private set; }
    public event Action? StateChanged;

    public SystemPromptPageLogic(IAdminRepository repository, ILogger<SystemPromptPageLogic> logger)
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
            var result = await _repository.GetAllSystemPromptsAsync(cancellationToken);
            Prompts.Clear();
            Prompts.AddRange(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load system prompts");
            ErrorMessage = "Failed to load system prompts.";
        }
        finally
        {
            IsLoading = false;
            StateChanged?.Invoke();
        }
    }

    public async Task CreateAsync(string name, string content, CancellationToken cancellationToken = default)
    {
        try
        {
            var created = await _repository.CreateSystemPromptAsync(name, content, cancellationToken);
            Prompts.Insert(0, created);
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create system prompt");
            ErrorMessage = "Failed to create system prompt.";
            StateChanged?.Invoke();
        }
    }

    public async Task UpdateAsync(Guid objectId, string name, string content, CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _repository.UpdateSystemPromptAsync(objectId, name, content, cancellationToken);
            var idx = Prompts.FindIndex(p => p.ObjectId == objectId);
            if (idx >= 0) Prompts[idx] = updated;
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update system prompt {ObjectId}", objectId);
            ErrorMessage = "Failed to update system prompt.";
            StateChanged?.Invoke();
        }
    }

    public async Task ActivateAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _repository.ActivateSystemPromptAsync(objectId, cancellationToken);
            foreach (var p in Prompts)
                p.IsActive = p.ObjectId == objectId;
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to activate system prompt {ObjectId}", objectId);
            ErrorMessage = "Failed to activate system prompt.";
            StateChanged?.Invoke();
        }
    }
}
