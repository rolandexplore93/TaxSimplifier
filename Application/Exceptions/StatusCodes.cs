using HttpStatusCodes = Microsoft.AspNetCore.Http.StatusCodes;

namespace Application.Exceptions;

public class StatusCodes
{
    public const int Unknown = 0;
    public const int BadRequest = HttpStatusCodes.Status400BadRequest;
    public const int Unauthorized = HttpStatusCodes.Status401Unauthorized;
    public const int Forbidden = HttpStatusCodes.Status403Forbidden;
    public const int NotFound = HttpStatusCodes.Status404NotFound;
    public const int RequestTimeout = HttpStatusCodes.Status408RequestTimeout;
    public const int Conflict = HttpStatusCodes.Status409Conflict;
    public const int PreconditionFailed = HttpStatusCodes.Status412PreconditionFailed;
    public const int PayloadTooLarge = HttpStatusCodes.Status413PayloadTooLarge;
    public const int UnsupportedMediaType = HttpStatusCodes.Status415UnsupportedMediaType;
    public const int RangeNotSatisfiable = HttpStatusCodes.Status416RangeNotSatisfiable;
    public const int ExpectationFailed = HttpStatusCodes.Status417ExpectationFailed;
    public const int ImATeapot = HttpStatusCodes.Status418ImATeapot;
    public const int MisdirectedRequest = HttpStatusCodes.Status421MisdirectedRequest;
    public const int UnprocessableEntity = HttpStatusCodes.Status422UnprocessableEntity;
    public const int TooManyRequests = HttpStatusCodes.Status429TooManyRequests;
    public const int UnavailableForLegalReasons = HttpStatusCodes.Status451UnavailableForLegalReasons;
    public const int InternalServerError = HttpStatusCodes.Status500InternalServerError;
    public const int NotImplemented = HttpStatusCodes.Status501NotImplemented;
    public const int ServiceUnavailable = HttpStatusCodes.Status503ServiceUnavailable;
    public const int GatewayTimeout = HttpStatusCodes.Status504GatewayTimeout;
}