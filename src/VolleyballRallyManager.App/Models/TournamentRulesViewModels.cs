using System.ComponentModel.DataAnnotations;

namespace VolleyballRallyManager.App.Models;

public sealed class TournamentRulesViewModel
{
    public Guid TournamentId { get; set; }
    public string TournamentName { get; set; } = string.Empty;
    public string RulesMarkdown { get; set; } = string.Empty;
    public string RulesHtml { get; set; } = string.Empty;
}

public sealed class EditTournamentRulesViewModel
{
    public Guid TournamentId { get; set; }
    public string TournamentName { get; set; } = string.Empty;

    [Display(Name = "Rules (Markdown)")]
    public string RulesMarkdown { get; set; } = string.Empty;
}
