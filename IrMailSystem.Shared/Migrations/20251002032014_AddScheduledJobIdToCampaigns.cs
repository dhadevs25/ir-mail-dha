using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduledJobIdToCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_layouts_mail_contents_content_id",
                table: "layouts");

            migrationBuilder.DropForeignKey(
                name: "FK_mail_content_images_mail_contents_content_id",
                table: "mail_content_images");

            migrationBuilder.DropTable(
                name: "OpenAIConfigs");

            migrationBuilder.DropIndex(
                name: "IX_mail_contents_layout_id",
                table: "mail_contents");

            migrationBuilder.DropIndex(
                name: "IX_layouts_content_id",
                table: "layouts");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "mail_content_images",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<string>(
                name: "scheduled_job_id",
                table: "campaigns",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "campaign_send_retries",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "campaign_attachments",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.CreateIndex(
                name: "IX_mail_contents_layout_id",
                table: "mail_contents",
                column: "layout_id",
                unique: true,
                filter: "[layout_id] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_mail_content_images_mail_contents_content_id",
                table: "mail_content_images",
                column: "content_id",
                principalTable: "mail_contents",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_mail_content_images_mail_contents_content_id",
                table: "mail_content_images");

            migrationBuilder.DropIndex(
                name: "IX_mail_contents_layout_id",
                table: "mail_contents");

            migrationBuilder.DropColumn(
                name: "scheduled_job_id",
                table: "campaigns");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "mail_content_images",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "GETUTCDATE()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "campaign_send_retries",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "GETUTCDATE()");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "campaign_attachments",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "GETUTCDATE()");

            migrationBuilder.CreateTable(
                name: "OpenAIConfigs",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApiKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BaseUrl = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    MaxTokens = table.Column<int>(type: "int", nullable: false),
                    Model = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Temperature = table.Column<double>(type: "float", nullable: false),
                    TimeoutSeconds = table.Column<int>(type: "int", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    updated_by = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpenAIConfigs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_mail_contents_layout_id",
                table: "mail_contents",
                column: "layout_id");

            migrationBuilder.CreateIndex(
                name: "IX_layouts_content_id",
                table: "layouts",
                column: "content_id",
                unique: true,
                filter: "[content_id] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_layouts_mail_contents_content_id",
                table: "layouts",
                column: "content_id",
                principalTable: "mail_contents",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "FK_mail_content_images_mail_contents_content_id",
                table: "mail_content_images",
                column: "content_id",
                principalTable: "mail_contents",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
