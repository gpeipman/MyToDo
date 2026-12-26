using FluentValidation;
using MyToDo.Application.Auth;

namespace MyToDo.Application.Validation;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Request.Email)
            .NotEmpty().WithMessage("Email and password are required.")
            .MaximumLength(320).WithMessage("The email address is too long.");
        RuleFor(x => x.Request.Password)
            .NotEmpty().WithMessage("Email and password are required.")
            .MaximumLength(128).WithMessage("The password is too long.");
    }
}
