using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Presentation.DTO.Common.Responses.Validation;

public class BadRequestObjectResult : ObjectResult
{
    public BadRequestObjectResult(ModelStateDictionary modelState) : base(new BadRequestResponse(modelState))
    {
        StatusCode = StatusCodes.Status422UnprocessableEntity;
    }
}
