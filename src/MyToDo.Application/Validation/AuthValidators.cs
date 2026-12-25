using FluentValidation;
using MyToDo.Application.Auth;

namespace MyToDo.Application.Validation;

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Request.Email)
            .NotEmpty().WithMessage("A valid email address is required.")
            .MaximumLength(320).WithMessage("The email address is too long.")
            .EmailAddress().WithMessage("A valid email address is required.");
        RuleFor(x => x.Request.Password)
            .NotEmpty().WithMessage("A password is required.")
            .MinimumLength(8).WithMessage("The password must be at least 8 characters.")
            .MaximumLength(128).WithMessage("The password is too long.");
        RuleFor(x => x.Request.DisplayName)
            .MaximumLength(200).WithMessage("The display name is too long.");
    }
}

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
