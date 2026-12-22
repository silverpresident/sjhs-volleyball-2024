using System.ComponentModel.DataAnnotations;

namespace VolleyballRallyManager.Lib.Models;

/// <summary>A public or internal award associated with a tournament.</summary>
public class TournamentAward : BaseEntity
{
    [Required, StringLength(200)]
    public string Label { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Recipient { get; set; } = string.Empty;

    public string PublicNote { get; set; } = string.Empty;

    [Required]
    public Guid TournamentId { get; set; }
    public Tournament Tournament { get; set; } = null!;

    public Guid? DivisionId { get; set; }
    public Division? Division { get; set; }

    public bool IsPublished { get; set; } = false;
    public string InternalNote { get; set; } = string.Empty;
}
