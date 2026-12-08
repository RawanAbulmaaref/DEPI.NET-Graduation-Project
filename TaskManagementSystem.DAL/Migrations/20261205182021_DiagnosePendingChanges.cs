using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManagementSystem.DAL.Migrations
{
    /// <inheritdoc />
    public partial class DiagnosePendingChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_NotificationPreferences_ReminderLeadMinutes",
                table: "NotificationPreferences",
                sql: "[ReminderLeadMinutes] IS NULL OR [ReminderLeadMinutes] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_NotificationPreferences_ReminderLeadMinutes",
                table: "NotificationPreferences");
        }
    }
}
