using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Bonatrans.Api.Services;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ApiException apiException)
        {
            return false;
        }

        logger.LogWarning(
            "API request rejected with {StatusCode}: {Title}. TraceId: {TraceId}",
            apiException.StatusCode,
            apiException.Title,
            httpContext.TraceIdentifier);

        ProblemDetails problem = apiException.Errors is not null
            ? new ValidationProblemDetails(apiException.Errors.ToDictionary(item => item.Key, item => item.Value))
            {
                Status = apiException.StatusCode,
                Title = apiException.Title,
                Detail = apiException.Message,
                Instance = httpContext.Request.Path
            }
            : new ProblemDetails
            {
                Status = apiException.StatusCode,
                Title = apiException.Title,
                Detail = apiException.Message,
                Instance = httpContext.Request.Path
            };

        problem.Extensions["traceId"] = httpContext.TraceIdentifier;
        if (apiException.Code is not null)
        {
            problem.Extensions["code"] = apiException.Code;
        }
        httpContext.Response.StatusCode = apiException.StatusCode;

        var problemContext = new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        };

        if (!await problemDetailsService.TryWriteAsync(problemContext))
        {
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        }

        return true;
    }
}
