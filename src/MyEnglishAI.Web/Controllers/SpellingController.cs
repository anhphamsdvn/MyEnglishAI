using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class SpellingController(SpellingService spelling) : Controller
{
    private const string ResponseKey = "SpellingResponse";

    public async Task<IActionResult> Index(CancellationToken ct) => View(await spelling.GetPatternsAsync(ct));

    /// <param name="only">Practise this pattern only; null mixes all patterns.</param>
    [HttpGet]
    public async Task<IActionResult> Practice(int? only, string? previous, CancellationToken ct)
    {
        var exercise = await spelling.PickAsync(only, previous, ct);
        return RedirectToAction(nameof(Exercise), new { id = exercise.Pattern.Id, word = exercise.WordIndex, only });
    }

    [HttpGet]
    public async Task<IActionResult> Exercise(int id, int word, int? only, CancellationToken ct) =>
        View(new SpellingExerciseViewModel(
            await spelling.GetAsync(id, word, ct), only, TempData[ResponseKey] as string));

    [HttpPost]
    public async Task<IActionResult> Answer(int id, int word, int? only, string? response, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(response))
        {
            TempData["Error"] = "Vui lòng nhập từ bạn nghe được.";
        }
        else
        {
            await spelling.AnswerAsync(await spelling.GetAsync(id, word, ct), response, ct);
            TempData[ResponseKey] = response.Trim();
        }
        return RedirectToAction(nameof(Exercise), new { id, word, only });
    }
}
