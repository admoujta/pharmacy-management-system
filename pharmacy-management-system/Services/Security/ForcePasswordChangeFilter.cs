using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using pharmacy_management_system.Controllers;

namespace pharmacy_management_system.Services.Security;

public sealed class ForcePasswordChangeFilter : IAsyncAuthorizationFilter
{
    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.Identity?.IsAuthenticated != true ||
            context.HttpContext.User.FindFirstValue(ClaimTypes.Actor) != bool.TrueString)
            return Task.CompletedTask;

        var action = context.ActionDescriptor as ControllerActionDescriptor;
        if (action?.ControllerTypeInfo.AsType() == typeof(AccountController) &&
            action.ActionName is nameof(AccountController.ChangePassword) or nameof(AccountController.Logout))
            return Task.CompletedTask;

        context.Result = new RedirectToActionResult(
            nameof(AccountController.ChangePassword),
            nameof(AccountController).Replace(nameof(Controller), string.Empty), null);
        return Task.CompletedTask;
    }
}
