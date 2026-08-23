using System.ComponentModel.DataAnnotations;

namespace VolleyballRallyManager.App.Areas.Admin.Models;

public class OverrideGroupsViewModel
{
    public Guid TournamentRoundId { get; set; }

    [Display(Name = "Round Name")]
    public string RoundName { get; set; } = string.Empty;

    public List<OverrideGroupItem> Teams { get; set; } = new();

    public class OverrideGroupItem
    {
        public Guid TeamId { get; set; }
        public string TeamName { get; set; } = string.Empty;
        public int SeedNumber { get; set; }
        public string GroupName { get; set; } = string.Empty;
    }
}
