using Learn_IoT.Services;
using Microsoft.AspNetCore.Mvc;

namespace Learn_IoT.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult Respond(ServiceResult result)
    {
        if (result.Value is DownloadContent file)
        {
            Response.Headers.XContentTypeOptions = "nosniff";
            return File(file.Bytes, file.ContentType, enableRangeProcessing: file.EnableRangeProcessing);
        }

        return result.Kind switch
        {
            ResultKind.Success => Ok(result.Value),
            ResultKind.Created => StatusCode(201, result.Value),
            ResultKind.Done => NoContent(),
            ResultKind.Missing => NotFound(),
            ResultKind.Forbidden => Forbid(),
            ResultKind.Invalid => BadRequest(new { message = result.Value }),
            ResultKind.Conflict => Conflict(new { message = result.Value }),
            ResultKind.Denied => Unauthorized(new { message = result.Value }),
            _ => throw new InvalidOperationException("Unsupported service result.")
        };
    }
}
