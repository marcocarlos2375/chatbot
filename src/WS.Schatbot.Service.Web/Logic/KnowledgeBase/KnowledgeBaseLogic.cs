using AutoMapper;
using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.KnowledgeBase;
using WS.Schatbot.Service.Web.Model.KnowledgeBase;
using WS.Schatbot.Service.Web.Repository.Database;

namespace WS.Schatbot.Service.Web.Logic.KnowledgeBase;

public class KnowledgeBaseLogic : IKnowledgeBaseLogic
{
    private readonly IKnowledgeBaseRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<KnowledgeBaseLogic> _logger;

    public KnowledgeBaseLogic(IKnowledgeBaseRepository repository, IMapper mapper, ILogger<KnowledgeBaseLogic> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IEnumerable<KnowledgeArticleDto>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            _logger.LogWarning("Search called with empty query");
            return Enumerable.Empty<KnowledgeArticleDto>();
        }

        _logger.LogInformation("Searching knowledge base for: {Query}", query);
        var articles = await _repository.SearchAsync(query, cancellationToken);
        return _mapper.Map<IEnumerable<KnowledgeArticleDto>>(articles);
    }

    public async Task<PaginatedResultDto<KnowledgeArticleDto>> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _repository.GetAllPagedAsync(page, pageSize, cancellationToken);
        return new PaginatedResultDto<KnowledgeArticleDto>
        {
            Items = _mapper.Map<IReadOnlyList<KnowledgeArticleDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<KnowledgeArticleDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var article = await _repository.GetByObjectIdAsync(objectId, cancellationToken);
        return article is null ? null : _mapper.Map<KnowledgeArticleDto>(article);
    }

    public async Task<KnowledgeArticleDto> CreateAsync(KnowledgeArticleCreateRequestDto request, string createdBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating knowledge article '{Title}' by {CreatedBy}", request.Title, createdBy);
        var article = new KnowledgeArticle
        {
            Title = request.Title,
            Content = request.Content,
            Category = request.Category,
            Tags = request.Tags,
            CreatedBy = createdBy
        };
        var created = await _repository.CreateAsync(article, cancellationToken);
        return _mapper.Map<KnowledgeArticleDto>(created);
    }

    public async Task<KnowledgeArticleDto> UpdateAsync(Guid objectId, KnowledgeArticleUpdateRequestDto request, string modifiedBy, CancellationToken cancellationToken = default)
    {
        var article = await _repository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Article {objectId} not found.");

        article.Title = request.Title;
        article.Content = request.Content;
        article.Category = request.Category;
        article.Tags = request.Tags;
        article.ModifiedBy = modifiedBy;
        var updated = await _repository.UpdateAsync(article, cancellationToken);
        return _mapper.Map<KnowledgeArticleDto>(updated);
    }

    public async Task DeleteAsync(Guid objectId, string deletedBy, CancellationToken cancellationToken = default)
    {
        var article = await _repository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Article {objectId} not found.");
        await _repository.DeleteAsync(article, deletedBy, cancellationToken);
        _logger.LogInformation("Article {ObjectId} soft-deleted by {DeletedBy}", objectId, deletedBy);
    }
}
