namespace MyToDo.Application.Common;

public sealed class UnauthorizedAppException(string message = "Authentication is required.") : AppException(message, 401);
