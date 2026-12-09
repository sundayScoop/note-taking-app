namespace TideNotes.Server.Notes;

/// <summary>
/// A row in the Notes table. Tide encryption is off for now, so Cipher holds the body as plain text.
/// </summary>
public sealed record StoredNote(string Id, string OwnerId, string? Title, string Cipher, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
