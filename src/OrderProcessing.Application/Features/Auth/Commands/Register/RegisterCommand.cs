using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Domain.Entities.Identity;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Auth.Commands.Register;

public sealed record RegisterCommand(string Email, string Password, string FirstName, string LastName)
    : IRequest<Result<RegisterResponse>>;

public sealed record RegisterResponse(Guid UserId, string Email);

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
    }
}

public sealed class RegisterCommandHandler(IUserRepository userRepository, IPasswordHasher passwordHasher, IUnitOfWork unitOfWork)
    : IRequestHandler<RegisterCommand, Result<RegisterResponse>>
{
    public async Task<Result<RegisterResponse>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        if (await userRepository.EmailExistsAsync(request.Email, cancellationToken))
            return Result.Failure<RegisterResponse>(Error.Conflict("Auth.EmailExists", "Email already registered."));

        var emailResult = Email.Create(request.Email);
        if (emailResult.IsFailure)
            return Result.Failure<RegisterResponse>(emailResult.Error);

        var user = User.Create(
            emailResult.Value,
            passwordHasher.Hash(request.Password),
            request.FirstName,
            request.LastName,
            UserRole.Customer);

        await userRepository.AddAsync(user, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new RegisterResponse(user.Id, user.Email.Value));
    }
}
