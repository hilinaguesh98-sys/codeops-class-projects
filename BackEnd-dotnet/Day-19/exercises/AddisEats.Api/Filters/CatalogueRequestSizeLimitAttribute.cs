using AddisEats.Api.Models;
using AddisEats.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AddisEats.Api.Filters;

[AttributeUsage(AttributeTargets.Method)]
public sealed class CatalogueRequestSizeLimitAttribute : Attribute, IAsyncResourceFilter, IOrderedFilter
{
    public int Order => -800;

    public async Task OnResourceExecutionAsync(
        ResourceExecutingContext context,
        ResourceExecutionDelegate next)
    {
        if (context.HttpContext.Request.ContentLength is > PhotoUploadValidator.MaxFileSizeBytes)
        {
            context.Result = new ObjectResult(new PhotoUploadError(
                "PHOTO_REQUEST_TOO_LARGE",
                "The request must not exceed five megabytes."))
            {
                StatusCode = StatusCodes.Status413PayloadTooLarge
            };
            return;
        }

        await next();
    }
}
