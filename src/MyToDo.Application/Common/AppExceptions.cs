namespace MyToDo.Application.Common;

public class AppException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed class BadRequestException(string message) : AppException(message, 400);

public sealed class UnauthorizedAppException(string message = "Authentication is required.") : AppException(message, 401);

public sealed class NotFoundException(string message = "The requested resource was not found.") : AppException(message, 404);
