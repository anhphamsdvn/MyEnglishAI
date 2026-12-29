using System.ComponentModel.DataAnnotations;

namespace MyEnglishAI.Infrastructure.Persistence;

/// <summary>Records a built-in word list that was loaded, so words the learner deletes do not come back.</summary>
public class SeedBatch
{
    [Key, MaxLength(100)]
    public required string Name { get; set; }
}
