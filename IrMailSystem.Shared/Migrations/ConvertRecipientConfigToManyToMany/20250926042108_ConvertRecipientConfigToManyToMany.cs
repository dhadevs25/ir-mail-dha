using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations.ConvertRecipientConfigToManyToMany
{
    /// <inheritdoc />
    public partial class ConvertRecipientConfigToManyToMany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create join table first
            migrationBuilder.CreateTable(
                name: "recipient_config_column_mappings",
                columns: table => new
                {
                    recipient_config_id = table.Column<int>(type: "int", nullable: false),
                    column_mapping_configuration_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recipient_config_column_mappings", x => new { x.recipient_config_id, x.column_mapping_configuration_id });
                    table.ForeignKey(
                        name: "FK_recipient_config_column_mappings_column_mapping_configurations_column_mapping_configuration_id",
                        column: x => x.column_mapping_configuration_id,
                        principalTable: "column_mapping_configurations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_recipient_config_column_mappings_recipient_configs_recipient_config_id",
                        column: x => x.recipient_config_id,
                        principalTable: "recipient_configs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_recipient_config_column_mappings_column_mapping_configuration_id",
                table: "recipient_config_column_mappings",
                column: "column_mapping_configuration_id");

            // Copy existing recipient_config_id values into join table to preserve associations
            migrationBuilder.Sql(@"INSERT INTO recipient_config_column_mappings (recipient_config_id, column_mapping_configuration_id)
SELECT recipient_config_id, id FROM column_mapping_configurations WHERE recipient_config_id IS NOT NULL");

            // Now drop FK/index/column from the old table
            migrationBuilder.DropForeignKey(
                name: "FK_column_mapping_configurations_recipient_configs_recipient_config_id",
                table: "column_mapping_configurations");

            migrationBuilder.DropIndex(
                name: "IX_column_mapping_configurations_recipient_config_id",
                table: "column_mapping_configurations");

            migrationBuilder.DropColumn(
                name: "recipient_config_id",
                table: "column_mapping_configurations");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Add the column back
            migrationBuilder.AddColumn<int>(
                name: "recipient_config_id",
                table: "column_mapping_configurations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_column_mapping_configurations_recipient_config_id",
                table: "column_mapping_configurations",
                column: "recipient_config_id");

            migrationBuilder.AddForeignKey(
                name: "FK_column_mapping_configurations_recipient_configs_recipient_config_id",
                table: "column_mapping_configurations",
                column: "recipient_config_id",
                principalTable: "recipient_configs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            // Restore data from join table into the column (if multiple, pick the first)
            migrationBuilder.Sql(@"
UPDATE cmc
SET recipient_config_id = j.recipient_config_id
FROM column_mapping_configurations cmc
INNER JOIN (
    SELECT column_mapping_configuration_id, MIN(recipient_config_id) AS recipient_config_id
    FROM recipient_config_column_mappings
    GROUP BY column_mapping_configuration_id
) j ON j.column_mapping_configuration_id = cmc.id
");

            // Finally drop the join table
            migrationBuilder.DropTable(
                name: "recipient_config_column_mappings");
        }
    }
}
