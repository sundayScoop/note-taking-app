using Microsoft.EntityFrameworkCore;

namespace TideNotes.Server.Notes;

/// <summary>A note as its owner sees it.</summary>
public sealed record NoteDto(string Id, string Title, string Body, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);

/// <summary>
/// Manages notes in the database. Tide encryption is off for now: the body is stored as plain text in
/// StoredNote.Cipher. Every method takes the owner id from the verified token and matches on it in its query,
/// so one user never reads, changes or deletes another's notes.
/// </summary>
public sealed class NotesService(NotesDbContext db)
{
    public const int MaxTitleLength = 200;
    public const int MaxBodyLength = 20_000;

    /// <summary>The owner's notes, oldest first.</summary>
    public async Task<List<NoteDto>> ListAsync(string ownerId) =>
        (await Owned(ownerId).OrderBy(n => n.CreatedAt).ToListAsync()).Select(ToDto).ToList();

    public async Task<NoteDto?> GetAsync(string ownerId, string id) =>
        await Owned(ownerId).FirstOrDefaultAsync(n => n.Id == id) is { } note ? ToDto(note) : null;

    public async Task<NoteDto> CreateAsync(string ownerId, string title, string body)
    {
        Validate(title, body);
        var now = DateTimeOffset.UtcNow;
        var note = new StoredNote(Guid.NewGuid().ToString("N"), ownerId, title, Cipher: body, now, now);
        db.Notes.Add(note);
        await db.SaveChangesAsync();
        return ToDto(note);
    }

    /// <summary>Null if the owner has no note with that id.</summary>
    public async Task<NoteDto?> UpdateAsync(string ownerId, string id, string title, string body)
    {
        Validate(title, body);
        var changed = await Owned(ownerId).Where(n => n.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(n => n.Title, title)
            .SetProperty(n => n.Cipher, body)
            .SetProperty(n => n.UpdatedAt, DateTimeOffset.UtcNow));
        return changed == 0 ? null : await GetAsync(ownerId, id);
    }

    public async Task<bool> DeleteAsync(string ownerId, string id) =>
        await Owned(ownerId).Where(n => n.Id == id).ExecuteDeleteAsync() > 0;

    private IQueryable<StoredNote> Owned(string ownerId) =>
        db.Notes.AsNoTracking().Where(n => n.OwnerId == ownerId);

    private static NoteDto ToDto(StoredNote n) => new(n.Id, n.Title ?? "", n.Cipher, n.CreatedAt, n.UpdatedAt);

    private static void Validate(string title, string body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > MaxTitleLength)
            throw new ArgumentException($"title must be 1-{MaxTitleLength} characters.");
        if (body is null || body.Length > MaxBodyLength)
            throw new ArgumentException($"body must be at most {MaxBodyLength} characters.");
    }
}
