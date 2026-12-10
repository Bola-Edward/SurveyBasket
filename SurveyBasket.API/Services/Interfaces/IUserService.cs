
namespace SurveyBasket.API.Services.Interfaces;

public interface IUserService
{
    Task<Result<UserProfileResponse>> GetProfileAsync(string userId);
    Task<Result> UpdateProfileAsync(string userId, UpdateProfileRequest request);
    Task<IEnumerable<UserResponse>> GetAllAsync(CancellationToken cancellation = default);
    Task<Result<UserResponse>> GetDetailsAsync(string id);
    Task<Result<UserResponse>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<Result> UpdateAsync(string id, UpdateUserRequest request, CancellationToken cancellationToken = default);
    Task<Result> ToggleStatus(string id);
    Task<Result> ChangePasswordAsync(string userId, ChangePasswordRequest request);
}
