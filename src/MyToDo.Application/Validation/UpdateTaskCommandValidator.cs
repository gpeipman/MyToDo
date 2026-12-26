using FluentValidation;
using MyToDo.Application.Lists;
using MyToDo.Application.Subtasks;
using MyToDo.Application.Tasks;

namespace MyToDo.Application.Validation;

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
