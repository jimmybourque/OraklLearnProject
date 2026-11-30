using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.Http;

namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex;

public sealed class RequestGateMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, StorageMutex storageMutex)
    {
        if (HttpMethods.IsOptions(context.Request.Method) ||
            !storageMutex.IsLocked ||
            !RequiresActiveMutex(context))
        {
            await next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status423Locked;
        await context.Response.WriteAsJsonAsync(new ResultMessageDto(
            CoreCodes.DataIntegrityMutex_ApiLocked,
            CoreMessages.DataIntegrityMutex_ApiLocked));
    }

    private static bool RequiresActiveMutex(HttpContext context)
    {
        return context.GetEndpoint()?.Metadata.GetMetadata<RequiredUnlockedDataMutexAttribute>() is not null;
    }
}