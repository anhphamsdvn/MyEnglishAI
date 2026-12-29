using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Reviews;
using MyEnglishAI.Domain;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class ReviewController(ReviewService reviews) : Controller
{
    private const string ForgottenKey = "ForgottenIds";

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var queue = await reviews.GetTodayQueueAsync(ct);
        // Words forgotten in this session wait until the rest are done.
        var forgotten = ReadForgotten();
        var current = queue.OrderBy(item => forgotten.IndexOf(item.Id)).FirstOrDefault();
        return View(new ReviewViewModel(current, queue.Count));
    }

    [HttpPost]
    public async Task<IActionResult> Rate(int id, ReviewRating rating, CancellationToken ct)
    {
        await reviews.RateAsync(id, rating, ct);

        var forgotten = ReadForgotten();
        forgotten.Remove(id);
        if (rating == ReviewRating.Again)
            forgotten.Add(id);
        HttpContext.Session.SetString(ForgottenKey, string.Join(',', forgotten));
        return RedirectToAction(nameof(Index));
    }

    private List<int> ReadForgotten() =>
        (HttpContext.Session.GetString(ForgottenKey) ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
}
