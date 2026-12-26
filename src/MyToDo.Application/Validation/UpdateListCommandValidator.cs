using FluentValidation;
using MyToDo.Application.Lists;
using MyToDo.Application.Subtasks;
using MyToDo.Application.Tasks;

namespace MyToDo.Application.Validation;

public sealed class UpdateListCommandValidator : AbstractValidator<UpdateListCommand>
{
    public UpdateListCommandValidator() =>
        RuleFor(x => x.Request.Name)
            .NotEmpty().WithMessage("A list name is required.")
            .MaximumLength(300).WithMessage("The list name is too long.");
}
