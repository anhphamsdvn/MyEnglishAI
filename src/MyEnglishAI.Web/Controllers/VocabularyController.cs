using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Vocabulary;
using MyEnglishAI.Domain;
using MyEnglishAI.Web.Filters;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class VocabularyController(VocabularyService vocabulary) : Controller
{
    private const int MaxImportBytes = 2 * 1024 * 1024;
    private const int MaxErrorsShown = 20;
    private const int AiSuggestionCount = 5;

    public async Task<IActionResult> Index(string? search, Topic? topic, CancellationToken ct) =>
        View(new VocabularyIndexViewModel(
            await vocabulary.SearchAsync(search, topic, ct), search, topic, vocabulary.AiEnabled));

    [HttpGet]
    public IActionResult Create(string? word, Topic topic = Topic.OfficeEnglish) =>
        View(new List<WordForm> { new() { Word = word, Topic = topic } });

    /// <summary>Saves each selected word; words that fail stay on the form with their error.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(List<WordForm> words, CancellationToken ct)
    {
        var saved = new List<string>();
        var failed = new List<WordForm>();
        foreach (var form in words.Where(w => w.Include))
        {
            try
            {
                await vocabulary.AddAsync(form.ToDraft(), ct);
                saved.Add(form.Word!.Trim());
            }
            catch (InputValidationException ex)
            {
                form.Error = ex.Message;
                failed.Add(form);
            }
        }

        if (saved.Count > 0)
            TempData["Notice"] = $"Đã lưu: {string.Join(", ", saved)}.";
        if (failed.Count == 0)
            return RedirectToAction(nameof(Index));

        // Posted values would otherwise be redisplayed by position, next to the wrong word.
        ModelState.Clear();
        return View(failed);
    }

    [HttpPost, RequireAi]
    public async Task<IActionResult> Describe(string? word, Topic topic, CancellationToken ct) =>
        View(nameof(Create), new List<WordForm> { WordForm.From(await vocabulary.DescribeWithAiAsync(word, topic, ct)) });

    [HttpPost, RequireAi]
    public async Task<IActionResult> Suggest(Topic topic, CancellationToken ct)
    {
        var drafts = await vocabulary.SuggestWithAiAsync(topic, AiSuggestionCount, ct);
        return View(nameof(Create), drafts.Select(WordForm.From).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Import(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new InputValidationException("Vui lòng chọn file CSV có dữ liệu.");
        if (file.Length > MaxImportBytes)
            throw new InputValidationException("File lớn hơn 2 MB. Hãy chia nhỏ file.");

        using var reader = new StreamReader(file.OpenReadStream());
        var result = await vocabulary.ImportAsync(await reader.ReadToEndAsync(ct), ct);

        TempData["Notice"] = $"Đã thêm {result.Added} từ, bỏ qua {result.Duplicates} từ đã có.";
        if (result.Errors.Count > 0)
        {
            var shown = result.Errors.Take(MaxErrorsShown).ToList();
            if (result.Errors.Count > MaxErrorsShown)
                shown.Add($"Và {result.Errors.Count - MaxErrorsShown} dòng khác.");
            TempData["ImportErrors"] = shown.ToArray();
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        await vocabulary.DeleteAsync(id, ct);
        TempData["Notice"] = "Đã xóa từ.";
        return RedirectToAction(nameof(Index));
    }
}
