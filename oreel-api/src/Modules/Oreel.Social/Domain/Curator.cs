namespace Oreel.Social.Domain;

/// <summary>Who made a pick, copied from their profile when the pick is created.</summary>
public sealed record Curator(Guid UserId, string Name, string Handle);
