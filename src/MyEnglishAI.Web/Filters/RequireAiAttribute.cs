using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using MyEnglishAI.Application.Abstractions;

namespace MyEnglishAI.Web.Filters;

/// <summary>Shows a notice instead of the page while AI is switched off.</summary>
public sealed class RequireAiAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (!context.HttpContext.RequestServices.GetRequiredService<IEnglishCoach>().IsEnabled)
            context.Result = new ViewResult { ViewName = "AiOff" };
    }
}
