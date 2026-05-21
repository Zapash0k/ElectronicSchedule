using System.Net;
using Schedule.BLL.Exceptions;

namespace Schedule.API.Infrastructure;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ScheduleException ex)
        {
            await WriteErrorAsync(context, (int)ex.StatusCode, ex.Message);
        }
        catch (Exception)
        {
            await WriteErrorAsync(context, 500, "Внутрішня помилка сервера.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
}