
namespace SurveyBasket.API.Services.Implementations;

public class UserService(UserManager<ApplicationUser> userManager, ApplicationDbContext context, RoleManager<ApplicationRole> roleManager, IEmailConfirmationService emailConfirmationService) : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager = userManager;
    private readonly ApplicationDbContext _context = context;
    private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
    private readonly IEmailConfirmationService _emailConfirmationService = emailConfirmationService;

    public async Task<IEnumerable<UserResponse>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Users
        .Select(u => new UserResponse(
            u.Id,
            u.FirstName,
            u.LastName,
            u.Email!,
            u.IsDisabled,
            _context.UserRoles
                .Where(ur => ur.UserId == u.Id)
                .Join(
                    _context.Roles,
                    ur => ur.RoleId,
                    r => r.Id,
                    (ur, r) => r.Name!
                )
                .ToList()
        ))
        .ToListAsync(cancellationToken);
    }

    public async Task<Result<UserResponse>> GetDetailsAsync(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
        {
            return Result<UserResponse>.Failure(UserErrors.NotFound);
        }

        var userRoles = await _userManager.GetRolesAsync(user);

        var response = new UserResponse
        (
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email!,
            user.IsDisabled,
            userRoles
        );

        return Result<UserResponse>.Success(response);
    }

    public async Task<Result<UserResponse>> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Check duplicated email
        var emailExists = await _userManager.Users.AnyAsync(x => x.Email == request.Email, cancellationToken);

        if (emailExists)
            return Result<UserResponse>.Failure(UserErrors.DuplicatedEmail);


        // 2. Determine roles
        var requestedRoles = request.Roles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .ToList() ?? [];

        if (requestedRoles.Count == 0)
            requestedRoles.Add(DefaultRoles.MemberRoleName);


        // 3. Check that all roles exist and are not deleted
        var normalizedRoles = requestedRoles
            .Select(r => _roleManager.NormalizeKey(r))
            .ToList();

        var validRoles = await _roleManager.Roles
            .Where(r => normalizedRoles.Contains(r.NormalizedName!) && !r.IsDeleted)
            .Select(r => r.Name!)
            .ToListAsync(cancellationToken);

        if (validRoles.Count != requestedRoles.Count)
            return Result<UserResponse>.Failure(UserErrors.InvalidRoles);


        // 4. Create user
        var user = new ApplicationUser
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            UserName = request.Email,
            EmailConfirmed = false
        };

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var createResult = await _userManager.CreateAsync(user, request.Password);

        if (!createResult.Succeeded)
        {
            var error = createResult.Errors.First();

            return Result<UserResponse>.Failure(
                new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));
        }


        // 5. Assign roles
        var roleResult = await _userManager.AddToRolesAsync(user, validRoles);

        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            var error = roleResult.Errors.First();

            return Result<UserResponse>.Failure(
                new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));
        }


        // 6. Commit transaction
        await transaction.CommitAsync(cancellationToken);

        await _emailConfirmationService.SendConfirmationAsync(user, cancellationToken);


        // 7. Prepare response
        var response = new UserResponse(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email!,
            user.IsDisabled,
            validRoles
        );

        return Result<UserResponse>.Success(response);
    }

    public async Task<Result> UpdateAsync(string id, UpdateUserRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Get user
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
            return Result.Failure(UserErrors.NotFound);

        // 2. Check duplicated email
        var emailChanged = !string.Equals(user.Email, request.Email, StringComparison.OrdinalIgnoreCase);

        if (emailChanged)
        {
            var emailExists = await _userManager.Users.AnyAsync(x => x.Email == request.Email && x.Id != id, cancellationToken);

            if (emailExists)
                return Result.Failure(UserErrors.DuplicatedEmail);
        }

        // 3. Validate requested roles
        var requestedRoles = request.Roles?
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? [];

        var normalizedRoles = requestedRoles
            .Select(r => _roleManager.NormalizeKey(r))
            .ToList();

        var allowedRoles = await _roleManager.Roles
            .Where(r => normalizedRoles.Contains(r.NormalizedName!) && !r.IsDeleted)
            .Select(r => r.Name!)
            .ToListAsync(cancellationToken);

        if (allowedRoles.Count != requestedRoles.Count)
            return Result.Failure(UserErrors.InvalidRoles);

        // 4. Begin transaction
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        // 5. Update user properties
        user.FirstName = request.FirstName;
        user.LastName = request.LastName;
        user.IsDisabled = request.IsDisabled;

        if (emailChanged)
        {
            user.Email = request.Email;
            user.UserName = request.Email;
            user.EmailConfirmed = false;
        }

        var updateResult = await _userManager.UpdateAsync(user);

        if (!updateResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            var error = updateResult.Errors.First();

            return Result.Failure(
                new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));
        }

        // 6. Replace existing roles
        var currentRoles = await _userManager.GetRolesAsync(user);

        var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);

        if (!removeResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            var error = removeResult.Errors.First();

            return Result.Failure(
                new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));
        }

        var addResult = await _userManager.AddToRolesAsync(user, allowedRoles);

        if (!addResult.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);

            var error = addResult.Errors.First();

            return Result.Failure(
                new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));
        }

        // 7. Commit transaction
        await transaction.CommitAsync(cancellationToken);

        // 8. Send confirmation email if email changed
        if (emailChanged)
        {
            await _emailConfirmationService.SendConfirmationAsync(user, cancellationToken);
        }

        // 9. Return response
        var response = new UserResponse(
            user.Id,
            user.FirstName,
            user.LastName,
            user.Email!,
            user.IsDisabled,
            allowedRoles);

        return Result.Success();
    }

    public async Task<Result> ToggleStatus(string id)
    {
        var user = await _userManager.FindByIdAsync(id);

        if (user is null)
            return Result.Failure(UserErrors.NotFound);

        user.IsDisabled = !user.IsDisabled;
        var result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            var error = result.Errors.First();

            return Result.Failure(new Error(error.Code, error.Description, StatusCodes.Status400BadRequest));
        }

        return Result.Success();
    }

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
