using Microsoft.AspNetCore.Mvc;

namespace NursingMarketplace.Api.Validation;

public static class ProblemDetailsInvalidModelStateFactory
{
    public static IActionResult Create(ActionContext context)
    {
        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors
                    .Select(error => error.ErrorMessage)
                    .ToArray());

        return new ProblemResponseResult(
            StatusCodes.Status400BadRequest,
            "VALIDATION_ERROR",
            "One or more validation errors occurred.",
            errors);
    }
}
