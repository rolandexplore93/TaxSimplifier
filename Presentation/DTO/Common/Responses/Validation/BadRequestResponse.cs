using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Presentation.DTO.Common.Responses.Validation;

public class BadRequestResponse : BaseResponse<object>
{
    public BadRequestResponse(ModelStateDictionary modelState) : base(false, MapModelStateToMessage(modelState), null)
    {
    }

    private static string MapModelStateToMessage(ModelStateDictionary modelState)
    {
        return modelState.Keys.Aggregate(
            "",
            (s, key) => modelState[key].Errors.Aggregate(
                s,
                (ss, modelError) => ss + (modelError.ErrorMessage + ' ')
            )
        ).TrimEnd();
    }
}
