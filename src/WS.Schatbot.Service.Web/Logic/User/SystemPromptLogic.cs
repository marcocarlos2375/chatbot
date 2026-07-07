using AutoMapper;
using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.SystemPrompt;
using WS.Schatbot.Service.Web.Model.User;
using WS.Schatbot.Service.Web.Repository.Database;

namespace WS.Schatbot.Service.Web.Logic.User;

public class SystemPromptLogic : ISystemPromptLogic
{
    private readonly ISystemPromptRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<SystemPromptLogic> _logger;

    public SystemPromptLogic(ISystemPromptRepository repository, IMapper mapper, ILogger<SystemPromptLogic> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<SystemPromptDto?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        var prompt = await _repository.GetActiveAsync(cancellationToken);
        return prompt is null ? null : _mapper.Map<SystemPromptDto>(prompt);
    }

    public async Task<IEnumerable<SystemPromptDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var prompts = await _repository.GetAllAsync(cancellationToken);
        return _mapper.Map<IEnumerable<SystemPromptDto>>(prompts);
    }

    public async Task<PaginatedResultDto<SystemPromptDto>> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _repository.GetAllPagedAsync(page, pageSize, cancellationToken);
        return new PaginatedResultDto<SystemPromptDto>
        {
            Items = _mapper.Map<IReadOnlyList<SystemPromptDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<SystemPromptDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var prompt = await _repository.GetByObjectIdAsync(objectId, cancellationToken);
        return prompt is null ? null : _mapper.Map<SystemPromptDto>(prompt);
    }

    public async Task<SystemPromptDto> CreateAsync(string name, string content, string createdBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating system prompt '{Name}' by {CreatedBy}", name, createdBy);
        var prompt = new SystemPrompt
        {
            Name = name,
            Content = content,
            IsActive = false,
            CreatedBy = createdBy
        };
        var created = await _repository.CreateAsync(prompt, cancellationToken);
        return _mapper.Map<SystemPromptDto>(created);
    }

    public async Task<SystemPromptDto> UpdateAsync(Guid objectId, string name, string content, string modifiedBy, CancellationToken cancellationToken = default)
    {
        var prompt = await _repository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"System prompt {objectId} not found.");

        prompt.Name = name;
        prompt.Content = content;
        prompt.ModifiedBy = modifiedBy;
        var updated = await _repository.UpdateAsync(prompt, cancellationToken);
        return _mapper.Map<SystemPromptDto>(updated);
    }

    public async Task<SystemPromptDto> SetActiveAsync(Guid objectId, string modifiedBy, CancellationToken cancellationToken = default)
    {
        await _repository.SetActiveAsync(objectId, modifiedBy, cancellationToken);
        var prompt = await _repository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"System prompt {objectId} not found.");
        return _mapper.Map<SystemPromptDto>(prompt);
    }
}
