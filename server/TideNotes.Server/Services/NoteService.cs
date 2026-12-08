using System.Text.Json;

namespace TideNotes.Server.Notes;

/// <summary>A note as the signed-in owner sees it: the body decrypted by Tide for this request only.</summary>
public sealed record NoteDto(string Id, string Title, string Body, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>A note without its body: everything that is stored in plain text.</summary>
public sealed record NoteHeader(string Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>
/// The only place that combines storage and crypto. Every method takes the owner id from the verified
/// token, never from the request body or from the AI agent's tool input.
/// </summary>
public sealed class NoteService(NoteStore store, TideNoteCrypto crypto)
{
    public const int MaxTitleLength = 200;
    public const int MaxBodyLength = 20_000;
    public const int MaxListSize = 200; // one Tide unlock call per list, capped to keep it bounded
    public const int MaxSearchResults = 10;

    /// <summary>What Tide locks: the body only. Notes saved before titles were stored in plain text also carry Title.</summary>
    private sealed record LockedPayload(string Body, string? Title = null);

    public async Task<List<NoteDto>> ListAsync(string ownerId)
    {
        var stored = await store.ForOwnerAsync(ownerId);
        if (stored.Count > MaxListSize) stored = stored.Take(MaxListSize).ToList();
        return await DecryptAsync(stored);
    }

    public async Task<NoteDto?> GetAsync(string ownerId, string id)
    {
        var stored = await store.GetAsync(ownerId, id);
        if (stored is null) return null;
        return (await DecryptAsync([stored])).FirstOrDefault();
    }

    public async Task<List<NoteDto>> SearchAsync(string ownerId, string query)
    {
        ValidateQuery(query);

        var all = await ListAsync(ownerId);
        return all
            .Where(n => n.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
                     || n.Body.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(MaxSearchResults)
            .ToList();
    }

    /// <summary>
    /// Searches titles only. Titles are stored in plain text, so no body is decrypted. The one exception is
    /// notes saved before titles moved out of the cipher: Tide unlocks those to read their titles.
    /// </summary>
    public async Task<List<NoteHeader>> SearchTitlesAsync(string ownerId, string query)
    {
        ValidateQuery(query);

        var stored = await store.ForOwnerAsync(ownerId);
        var legacy = stored.Where(n => n.Title is null).Take(MaxListSize).ToList();
        var legacyTitles = (await DecryptAsync(legacy)).ToDictionary(n => n.Id, n => n.Title);

        return stored
            .Select(n => new NoteHeader(n.Id, n.Title ?? legacyTitles.GetValueOrDefault(n.Id, ""), n.CreatedAt, n.UpdatedAt))
            .Where(n => n.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(MaxSearchResults)
            .ToList();
    }

    public async Task<NoteDto> CreateAsync(string ownerId, string title, string body)
    {
        Validate(title, body);
        var now = DateTimeOffset.UtcNow;
        var cipher = await crypto.LockAsync(Serialize(body));
        var stored = new StoredNote(Guid.NewGuid().ToString("N"), ownerId, title, Convert.ToBase64String(cipher), now, now);
        await store.UpsertAsync(stored);
        return new NoteDto(stored.Id, title, body, now, now);
    }

    public async Task<NoteDto?> UpdateAsync(string ownerId, string id, string title, string body)
    {
        Validate(title, body);
        var existing = await store.GetAsync(ownerId, id);
        if (existing is null) return null;

        var cipher = await crypto.LockAsync(Serialize(body));
        var updated = existing with { Title = title, Cipher = Convert.ToBase64String(cipher), UpdatedAt = DateTimeOffset.UtcNow };
        await store.UpsertAsync(updated);
        return new NoteDto(updated.Id, title, body, updated.CreatedAt, updated.UpdatedAt);
    }

    public Task<bool> DeleteAsync(string ownerId, string id) => store.DeleteAsync(ownerId, id);

    private async Task<List<NoteDto>> DecryptAsync(IReadOnlyList<StoredNote> stored)
    {
        if (stored.Count == 0) return [];

        var items = stored.Select(n => (n.Id, Convert.FromBase64String(n.Cipher))).ToList();
        var plaintexts = await crypto.UnlockAsync(items);

        return stored.Select(n =>
        {
            var payload = JsonSerializer.Deserialize<LockedPayload>(plaintexts[n.Id])!;
            return new NoteDto(n.Id, n.Title ?? payload.Title ?? "", payload.Body, n.CreatedAt, n.UpdatedAt);
        }).ToList();
    }

    // Wrapped in JSON so an empty body never locks zero bytes, and old and new ciphers decode the same way.
    private static string Serialize(string body) => JsonSerializer.Serialize(new { Body = body });

    private static void ValidateQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length > 200)
            throw new ArgumentException("query must be 1-200 characters.");
    }

    private static void Validate(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > MaxTitleLength)
            throw new ArgumentException($"title must be 1-{MaxTitleLength} characters.");
        if (body is null || body.Length > MaxBodyLength)
            throw new ArgumentException($"body must be at most {MaxBodyLength} characters.");
    }
}
