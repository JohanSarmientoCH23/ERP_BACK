namespace ErpMinero.Domain.Common;

public enum DomainErrorType
{
    Validation = 0,
    NotFound = 1,
    Conflict = 2,
    Unauthorized = 3,
    Forbidden = 4
}

public class DomainException : Exception
{
    public string Code { get; }
    public DomainErrorType ErrorType { get; }

    public DomainException(string code, string message, DomainErrorType errorType = DomainErrorType.Validation)
        : base(message)
    {
        Code = code;
        ErrorType = errorType;
    }

    public static DomainException Validation(string code, string message) =>
        new(code, message, DomainErrorType.Validation);

    public static DomainException NotFound(string code, string message) =>
        new(code, message, DomainErrorType.NotFound);

    public static DomainException Conflict(string code, string message) =>
        new(code, message, DomainErrorType.Conflict);

    public static DomainException Unauthorized(string code, string message) =>
        new(code, message, DomainErrorType.Unauthorized);

    public static DomainException Forbidden(string code, string message) =>
        new(code, message, DomainErrorType.Forbidden);
}
