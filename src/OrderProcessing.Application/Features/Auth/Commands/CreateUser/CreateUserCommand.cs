using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Domain.Entities.Identity;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Auth.Commands.CreateUser;

public sealed record CreateUserCommand(
    string Email, string Password, string FirstName, string LastName, string Role)
    : IRequest<Result<CreateUserResponse>>;

public sealed record CreateUserResponse(Guid UserId, string Email, string Role);

public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Role).NotEmpty().Must(r => Enum.TryParse<UserRole>(r, true, out _))
            .WithMessage("Role must be a valid user role.");
    }
}

public sealed class CreateUserCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork) : IRequestHandler<CreateUserCommand, Result<CreateUserResponse>>
{
    public async Task<Result<CreateUserResponse>> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<UserRole>(request.Role, true, out var role))
            return Result.Failure<CreateUserResponse>(Error.Validation("Auth.InvalidRole", "Invalid role specified."));

        if (await userRepository.EmailExistsAsync(request.Email, cancellationToken))
            return Result.Failure<CreateUserResponse>(Error.Conflict("Auth.EmailExists", "Email already registered."));

        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
            return Result.Failure<CreateUserResponse>(emailResult.Error);

        var user = User.Create(
            emailResult.Value,
            passwordHasher.Hash(request.Password),
            request.FirstName,
            request.LastName,
            role);

        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new CreateUserResponse(user.Id, user.Email.Value, user.Role.ToString()));
    }
}
