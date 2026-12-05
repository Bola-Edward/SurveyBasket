namespace SurveyBasket.API.Persistence.Configurations;

public class RoleClaimConfiguration : IEntityTypeConfiguration<IdentityRoleClaim<string>>
{
    public void Configure(EntityTypeBuilder<IdentityRoleClaim<string>> builder)
    {
        builder.HasData(
            // Admin Permissions
            new IdentityRoleClaim<string>
            {
                Id = 1,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.PollsRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 2,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.PollsCreate
            },
            new IdentityRoleClaim<string>
            {
                Id = 3,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.PollsUpdate
            },
            new IdentityRoleClaim<string>
            {
                Id = 4,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.PollsDelete
            },
            new IdentityRoleClaim<string>
            {
                Id = 5,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.QuestionsRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 6,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.QuestionsCreate
            },
            new IdentityRoleClaim<string>
            {
                Id = 7,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.QuestionsUpdate
            },
            new IdentityRoleClaim<string>
            {
                Id = 8,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.ResultsRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 9,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.VotesRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 10,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.VotesCreate
            },
            // Users
            new IdentityRoleClaim<string>
            {
                Id = 14,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.UsersRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 15,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.UsersCreate
            },
            new IdentityRoleClaim<string>
            {
                Id = 16,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.UsersUpdate
            },
            // Roles
            new IdentityRoleClaim<string>
            {
                Id = 17,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.RolesRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 18,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.RolesCreate
            },
            new IdentityRoleClaim<string>
            {
                Id = 19,
                RoleId = DefaultRoles.AdminRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.RolesUpdate
            },




            // Member Permissions
            new IdentityRoleClaim<string>
            {
                Id = 11,
                RoleId = DefaultRoles.MemberRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.PollsReadCurrent
            },
            new IdentityRoleClaim<string>
            {
                Id = 12,
                RoleId = DefaultRoles.MemberRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.VotesRead
            },
            new IdentityRoleClaim<string>
            {
                Id = 13,
                RoleId = DefaultRoles.MemberRoleId,
                ClaimType = DefaultPermissions.Type,
                ClaimValue = DefaultPermissions.VotesCreate
            }


        );
    }
}
