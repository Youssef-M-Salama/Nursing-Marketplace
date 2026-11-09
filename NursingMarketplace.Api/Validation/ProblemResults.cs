using Microsoft.AspNetCore.Mvc;

namespace NursingMarketplace.Api.Validation;

public static class ProblemResults
{
    public static IActionResult Unauthorized()
        => new ProblemResponseResult(
            StatusCodes.Status401Unauthorized,
            "UNAUTHORIZED",
            "Unauthorized");
}
