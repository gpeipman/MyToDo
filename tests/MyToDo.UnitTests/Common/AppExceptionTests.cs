using MyToDo.Application.Common;
using Xunit;

namespace MyToDo.UnitTests.Common;

public sealed class AppExceptionTests
{
    [Fact]
    public void Exceptions_HaveExpectedStatusCodes()
    {
        Assert.Equal(400, new BadRequestException("bad").StatusCode);
        Assert.Equal(401, new UnauthorizedAppException().StatusCode);
        Assert.Equal(404, new NotFoundException().StatusCode);
        Assert.Equal(403, new AppException("forbidden", 403).StatusCode);
        Assert.Equal("Authentication is required.", new UnauthorizedAppException().Message);
        Assert.Equal("The requested resource was not found.", new NotFoundException().Message);
    }
}
