namespace SafeIban.Core;

public enum InstitutionType
{
    Bank,
    ParticipationBank,
    EMoney,
    Post
}

/// <param name="Fast">Whether the institution takes part in FAST, the central bank's instant payment system.</param>
public sealed record Bank(string Code, string Name, InstitutionType Type, bool Fast);
