using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.KnowledgeBase;

public class KnowledgeArticleUpdateRequestDto
{
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(50_000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [StringLength(500)]
    public string Tags { get; set; } = string.Empty;
}
