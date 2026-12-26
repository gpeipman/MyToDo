using FluentValidation;
using MyToDo.Application.Lists;
using MyToDo.Application.Subtasks;
using MyToDo.Application.Tasks;

namespace MyToDo.Application.Validation;

public sealed class AddSubtaskCommandValidator : AbstractValidator<AddSubtaskCommand>
{
    public AddSubtaskCommandValidator() =>
        RuleFor(x => x.Request.Title)
            .NotEmpty().WithMessage("A subtask title is required.")
            .MaximumLength(1000).WithMessage("The subtask title is too long.");
}
