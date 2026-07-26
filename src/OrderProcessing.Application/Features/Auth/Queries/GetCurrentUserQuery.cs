using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Auth.Queries;

public sealed record CurrentUserDto(
    Guid UserId, string Email, string FirstName, string LastName,
    string Role, IReadOnlyList<string> Permissions);

public sealed record GetCurrentUserQuery : IRequest<Result<CurrentUserDto>>;

public sealed class GetCurrentUserQueryHandler(
    ICurrentUserService currentUser,
    IUserRepository userRepository) : IRequestHandler<GetCurrentUserQuery, Result<CurrentUserDto>>
{
    public async Task<Result<CurrentUserDto>> Handle(GetCurrentUserQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
            return Result.Failure<CurrentUserDto>(Error.Validation("Auth.Unauthorized", "User is not authenticated."));

        var user = await userRepository.GetByIdAsync(currentUser.UserId.Value, cancellationToken);
        if (user is null)
            return Result.Failure<CurrentUserDto>(Error.NotFound("Auth.UserNotFound", "User not found."));

        return Result.Success(new CurrentUserDto(
            user.Id,
            user.Email.Value,
            user.FirstName,
            user.LastName,
            user.Role.ToString(),
            currentUser.Permissions.ToList()));
    }
}
