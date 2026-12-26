namespace MyToDo.Application.Common;

public sealed class NotFoundException(string message = "The requested resource was not found.") : AppException(message, 404);
