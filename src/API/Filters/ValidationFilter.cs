using FluentValidation;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ProductApi.API.Filters;

/// <summary>
/// Resolves a FluentValidation validator (if one is registered) for each
/// action argument and validates it before the action runs, throwing
/// FluentValidation's ValidationException on failure so the global exception
/// middleware can translate it into a consistent 400 response. This keeps
/// controllers free of repetitive "if (!ModelState.IsValid)" checks.
/// </summary>
public class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null)
            {
                continue;
            }

            var validatorType = typeof(IValidator<>).MakeGenericType(argument.GetType());
            var validator = context.HttpContext.RequestServices.GetService(validatorType) as IValidator;

            if (validator is null)
            {
                continue;
            }

            var validationContext = new ValidationContext<object>(argument);
            var result = await validator.ValidateAsync(validationContext);

            if (!result.IsValid)
            {
                throw new ValidationException(result.Errors);
            }
        }

        await next();
    }
}
