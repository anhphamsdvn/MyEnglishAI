using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Writing;
using MyEnglishAI.Web.Filters;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

[RequireAi]
public class WritingController(WritingService writing) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? id, CancellationToken ct)
    {
        var recent = await writing.GetRecentAsync(ct);
        return View(new WritingViewModel(recent, recent.FirstOrDefault(w => w.Id == id)));
    }

    [HttpPost]
    public async Task<IActionResult> Submit(string? text, CancellationToken ct)
    {
        try
        {
            var submission = await writing.ReviewAsync(text, ct);
            return RedirectToAction(nameof(Index), new { id = submission.Id });
        }
        catch (Exception ex) when (ex is InputValidationException or AiUnavailableException)
        {
            return View(nameof(Index), new WritingViewModel(await writing.GetRecentAsync(ct), null, text, ex.Message));
        }
    }
}
