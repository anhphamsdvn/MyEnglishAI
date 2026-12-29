using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Conversations;
using MyEnglishAI.Web.Filters;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

[RequireAi]
public class ConversationController(ConversationService conversations) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await conversations.GetRecentAsync(ct));

    [HttpPost]
    public async Task<IActionResult> Start(string scenarioId, CancellationToken ct)
    {
        var session = await conversations.StartAsync(scenarioId, ct);
        return RedirectToAction(nameof(Details), new { id = session.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken ct) =>
        await conversations.GetAsync(id, ct) is { } session ? View(new ConversationViewModel(session)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Send(int id, string? text, CancellationToken ct)
    {
        try
        {
            await conversations.SendAsync(id, text, ct);
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is InputValidationException or AiUnavailableException)
        {
            return await conversations.GetAsync(id, ct) is { } session
                ? View(nameof(Details), new ConversationViewModel(session, text, ex.Message))
                : NotFound();
        }
    }
}
