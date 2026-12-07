
namespace SurveyBasket.API.Services.Implementations;

public class RoleService(RoleManager<ApplicationRole> roleManager, ApplicationDbContext context) : IRoleService
{
    private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
    private readonly ApplicationDbContext _context = context;

    public async Task<IEnumerable<RoleResponse>> GetAllAsync(bool? includeDisabled = false, CancellationToken cancellationToken = default)
    {
        return await _roleManager.Roles
            .Where(r => !r.IsDefault && (!r.IsDeleted || includeDisabled == true))
            .ProjectToType<RoleResponse>()
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<RoleDetailsResponse>> GetDetailsAsync(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);

        if (role is null)
        {
            return Result<RoleDetailsResponse>.Failure(RoleErrors.NotFound);
        }

        var permissions = await _roleManager.GetClaimsAsync(role);

        var response = new RoleDetailsResponse(
            role.Id,
            role.Name!,
            role.IsDeleted,
            permissions
            .Where(x => x.Type == DefaultPermissions.Type)
            .Select(x => x.Value));

        return Result<RoleDetailsResponse>.Success(response);
    }

    public async Task<Result<RoleDetailsResponse>> AddAsync(RoleRequest request, CancellationToken cancellationToken = default)
    {
        var roleExists = await _roleManager.RoleExistsAsync(request.Name);

        if (roleExists)
            return Result<RoleDetailsResponse>.Failure(RoleErrors.DuplicatedName);

        var allowedPermissions = DefaultPermissions.GetAllPermissions();

        if (request.Permissions.Except(allowedPermissions).Any())
            return Result<RoleDetailsResponse>.Failure(RoleErrors.InvalidPermissions);

        await using var transaction =
            await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var role = new ApplicationRole
            {
                Name = request.Name
            };

            var result = await _roleManager.CreateAsync(role);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<RoleDetailsResponse>.Failure(RoleErrors.CreateFailed);
            }

            var permissions = request.Permissions
                .Select(permission => new IdentityRoleClaim<string>
                {
                    RoleId = role.Id,
                    ClaimType = DefaultPermissions.Type,
                    ClaimValue = permission
                });

            await _context.Set<IdentityRoleClaim<string>>()
                .AddRangeAsync(permissions, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            var response = new RoleDetailsResponse(
                role.Id,
                role.Name!,
                role.IsDeleted,
                request.Permissions);

            return Result<RoleDetailsResponse>.Success(response);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }



    public async Task<Result> UpdateAsync(string id, RoleRequest request, CancellationToken cancellationToken = default)
    {
        var role = await _roleManager.FindByIdAsync(id);

        if (role is null)
            return Result<RoleDetailsResponse>.Failure(RoleErrors.NotFound);

        if (role.IsDefault)
            return Result<RoleDetailsResponse>.Failure(RoleErrors.DefaultRoleCannotBeUpdated);

        var roleExists = await _roleManager.Roles.AnyAsync(r => r.Name == request.Name && r.Id != id, cancellationToken);

        if (roleExists)
            return Result<RoleDetailsResponse>.Failure(RoleErrors.DuplicatedName);

        var allowedPermissions = DefaultPermissions.GetAllPermissions();

        if (request.Permissions.Except(allowedPermissions).Any())
            return Result<RoleDetailsResponse>.Failure(RoleErrors.InvalidPermissions);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            role.Name = request.Name;

            var updateResult = await _roleManager.UpdateAsync(role);

            if (!updateResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return Result<RoleDetailsResponse>.Failure(RoleErrors.UpdateFailed);
            }

            var currentPermissions = await _context.RoleClaims
                .Where(x => x.RoleId == role.Id && x.ClaimType == DefaultPermissions.Type)
                .Select(x => x.ClaimValue!)
                .ToListAsync(cancellationToken);

            var newPermissions = request.Permissions
                .Except(currentPermissions)
                .Select(permission => new IdentityRoleClaim<string>
                {
                    RoleId = role.Id,
                    ClaimType = DefaultPermissions.Type,
                    ClaimValue = permission
                })
                .ToList();

            var removedPermissions = currentPermissions
                .Except(request.Permissions)
                .ToList();

            await _context.RoleClaims
                .Where(x => x.RoleId == role.Id && x.ClaimType == DefaultPermissions.Type && removedPermissions.Contains(x.ClaimValue!))
                .ExecuteDeleteAsync(cancellationToken);

            await _context.RoleClaims.AddRangeAsync(newPermissions, cancellationToken);

            await _context.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return Result.Success();
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<Result> ToggleStatusAsync(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);

        if (role is null)
            return Result.Failure(RoleErrors.NotFound);

        role.IsDeleted = !role.IsDeleted;
        await _roleManager.UpdateAsync(role);

        return Result.Success();
    }
}