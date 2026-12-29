using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Pronunciation;

namespace MyEnglishAI.Web.Controllers;

public class AlphabetController(SpellingService spelling) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct) => View(await spelling.GetLettersAsync(ct));
}
