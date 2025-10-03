using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations.Campaigns
{
    /// <inheritdoc />
    public partial class AddEmailStatusEnumConversion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // NOTE: Removed DROP of ColumnMappingItemEntity and some index drops that could be unsafe
            // The migration only applies safe AlterColumn and index operations for campaign execution enums.

            migrationBuilder.AlterColumn<string>(
                name: "time_zone",
                table: "campaigns",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "campaign_executions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "execution_mode",
                table: "campaign_executions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "campaign_execution_details",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "campaign_execution_details",
                type: "nvarchar(320)",
                maxLength: 320,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_campaign_send_retries_execution_detail_id_attempt_number",
                table: "campaign_send_retries",
                columns: new[] { "execution_detail_id", "attempt_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_campaign_executions_campaign_id_status",
                table: "campaign_executions",
                columns: new[] { "campaign_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_campaign_execution_details_campaign_execution_id_email",
                table: "campaign_execution_details",
                columns: new[] { "campaign_execution_id", "email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_campaign_execution_details_status",
                table: "campaign_execution_details",
                column: "status");

            // kept only the essential indexes related to campaign execution changes
            // category indexes left untouched to avoid invalid index on existing column types
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_column_mapping_items_column_mapping_configurations_column_mapping_configuration_id",
                table: "column_mapping_items");

            migrationBuilder.DropIndex(
                name: "IX_campaign_send_retries_execution_detail_id_attempt_number",
                table: "campaign_send_retries");

            migrationBuilder.DropIndex(
                name: "IX_campaign_executions_campaign_id_status",
                table: "campaign_executions");

            migrationBuilder.DropIndex(
                name: "IX_campaign_execution_details_campaign_execution_id_email",
                table: "campaign_execution_details");

            migrationBuilder.DropIndex(
                name: "IX_campaign_execution_details_status",
                table: "campaign_execution_details");

            migrationBuilder.DropIndex(
                name: "IX_campaign_categories_category_code",
                table: "campaign_categories");

            migrationBuilder.DropIndex(
                name: "IX_campaign_categories_category_name",
                table: "campaign_categories");

            migrationBuilder.AlterColumn<decimal>(
                name: "time_zone",
                table: "campaigns",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "campaign_executions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "execution_mode",
                table: "campaign_executions",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "campaign_execution_details",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "email",
                table: "campaign_execution_details",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(320)",
                oldMaxLength: 320);

            migrationBuilder.CreateTable(
                name: "ColumnMappingItemEntity",
                columns: table => new
                {
                    ColumnMappingConfigurationId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.ForeignKey(
                        name: "FK_ColumnMappingItemEntity_column_mapping_configurations_ColumnMappingConfigurationId",
                        column: x => x.ColumnMappingConfigurationId,
                        principalTable: "column_mapping_configurations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_campaign_send_retries_execution_detail_id",
                table: "campaign_send_retries",
                column: "execution_detail_id");

            migrationBuilder.CreateIndex(
                name: "IX_campaign_executions_campaign_id",
                table: "campaign_executions",
                column: "campaign_id");

            migrationBuilder.CreateIndex(
                name: "IX_campaign_execution_details_campaign_execution_id",
                table: "campaign_execution_details",
                column: "campaign_execution_id");
        }
    }
}
