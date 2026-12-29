using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Pronunciation;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class CrazyEnglishController(DrillService drills) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await drills.GetDrillsAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Practice(int id, CancellationToken ct) =>
        View(await drills.GetSentencesAsync(id, ct));

    [HttpGet]
    public async Task<IActionResult> WordPart(int id, CancellationToken ct) =>
        View(nameof(Practice), await drills.GetWordPartAsync(id, ct));

    /// <summary>Learning a text by heart, with more and more words hidden.</summary>
    [HttpGet]
    public async Task<IActionResult> Passage(int id, CancellationToken ct) =>
        View(await drills.GetSentencesAsync(id, ct));

    /// <param name="id">The drill to use; null mixes sentences from all drills.</param>
    [HttpGet]
    public async Task<IActionResult> Reflex(int? id, CancellationToken ct) =>
        View(await drills.GetReflexAsync(id, ct));

    [HttpGet]
    public async Task<IActionResult> Mine(CancellationToken ct) => View(await MineAsync(null, null, null, ct));

    [HttpPost]
    public async Task<IActionResult> AddMine(string? english, string? vietnamese, CancellationToken ct)
    {
        try
        {
            await drills.AddCustomSentenceAsync(english, vietnamese, ct);
        }
        catch (InputValidationException ex)
        {
            return View(nameof(Mine), await MineAsync(english, vietnamese, ex.Message, ct));
        }
        TempData["Notice"] = "Đã thêm câu của bạn.";
        return RedirectToAction(nameof(Mine));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteMine(string? marked, CancellationToken ct)
    {
        await drills.DeleteCustomSentenceAsync(marked, ct);
        TempData["Notice"] = "Đã xóa câu.";
        return RedirectToAction(nameof(Mine));
    }

    [HttpPost]
    public async Task<IActionResult> Complete(int? drillId, CancellationToken ct)
    {
        await drills.CompleteAsync(drillId, ct);
        TempData["Notice"] = "Đã hoàn thành bài luyện. Hôm nay được tính vào chuỗi ngày học.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<OwnSentencesViewModel> MineAsync(string? english, string? vietnamese, string? error, CancellationToken ct) =>
        new(await drills.GetCustomAsync(ct), english, vietnamese, error);
}
