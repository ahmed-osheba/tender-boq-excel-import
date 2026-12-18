namespace TechOffice.Sample.Common;

/// <summary>A business-rule failure shown to the user as-is (HTTP 400/401/404).</summary>
public sealed class AppException(string message, int status = StatusCodes.Status400BadRequest, string? field = null) : Exception(message)
{
    public int Status { get; } = status;
    public string? Field { get; } = field;
}

public static class ErrorHandling
{
    /// <summary>Turns <see cref="AppException"/> into RFC 7807 problem details with an Arabic message.</summary>
    public static IApplicationBuilder UseAppErrors(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        try { await next(); }
        catch (AppException ex)
        {
            ctx.Response.StatusCode = ex.Status;
            var errors = ex.Field is null ? null : new Dictionary<string, string[]> { [ex.Field] = [ex.Message] };
            await Results.Problem(title: ex.Message, statusCode: ex.Status, extensions: errors is null ? null : new Dictionary<string, object?> { ["errors"] = errors })
                .ExecuteAsync(ctx);
        }
    });
}
