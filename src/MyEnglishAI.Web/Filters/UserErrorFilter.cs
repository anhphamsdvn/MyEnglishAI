using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using MyEnglishAI.Application.Common;

namespace MyEnglishAI.Web.Filters;

/// <summary>Shows expected failures on the controller's index page. Actions that must keep typed text handle them first.</summary>
public class UserErrorFilter(ITempDataDictionaryFactory tempData) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is not (InputValidationException or AiUnavailableException))
            return;

        tempData.GetTempData(context.HttpContext)["Error"] = context.Exception.Message;
        context.Result = new RedirectToActionResult("Index", null, null);
        context.ExceptionHandled = true;
    }
}
