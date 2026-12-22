using Markdig;

namespace VolleyballRallyManager.App.Models;

public static class TournamentMarkdown
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .Build();

    public static string Render(string? markdown) => Markdown.ToHtml(markdown ?? string.Empty, Pipeline);
}
