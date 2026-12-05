using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SurveyBasket.API.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsersAndRolesPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoleClaims",
                columns: new[] { "Id", "ClaimType", "ClaimValue", "RoleId" },
                values: new object[,]
                {
                    { 14, "Permission", "users:read", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 15, "Permission", "users:create", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 16, "Permission", "users:update", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 17, "Permission", "roles:read", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 18, "Permission", "roles:create", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 19, "Permission", "roles:update", "01a246cb-89b9-79fc-8d28-a6c587bfea40" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 18);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 19);
        }
    }
}
