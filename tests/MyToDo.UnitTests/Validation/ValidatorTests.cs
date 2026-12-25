using FluentValidation;
using MyToDo.Application.Auth;
using MyToDo.Application.Lists;
using MyToDo.Application.Subtasks;
using MyToDo.Application.Tasks;
using MyToDo.Application.Validation;
using MyToDo.UnitTests.TestSupport;
using Xunit;

namespace MyToDo.UnitTests.Validation;

public sealed class ValidatorTests
{
    private static void AssertValid<T>(AbstractValidator<T> validator, T request) =>
        Assert.Empty(validator.Validate(request).Errors);

    private static void AssertInvalid<T>(AbstractValidator<T> validator, T request, string message) =>
        Assert.Contains(validator.Validate(request).Errors, e => e.ErrorMessage == message);

    [Fact]
    public void RegisterCommandValidator_ValidRequest_Passes()
    {
        AssertValid(new RegisterCommandValidator(), new RegisterCommand(TestData.Register()));
    }

    [Theory]
    [InlineData("", "A valid email address is required.")]
    [InlineData("not-an-email", "A valid email address is required.")]
    public void RegisterCommandValidator_InvalidEmail_Fails(string email, string message)
    {
        AssertInvalid(new RegisterCommandValidator(), new RegisterCommand(TestData.Register(email: email)), message);
    }

    [Fact]
    public void RegisterCommandValidator_TooLongEmail_Fails()
    {
        var email = new string('a', 311) + "@example.com";
        AssertInvalid(new RegisterCommandValidator(), new RegisterCommand(TestData.Register(email: email)),
            "The email address is too long.");
    }

    [Theory]
    [InlineData("", "A password is required.")]
    [InlineData("short", "The password must be at least 8 characters.")]
    public void RegisterCommandValidator_InvalidPassword_Fails(string password, string message)
    {
        AssertInvalid(new RegisterCommandValidator(), new RegisterCommand(TestData.Register(password: password)), message);
    }

    [Fact]
    public void RegisterCommandValidator_TooLongPasswordOrDisplayName_Fails()
    {
        var validator = new RegisterCommandValidator();
        AssertInvalid(validator, new RegisterCommand(TestData.Register(password: new string('x', 129))),
            "The password is too long.");
        AssertInvalid(validator, new RegisterCommand(TestData.Register(displayName: new string('x', 201))),
            "The display name is too long.");
        AssertValid(validator, new RegisterCommand(TestData.Register(displayName: null)));
    }

    [Fact]
    public void LoginCommandValidator_ChecksRequiredAndMaxLengths()
    {
        var validator = new LoginCommandValidator();
        AssertValid(validator, new LoginCommand(TestData.Login()));
        AssertInvalid(validator, new LoginCommand(TestData.Login(email: "")), "Email and password are required.");
        AssertInvalid(validator, new LoginCommand(TestData.Login(password: "")), "Email and password are required.");
        AssertInvalid(validator, new LoginCommand(TestData.Login(email: new string('a', 321))), "The email address is too long.");
        AssertInvalid(validator, new LoginCommand(TestData.Login(password: new string('x', 129))), "The password is too long.");
    }

    [Fact]
    public void ListValidators_CheckRequiredNameAndMaxLength()
    {
        var create = new CreateListCommandValidator();
        var update = new UpdateListCommandValidator();

        AssertValid(create, new CreateListCommand(TestData.CreateList()));
        AssertValid(update, new UpdateListCommand(Guid.NewGuid(), TestData.UpdateList()));
        AssertInvalid(create, new CreateListCommand(TestData.CreateList("")), "A list name is required.");
        AssertInvalid(update, new UpdateListCommand(Guid.NewGuid(), TestData.UpdateList("   ")), "A list name is required.");
        AssertInvalid(create, new CreateListCommand(TestData.CreateList(new string('x', 301))), "The list name is too long.");
        AssertInvalid(update, new UpdateListCommand(Guid.NewGuid(), TestData.UpdateList(new string('x', 301))), "The list name is too long.");
    }

    [Fact]
    public void TaskValidators_CheckTitleNotesAndOptionalListId()
    {
        var create = new CreateTaskCommandValidator();
        var update = new UpdateTaskCommandValidator();
        var listId = Guid.NewGuid().ToString();

        AssertValid(create, new CreateTaskCommand(TestData.CreateTask(listId)));
        AssertValid(update, new UpdateTaskCommand(Guid.NewGuid(), TestData.UpdateTask(listId)));
        AssertValid(create, new CreateTaskCommand(TestData.CreateTask(listId: null)));
        AssertValid(update, new UpdateTaskCommand(Guid.NewGuid(), TestData.UpdateTask(listId: "")));

        AssertInvalid(create, new CreateTaskCommand(TestData.CreateTask(listId, "")), "A task title is required.");
        AssertInvalid(update, new UpdateTaskCommand(Guid.NewGuid(), TestData.UpdateTask(listId, "")), "A task title is required.");
        AssertInvalid(create, new CreateTaskCommand(TestData.CreateTask(listId, new string('x', 1001))), "The task title is too long.");
        AssertInvalid(update, new UpdateTaskCommand(Guid.NewGuid(), TestData.UpdateTask(listId, notes: new string('x', 20001))),
            "The task notes are too long.");
        AssertInvalid(create, new CreateTaskCommand(TestData.CreateTask("not-a-guid")), "Invalid listId.");
        AssertInvalid(update, new UpdateTaskCommand(Guid.NewGuid(), TestData.UpdateTask("not-a-guid")), "Invalid listId.");
    }

    [Fact]
    public void MoveTaskCommandValidator_RequiresValidListId()
    {
        var validator = new MoveTaskCommandValidator();
        var id = Guid.NewGuid();

        AssertValid(validator, new MoveTaskCommand(id, new MyToDo.Application.Dtos.MoveTaskRequest(Guid.NewGuid().ToString())));
        AssertInvalid(validator, new MoveTaskCommand(id, new MyToDo.Application.Dtos.MoveTaskRequest("")), "A listId is required.");
        AssertInvalid(validator, new MoveTaskCommand(id, new MyToDo.Application.Dtos.MoveTaskRequest("bad")), "Invalid listId.");
    }

    [Fact]
    public void SubtaskValidators_CheckTitleAndMaxLength()
    {
        var add = new AddSubtaskCommandValidator();
        var update = new UpdateSubtaskCommandValidator();
        var taskId = Guid.NewGuid();

        AssertValid(add, new AddSubtaskCommand(taskId, TestData.CreateSubtask()));
        AssertValid(update, new UpdateSubtaskCommand(taskId, Guid.NewGuid(), TestData.UpdateSubtask()));
        AssertInvalid(add, new AddSubtaskCommand(taskId, TestData.CreateSubtask("")), "A subtask title is required.");
        AssertInvalid(update, new UpdateSubtaskCommand(taskId, Guid.NewGuid(), TestData.UpdateSubtask("")),
            "A subtask title is required.");
        AssertInvalid(add, new AddSubtaskCommand(taskId, TestData.CreateSubtask(new string('x', 1001))),
            "The subtask title is too long.");
        AssertInvalid(update, new UpdateSubtaskCommand(taskId, Guid.NewGuid(), TestData.UpdateSubtask(new string('x', 1001))),
            "The subtask title is too long.");
    }
}
