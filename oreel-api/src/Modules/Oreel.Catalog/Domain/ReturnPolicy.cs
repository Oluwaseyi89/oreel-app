namespace Oreel.Catalog.Domain;

/// <summary>How long after delivery items of a department may be returned, and on what terms.</summary>
public sealed record ReturnPolicy
{
    public ReturnPolicy(int windowDays, string note)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(windowDays);
        WindowDays = windowDays;
        Note = note;
    }

    public int WindowDays { get; init; }
    public string Note { get; init; }
}
