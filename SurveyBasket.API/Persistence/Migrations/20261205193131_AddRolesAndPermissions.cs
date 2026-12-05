using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SurveyBasket.API.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRolesAndPermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "AspNetRoles",
                columns: new[] { "Id", "ConcurrencyStamp", "IsDefault", "IsDeleted", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { "01a246cb-89b9-79fc-8d28-a6c587bfea40", "01a246d0-75ee-7ca8-9a14-8585d1fc3515", false, false, "Admin", "ADMIN" },
                    { "01a246cb-89b9-79fc-8d28-a6c587bfea41", "01a246d0-75ee-7ca8-9a14-8585d1fc3516", true, false, "Member", "MEMBER" }
                });

            migrationBuilder.InsertData(
                table: "AspNetRoleClaims",
                columns: new[] { "Id", "ClaimType", "ClaimValue", "RoleId" },
                values: new object[,]
                {
                    { 1, "Permission", "polls:read", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 2, "Permission", "polls:create", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 3, "Permission", "polls:update", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 4, "Permission", "polls:delete", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 5, "Permission", "questions:read", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 6, "Permission", "questions:create", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 7, "Permission", "questions:update", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 8, "Permission", "results:read", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 9, "Permission", "votes:read", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 10, "Permission", "votes:create", "01a246cb-89b9-79fc-8d28-a6c587bfea40" },
                    { 11, "Permission", "polls:read-current", "01a246cb-89b9-79fc-8d28-a6c587bfea41" },
                    { 12, "Permission", "votes:read", "01a246cb-89b9-79fc-8d28-a6c587bfea41" },
                    { 13, "Permission", "votes:create", "01a246cb-89b9-79fc-8d28-a6c587bfea41" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "AspNetRoleClaims",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "01a246cb-89b9-79fc-8d28-a6c587bfea40");

            migrationBuilder.DeleteData(
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: "01a246cb-89b9-79fc-8d28-a6c587bfea41");
        }
    }
}
