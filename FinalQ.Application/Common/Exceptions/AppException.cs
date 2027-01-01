namespace FinalQ.Application.Common;

public class AppException(int status, string code, string message) : Exception(message)
{
    public int Status { get; } = status;
    public string Code { get; } = code;

    public static AppException Invalid(string message) => new(400, "validation", message);
    public static AppException Unauthorized(string message) => new(401, "unauthorized", message);
    public static AppException NotFound(string what) => new(404, "not_found", $"{what} not found.");
    public static AppException Conflict(string message) => new(409, "conflict", message);
}
