using System.ComponentModel;
using System.Reflection;
using ModelContextProtocol.Server;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>Provides documentation resources that help MCP clients operate the tournament tools.</summary>
[McpServerResourceType]
public sealed class McpDocumentationResources
{
    /// <summary>Returns the agent playbook for tournament management tools.</summary>
    /// <returns>The Markdown playbook embedded in the library assembly.</returns>
    [McpServerResource(UriTemplate = "volleyball://docs/mcp-agent-playbook", Name = "Tournament MCP agent playbook", MimeType = "text/markdown")]
    [Description("Complete operating guide for the Volleyball Rally Manager MCP tools, including tool names, inputs, workflows, authorization notes, and side effects.")]
    public static string GetAgentPlaybook()
    {
        using var stream = typeof(McpDocumentationResources).Assembly.GetManifestResourceStream("VolleyballRallyManager.Lib.McpAgentPlaybook.md");
        if (stream is null)
        {
            throw new InvalidOperationException("The embedded MCP agent playbook resource was not found.");
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
