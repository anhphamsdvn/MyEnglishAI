namespace MyEnglishAI.Application.Vocabulary;

/// <param name="Errors">One Vietnamese message per rejected row.</param>
public record ImportResult(int Added, int Duplicates, IReadOnlyList<string> Errors);
