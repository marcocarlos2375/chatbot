using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WS.Schatbot.Interface.DTO.KnowledgeBase;
using WS.Schatbot.Service.Web.Logic.KnowledgeBase;

namespace WS.Schatbot.Service.Web.Controller;

[ApiController]
[Route("api/kb")]
[Authorize]
public class KnowledgeBaseController : ControllerBase
{
    private readonly IKnowledgeBaseLogic _knowledgeBaseLogic;
    private readonly ILogger<KnowledgeBaseController> _logger;

    public KnowledgeBaseController(IKnowledgeBaseLogic knowledgeBaseLogic, ILogger<KnowledgeBaseController> logger)
    {
        _knowledgeBaseLogic = knowledgeBaseLogic;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        var result = await _knowledgeBaseLogic.GetAllPagedAsync(page, pageSize, cancellationToken);
        return Ok(result);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Query parameter 'q' is required.");

        _logger.LogInformation("KB search request: {Query}", q);
        var results = await _knowledgeBaseLogic.SearchAsync(q, cancellationToken);
        return Ok(results);
    }

    [HttpGet("{objectId:guid}")]
    public async Task<IActionResult> GetById(Guid objectId, CancellationToken cancellationToken)
    {
        var article = await _knowledgeBaseLogic.GetByObjectIdAsync(objectId, cancellationToken);
        if (article is null) return NotFound();
        return Ok(article);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] KnowledgeArticleCreateRequestDto request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Creating KB article '{Title}' by {UserName}", request.Title, userName);
        var article = await _knowledgeBaseLogic.CreateAsync(request, userName, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { objectId = article.ObjectId }, article);
    }

    [HttpPut("{objectId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid objectId, [FromBody] KnowledgeArticleUpdateRequestDto request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var article = await _knowledgeBaseLogic.UpdateAsync(objectId, request, userName, cancellationToken);
        return Ok(article);
    }

    [HttpDelete("{objectId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid objectId, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        await _knowledgeBaseLogic.DeleteAsync(objectId, userName, cancellationToken);
        return NoContent();
    }
}
