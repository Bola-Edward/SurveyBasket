namespace SurveyBasket.API.Persistence.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> builder)
    {
        builder.HasData(
            new ApplicationRole
            {
                Id = DefaultRoles.AdminRoleId,
                Name = DefaultRoles.AdminRoleName,
                NormalizedName = DefaultRoles.AdminRoleNormalizedName,
                ConcurrencyStamp = DefaultRoles.AdminConcurrencyStamp,
                IsDefault = false,
                IsDeleted = false
            },
            new ApplicationRole
            {
                Id = DefaultRoles.MemberRoleId,
                Name = DefaultRoles.MemberRoleName,
                NormalizedName = DefaultRoles.MemberRoleNormalizedName,
                ConcurrencyStamp = DefaultRoles.MemberConcurrencyStamp,
                IsDefault = true,
                IsDeleted = false
            }
        );
    }
}
