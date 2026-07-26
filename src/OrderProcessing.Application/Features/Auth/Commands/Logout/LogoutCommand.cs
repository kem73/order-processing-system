using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Auth.Commands.Logout;

public sealed record LogoutCommand(string RefreshToken, string? AccessTokenJti, DateTime? AccessTokenExpiresAt, string? IpAddress) : IRequest<Result>;

public sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty();
    }
}

public sealed class LogoutCommandHandler(
    IUserRepository userRepository,
    ITokenRevocationService tokenRevocationService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<LogoutCommand, Result>
{
    public async Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByRefreshTokenAsync(request.RefreshToken, cancellationToken);
        if (user is not null)
        {
            user.RevokeRefreshToken(request.RefreshToken, request.IpAddress);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.AccessTokenJti) && request.AccessTokenExpiresAt.HasValue)
            await tokenRevocationService.RevokeTokenAsync(request.AccessTokenJti, request.AccessTokenExpiresAt.Value, cancellationToken);

        return Result.Success();
    }
}
