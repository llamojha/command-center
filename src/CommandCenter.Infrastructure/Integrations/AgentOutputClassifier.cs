using CommandCenter.Core.Enums;

namespace CommandCenter.Infrastructure.Integrations;

internal static class AgentOutputClassifier
{
    public static AgentRunOutputKind Classify(string text, bool isError)
    {
        if (isError)
        {
            return AgentRunOutputKind.Error;
        }

        var trimmed = text.TrimStart();
        if (trimmed.StartsWith("[tool]", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("tool:", StringComparison.OrdinalIgnoreCase))
        {
            return AgentRunOutputKind.Tool;
        }

        if (trimmed.StartsWith("[result]", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("result:", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("answer:", StringComparison.OrdinalIgnoreCase))
        {
            return AgentRunOutputKind.Result;
        }

        if (trimmed.StartsWith("[status]", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("status:", StringComparison.OrdinalIgnoreCase))
        {
            return AgentRunOutputKind.Status;
        }

        return AgentRunOutputKind.Text;
    }
}
