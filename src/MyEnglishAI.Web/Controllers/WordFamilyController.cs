using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class WordFamilyController(WordFamilyService families) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct) =>
        View(new WordFamilyViewModel(await families.SearchAsync(search, ct), search));

    [HttpPost]
    public async Task<IActionResult> Add(int id, string? word, string? search, CancellationToken ct)
    {
        TempData["Notice"] = $"Đã thêm \"{await families.AddToVocabularyAsync(id, word, ct)}\" vào từ vựng để ôn tập.";
        return RedirectToAction(nameof(Index), null, new { search }, $"family-{id}");
    }
}
