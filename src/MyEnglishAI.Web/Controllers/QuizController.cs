using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MyEnglishAI.Application.Common;
using MyEnglishAI.Application.Quizzes;
using MyEnglishAI.Domain;
using MyEnglishAI.Web.Models;

namespace MyEnglishAI.Web.Controllers;

public class QuizController(QuizService quizzes) : Controller
{
    private const string StateKey = "Quiz";

    public IActionResult Index() => View();

    [HttpPost]
    public async Task<IActionResult> Start(Topic? topic, CancellationToken ct)
    {
        var questions = await quizzes.StartAsync(topic, ct);
        Save(new QuizState { Steps = questions.Select(q => new QuizStep(q.Item.Id, q.Kind, q.Choices)).ToList() });
        return RedirectToAction(nameof(Question));
    }

    [HttpGet]
    public async Task<IActionResult> Question(CancellationToken ct)
    {
        if (Load() is not { } state)
            return RedirectToAction(nameof(Index));
        if (state.Index >= state.Steps.Count)
            return RedirectToAction(nameof(Result));
        return View(new QuizQuestionViewModel(
            await CurrentAsync(state, ct), state.Index + 1, state.Steps.Count, state.Response));
    }

    /// <param name="number">The question shown on the page, so a repeated submit cannot answer the next one.</param>
    [HttpPost]
    public async Task<IActionResult> Answer(int number, string? response, CancellationToken ct)
    {
        if (Load() is { Response: null } state && number == state.Index + 1 && number <= state.Steps.Count)
        {
            var question = await CurrentAsync(state, ct);
            if (string.IsNullOrWhiteSpace(response))
            {
                TempData["Error"] = "Vui lòng nhập câu trả lời.";
                return RedirectToAction(nameof(Question));
            }
            if (!await quizzes.AnswerAsync(question, response, ct))
                state.WrongIds.Add(question.Item.Id);
            state.Response = response;
            Save(state);
        }
        return RedirectToAction(nameof(Question));
    }

    [HttpPost]
    public IActionResult Next(int number)
    {
        if (Load() is { Response: not null } state && number == state.Index + 1)
        {
            state.Index++;
            state.Response = null;
            Save(state);
        }
        return RedirectToAction(nameof(Question));
    }

    [HttpGet]
    public async Task<IActionResult> Result(CancellationToken ct)
    {
        if (Load() is not { } state || state.Index < state.Steps.Count)
            return RedirectToAction(nameof(Index));

        var wrong = new List<VocabularyItem>();
        foreach (var step in state.Steps.Where(s => state.WrongIds.Contains(s.ItemId)))
        {
            if (await quizzes.GetQuestionAsync(step.ItemId, step.Kind, step.Choices, ct) is { } question)
                wrong.Add(question.Item);
        }
        return View(new QuizResultViewModel(state.Steps.Count, state.Steps.Count - state.WrongIds.Count, wrong));
    }

    private async Task<QuizQuestion> CurrentAsync(QuizState state, CancellationToken ct)
    {
        var step = state.Steps[state.Index];
        return await quizzes.GetQuestionAsync(step.ItemId, step.Kind, step.Choices, ct)
            ?? throw new InputValidationException("Một từ trong bài đã bị xóa. Hãy bắt đầu bài mới.");
    }

    private QuizState? Load() =>
        HttpContext.Session.GetString(StateKey) is { } json ? JsonSerializer.Deserialize<QuizState>(json) : null;

    private void Save(QuizState state) => HttpContext.Session.SetString(StateKey, JsonSerializer.Serialize(state));
}
