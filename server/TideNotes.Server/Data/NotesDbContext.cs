using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace TideNotes.Server.Notes;

public sealed class NotesDbContext(DbContextOptions<NotesDbContext> options) : DbContext(options)
{
    public DbSet<StoredNote> Notes => Set<StoredNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Every query filters by owner, and lists are ordered by creation time.
        modelBuilder.Entity<StoredNote>().HasIndex(n => new { n.OwnerId, n.CreatedAt });
    }

    // SQLite has no DateTimeOffset type. Stored as text, EF cannot sort or compare it in SQL; stored as a long it can.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>().HaveConversion<DateTimeOffsetToBinaryConverter>();
}
