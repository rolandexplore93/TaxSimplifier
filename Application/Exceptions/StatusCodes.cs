namespace Application.Exceptions;

public class StatusCodes
{
    public const int UnknownExceptionCode = 0;
    public const int BadRequestExceptionCode = 400;
    public const int UnauthorizedExceptionCode = 401;
    public const int ForbiddenExceptionCode = 403;
    public const int NotFoundExceptionCode = 404;
    public const int RequestTimeoutExceptionCode = 408;
    public const int ConflictExceptionCode = 409;
    public const int PreconditionFailedExceptionCode = 412;
    public const int PayloadTooLargeExceptionCode = 413;
    public const int UnsupportedMediaTypeExceptionCode = 415;
    public const int RangeNotSatisfiableExceptionCode = 416;
    public const int ExpectationFailedExceptionCode = 417;
    public const int ImATeapotExceptionCode = 418;
    public const int MisdirectedRequestExceptionCode = 421;
    public const int UnprocessableEntityExceptionCode = 422;
    public const int TooManyRequestsExceptionCode = 429;
    public const int UnavailableForLegalReasonsExceptionCode = 451;
    public const int InternalServerErrorExceptionCode = 500;
    public const int NotImplementedExceptionCode = 501;
    public const int ServiceUnavailableExceptionCode = 503;
    public const int GatewayTimeoutExceptionCode = 504;
}

public enum ErrorCodes
{
    InvalidReferralCode = 5000
}