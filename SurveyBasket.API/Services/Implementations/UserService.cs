
namespace SurveyBasket.API.Services.Implementations;

public class UserService(UserManager<ApplicationUser> userManager) : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;


    public async Task<Result<UserProfileResponse>> GetProfileAsync(string userId)
    {
        var user = await _userManager.Users
            .Where(x => x.Id == userId)
            .ProjectToType<UserProfileResponse>()
            .SingleOrDefaultAsync();

        if (user is null)
            return Result<UserProfileResponse>.Failure(UserErrors.NotFound);

        return Result<UserProfileResponse>.Success(user);
    }

    public async Task<Result> UpdateProfileAsync(string userId, UpdateProfileRequest request)
    {
        var affectedRows = await _userManager.Users
        .Where(x => x.Id == userId)
        .ExecuteUpdateAsync(setters =>
            setters
                .SetProperty(x => x.FirstName, request.FirstName)
                .SetProperty(x => x.LastName, request.LastName)
        );

        if (affectedRows > 0)
            return Result.Success();

        return Result.Failure(UserErrors.NotFound);
    }

    public async Task<Result> ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId);

        if (user is null)
            return Result.Failure(UserErrors.NotFound);

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);

        if (result.Succeeded)
            return Result.Success();

        return Result.Failure(UserErrors.InvalidCurrentPassword);
    }
}
