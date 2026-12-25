using FluentValidation;
using MyToDo.Application.Lists;
using MyToDo.Application.Subtasks;
using MyToDo.Application.Tasks;

namespace MyToDo.Application.Validation;

public sealed class CreateListCommandValidator : AbstractValidator<CreateListCommand>
{
    public CreateListCommandValidator() =>
        RuleFor(x => x.Request.Name)
            .NotEmpty().WithMessage("A list name is required.")
            .MaximumLength(300).WithMessage("The list name is too long.");
}

public sealed class UpdateListCommandValidator : AbstractValidator<UpdateListCommand>
{
    public UpdateListCommandValidator() =>
        RuleFor(x => x.Request.Name)
            .NotEmpty().WithMessage("A list name is required.")
            .MaximumLength(300).WithMessage("The list name is too long.");
}

public sealed class CreateTaskCommandValidator : AbstractValidator<CreateTaskCommand>
{
    public CreateTaskCommandValidator()
    {
        RuleFor(x => x.Request.Title)
            .NotEmpty().WithMessage("A task title is required.")
            .MaximumLength(1000).WithMessage("The task title is too long.");
        RuleFor(x => x.Request.Notes)
            .MaximumLength(20000).WithMessage("The task notes are too long.");
        RuleFor(x => x.Request.ListId)
            .Must(id => string.IsNullOrWhiteSpace(id) || Guid.TryParse(id, out _))
            .WithMessage("Invalid listId.");
    }
}

public sealed class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    public UpdateTaskCommandValidator()
    {
        RuleFor(x => x.Request.Title)
            .NotEmpty().WithMessage("A task title is required.")
            .MaximumLength(1000).WithMessage("The task title is too long.");
        RuleFor(x => x.Request.Notes)
            .MaximumLength(20000).WithMessage("The task notes are too long.");
        RuleFor(x => x.Request.ListId)
            .Must(id => string.IsNullOrWhiteSpace(id) || Guid.TryParse(id, out _))
            .WithMessage("Invalid listId.");
    }
}

public sealed class MoveTaskCommandValidator : AbstractValidator<MoveTaskCommand>
{
    public MoveTaskCommandValidator() =>
        RuleFor(x => x.Request.ListId)
            .NotEmpty().WithMessage("A listId is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("Invalid listId.");
}

public sealed class AddSubtaskCommandValidator : AbstractValidator<AddSubtaskCommand>
{
    public AddSubtaskCommandValidator() =>
        RuleFor(x => x.Request.Title)
            .NotEmpty().WithMessage("A subtask title is required.")
            .MaximumLength(1000).WithMessage("The subtask title is too long.");
}

public sealed class UpdateSubtaskCommandValidator : AbstractValidator<UpdateSubtaskCommand>
{
    public UpdateSubtaskCommandValidator() =>
        RuleFor(x => x.Request.Title)
            .NotEmpty().WithMessage("A subtask title is required.")
            .MaximumLength(1000).WithMessage("The subtask title is too long.");
}
