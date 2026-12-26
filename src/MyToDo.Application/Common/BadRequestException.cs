namespace MyToDo.Application.Common;

public sealed class BadRequestException(string message) : AppException(message, 400);
