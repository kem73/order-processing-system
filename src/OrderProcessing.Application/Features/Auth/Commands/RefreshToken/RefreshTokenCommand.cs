using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Auth.Commands.Login;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Auth.Commands.RefreshToken;

public sealed record RefreshTokenCommand(string RefreshToken, string? IpAddress) : IRequest<Result<LoginResponse>>;

public sealed class RefreshTokenCommandValidator : AbstractValidator<RefreshTokenCommand>
{
    public RefreshTokenCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class RefreshTokenCommandHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService, IUnitOfWork unitOfWork)
    : IRequestHandler<RefreshTokenCommand, Result<LoginResponse>>
{
    public async Task<Result<LoginResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (user is null)
            return Result.Failure<LoginResponse>(Error.Validation("Auth.InvalidToken", "Invalid refresh token."));

        var token = user.RefreshTokens.First(t => t.Token == request.RefreshToken);
        if (!token.IsActive)
            return Result.Failure<LoginResponse>(Error.Validation("Auth.InvalidToken", "Refresh token expired or revoked."));

        user.RevokeRefreshToken(request.RefreshToken, request.IpAddress);

        var roles = new[] { user.Role.ToString() };
        var accessToken = jwtTokenService.GenerateAccessToken(
            user.Id, user.Email.Value, roles, AuthPermissionMapper.GetPermissions(user.Role));
        var newRefreshToken = jwtTokenService.GenerateRefreshToken();
        var expiresAt = DateTime.UtcNow.AddDays(7);

        user.IssueRefreshToken(newRefreshToken, expiresAt, request.IpAddress);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(new LoginResponse(accessToken, newRefreshToken, expiresAt));
    }
}
