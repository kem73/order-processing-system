using OrderProcessing.Api.Constants;
using Serilog;

namespace OrderProcessing.Api.Middleware;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HttpHeaders.CorrelationId].FirstOrDefault()
            ?? Guid.NewGuid().ToString();

        context.Items["CorrelationId"] = correlationId;
        context.Response.Headers[HttpHeaders.CorrelationId] = correlationId;

        using (Serilog.Context.LogContext.PushProperty("CorrelationId", correlationId))
            await next(context);
    }
}
