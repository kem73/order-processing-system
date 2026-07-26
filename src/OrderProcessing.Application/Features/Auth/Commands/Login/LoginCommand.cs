using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password, string? IpAddress) : IRequest<Result<LoginResponse>>;

public sealed record LoginResponse(string AccessToken, string RefreshToken, DateTime ExpiresAt);

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenService jwtTokenService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<LoginCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null || !user.IsActive)
            return Result.Failure<LoginResponse>(Error.Validation("Auth.InvalidCredentials", "Invalid email or password."));

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
            return Result.Failure<LoginResponse>(Error.Validation("Auth.InvalidCredentials", "Invalid email or password."));

        var roles = new[] { user.Role.ToString() };
        var accessToken = jwtTokenService.GenerateAccessToken(
            user.Id, user.Email.Value, roles, AuthPermissionMapper.GetPermissions(user.Role));
        var refreshToken = jwtTokenService.GenerateRefreshToken();
        var expiresAt = DateTime.UtcNow.AddDays(7);

        user.IssueRefreshToken(refreshToken, expiresAt, request.IpAddress);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new LoginResponse(accessToken, refreshToken, expiresAt));
    }
}
