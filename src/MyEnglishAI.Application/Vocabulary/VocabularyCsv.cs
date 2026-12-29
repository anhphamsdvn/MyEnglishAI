using System.Text;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Domain;

namespace MyEnglishAI.Application.Vocabulary;

public record CsvRow(int LineNumber, IReadOnlyList<string> Fields);

/// <summary>
/// Reads vocabulary files saved by Excel. The separator may be a comma, a semicolon (Excel with
/// Vietnamese regional settings) or a tab.
/// </summary>
public static class VocabularyCsv
{
    public const int ColumnCount = 9;

    /// <summary>Returns the data rows, without the header row.</summary>
    public static IReadOnlyList<CsvRow> Parse(string text)
    {
        text = text.TrimStart('\uFEFF');
        var header = text.Split('\n', 2)[0];
        var separator = new[] { ',', ';', '\t' }.MaxBy(c => header.Count(h => h == c));
        var rows = ReadRows(text, separator);

        if (rows.Count == 0 || rows[0].Fields.Count < ColumnCount
            || !rows[0].Fields[0].Trim().Equals("word", StringComparison.OrdinalIgnoreCase))
            throw new InputValidationException("File không đúng mẫu. Hãy tải file mẫu và giữ nguyên dòng tiêu đề.");
        return rows.Skip(1).ToList();
    }

    public static VocabularyDraft ToDraft(CsvRow row)
    {
        if (row.Fields.Count < ColumnCount)
            throw new InputValidationException($"Cần đủ {ColumnCount} cột.");
        var f = row.Fields;
        return new VocabularyDraft
        {
            Word = f[0],
            PartOfSpeech = f[1],
            Ipa = f[2],
            MeaningVi = f[3],
            PronunciationHintVi = f[4],
            Topic = ParseTopic(f[5]),
            Collocations = [.. f[6].Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)],
            Examples = [new ExampleSentence { English = f[7], Vietnamese = f[8] }],
        };
    }

    private static Topic ParseTopic(string value) => value.Trim().ToLowerInvariant() switch
    {
        "daily" => Topic.DailyCommunication,
        "office" => Topic.OfficeEnglish,
        "interview" => Topic.ItManagerInterview,
        _ => throw new InputValidationException("Cột topic phải là daily, office hoặc interview."),
    };

    private static List<CsvRow> ReadRows(string text, char separator)
    {
        var rows = new List<CsvRow>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        int line = 1, rowLine = 1;

        void EndRow()
        {
            fields.Add(field.ToString());
            field.Clear();
            if (fields.Any(f => !string.IsNullOrWhiteSpace(f)))
                rows.Add(new CsvRow(rowLine, fields.ToArray()));
            fields.Clear();
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\n')
                line++;

            if (quoted)
            {
                if (c != '"')
                    field.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"')
                    field.Append(text[i++]);
                else
                    quoted = false;
            }
            else if (c == '"' && field.Length == 0)
                quoted = true;
            else if (c == separator)
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n')
            {
                EndRow();
                rowLine = line;
            }
            else if (c != '\r')
                field.Append(c);
        }
        if (quoted)
            throw new InputValidationException($"Dòng {rowLine}: thiếu dấu ngoặc kép đóng.");
        EndRow();
        return rows;
    }
}
