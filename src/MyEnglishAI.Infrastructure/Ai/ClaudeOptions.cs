namespace MyEnglishAI.Infrastructure.Ai;

public class ClaudeOptions
{
    public const string SectionName = "Claude";

    /// <summary>Off by default: the app then never contacts the Claude API.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Optional, from user secrets or the Claude__ApiKey variable. When empty, the SDK uses
    /// ANTHROPIC_API_KEY or an "ant auth login" profile.
    /// </summary>
    public string? ApiKey { get; set; }

    public string Model { get; set; } = "claude-opus-5-6";
}
