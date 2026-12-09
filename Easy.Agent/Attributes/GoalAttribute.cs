namespace Easy.Agent.Attributes;

[AttributeUsage(AttributeTargets.Method)]
public sealed class GoalAttribute(string prompt) : Attribute
{
    public string Prompt { get; } = prompt;
}