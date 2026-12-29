using Microsoft.EntityFrameworkCore;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<VocabularyItem> VocabularyItems => Set<VocabularyItem>();
    public DbSet<ReviewCard> ReviewCards => Set<ReviewCard>();
    public DbSet<StudyLog> StudyLogs => Set<StudyLog>();
    public DbSet<WritingSubmission> WritingSubmissions => Set<WritingSubmission>();
    public DbSet<ConversationSession> ConversationSessions => Set<ConversationSession>();
    public DbSet<ConversationMessage> ConversationMessages => Set<ConversationMessage>();
    public DbSet<AlphabetLetter> AlphabetLetters => Set<AlphabetLetter>();
    public DbSet<SpellingPattern> SpellingPatterns => Set<SpellingPattern>();
    public DbSet<WordFamily> WordFamilies => Set<WordFamily>();
    public DbSet<WordPart> WordParts => Set<WordPart>();
    public DbSet<SpeakingDrill> SpeakingDrills => Set<SpeakingDrill>();
    public DbSet<SeedBatch> SeedBatches => Set<SeedBatch>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<VocabularyItem>(e =>
        {
            e.Property(v => v.Word).HasMaxLength(100);
            e.Property(v => v.NormalizedWord).HasMaxLength(100);
            e.HasIndex(v => v.NormalizedWord).IsUnique();
            e.HasIndex(v => v.Topic);
            e.OwnsMany(v => v.Examples, x => x.ToJson());
            e.HasOne(v => v.Card).WithOne().HasForeignKey<ReviewCard>(c => c.VocabularyItemId).IsRequired();
            e.Navigation(v => v.Card).AutoInclude();
        });
        model.Entity<ReviewCard>().HasIndex(c => c.DueOn);
        model.Entity<StudyLog>(e =>
        {
            e.HasIndex(l => l.Date);
            // Deleting a word keeps the study history that streaks are built from.
            e.HasOne<VocabularyItem>().WithMany().HasForeignKey(l => l.VocabularyItemId).OnDelete(DeleteBehavior.SetNull);
        });
        model.Entity<WritingSubmission>().OwnsMany(w => w.Corrections, x => x.ToJson());
        model.Entity<ConversationSession>()
            .HasMany(s => s.Messages).WithOne().HasForeignKey(m => m.ConversationSessionId);
        model.Entity<AlphabetLetter>(e =>
        {
            e.HasIndex(l => l.Letter).IsUnique();
            e.OwnsMany(l => l.Sounds, x => x.ToJson());
        });
        model.Entity<SpellingPattern>().OwnsMany(p => p.Words, x => x.ToJson());
        model.Entity<WordFamily>(e =>
        {
            e.HasIndex(f => f.Root).IsUnique();
            e.OwnsMany(f => f.Members, x =>
            {
                x.ToJson();
                x.OwnsOne(m => m.Example);
            });
            e.OwnsMany(f => f.Related, x => x.ToJson());
        });
        model.Entity<WordPart>(e =>
        {
            e.HasIndex(p => p.Part).IsUnique();
            e.OwnsMany(p => p.Words, x =>
            {
                x.ToJson();
                x.OwnsOne(m => m.Example);
            });
        });
        model.Entity<SpeakingDrill>().OwnsMany(d => d.Sentences, x => x.ToJson());
    }
}
