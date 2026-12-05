namespace SurveyBasket.API.Authentication.Filters;

public class PermissionAuthorizationPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{

    private readonly AuthorizationOptions _authorizationOptions = options.Value;
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        // 1. Check if the policy already exists
        var policy = await base.GetPolicyAsync(policyName);

        if (policy is not null)
            return policy;

        // 2. Validate that the policy name is a registered permission
        var permissions = DefaultPermissions.GetAllPermissions();

        if (!permissions.Contains(policyName))
            return null;

        // 3. Create a dynamic permission policy
        var permissionPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermissionRequirement(policyName))
            .Build();

        return permissionPolicy;
    }
}
