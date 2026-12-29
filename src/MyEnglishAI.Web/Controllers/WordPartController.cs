using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class WordPartController(WordPartService parts) : Controller
{
    public async Task<IActionResult> Index(string? search, CancellationToken ct) =>
        View(new WordPartViewModel(await parts.SearchAsync(search, ct), search));

    [HttpPost]
    public async Task<IActionResult> Add(int id, string? word, string? search, CancellationToken ct)
    {
        TempData["Notice"] = $"Đã thêm \"{await parts.AddToVocabularyAsync(id, word, ct)}\" vào từ vựng để ôn tập.";
        return RedirectToAction(nameof(Index), null, new { search }, $"part-{id}");
    }
}
