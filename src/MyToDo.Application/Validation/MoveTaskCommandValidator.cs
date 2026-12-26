using FluentValidation;
using MyToDo.Application.Lists;
using MyToDo.Application.Subtasks;
using MyToDo.Application.Tasks;

namespace MyToDo.Application.Validation;

public sealed class MoveTaskCommandValidator : AbstractValidator<MoveTaskCommand>
{
    public MoveTaskCommandValidator() =>
        RuleFor(x => x.Request.ListId)
            .NotEmpty().WithMessage("A listId is required.")
            .Must(id => Guid.TryParse(id, out _)).WithMessage("Invalid listId.");
}
