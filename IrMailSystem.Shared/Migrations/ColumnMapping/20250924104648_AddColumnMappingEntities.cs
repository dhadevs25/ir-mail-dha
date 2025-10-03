using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations.ColumnMapping
{
    /// <inheritdoc />
    public partial class AddColumnMappingEntities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "client_group_configs",
                type: "datetime2",
                nullable: false,
                defaultValueSql: "GETUTCDATE()",
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.CreateTable(
                name: "column_mapping_configurations",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    recipient_config_id = table.Column<int>(type: "int", nullable: false),
                    config_name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    is_default = table.Column<bool>(type: "bit", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<int>(type: "int", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_column_mapping_configurations", x => x.id);
                    table.ForeignKey(
                        name: "FK_column_mapping_configurations_recipient_configs_recipient_config_id",
                        column: x => x.recipient_config_id,
                        principalTable: "recipient_configs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "column_mapping_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    column_mapping_configuration_id = table.Column<int>(type: "int", nullable: false),
                    source_column_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    target_field_name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    data_type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    default_value = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_required = table.Column<bool>(type: "bit", nullable: false),
                    validation_rule = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    transform_rule = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sort_order = table.Column<int>(type: "int", nullable: false),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime2", nullable: false),
                    updated_by = table.Column<int>(type: "int", nullable: true),
                    updated_at = table.Column<DateTime>(type: "datetime2", nullable: true),
                    deleted_by = table.Column<int>(type: "int", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_column_mapping_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_column_mapping_items_column_mapping_configurations_column_mapping_configuration_id",
                        column: x => x.column_mapping_configuration_id,
                        principalTable: "column_mapping_configurations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_client_group_configs_recipient_config_id",
                table: "client_group_configs",
                column: "recipient_config_id");

            migrationBuilder.CreateIndex(
                name: "IX_column_mapping_configurations_recipient_config_id",
                table: "column_mapping_configurations",
                column: "recipient_config_id");

            migrationBuilder.CreateIndex(
                name: "IX_column_mapping_items_column_mapping_configuration_id",
                table: "column_mapping_items",
                column: "column_mapping_configuration_id");

            migrationBuilder.AddForeignKey(
                name: "FK_client_group_configs_recipient_configs_recipient_config_id",
                table: "client_group_configs",
                column: "recipient_config_id",
                principalTable: "recipient_configs",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_client_group_configs_recipient_configs_recipient_config_id",
                table: "client_group_configs");

            migrationBuilder.DropTable(
                name: "column_mapping_items");

            migrationBuilder.DropTable(
                name: "column_mapping_configurations");

            migrationBuilder.DropIndex(
                name: "IX_client_group_configs_recipient_config_id",
                table: "client_group_configs");

            migrationBuilder.AlterColumn<DateTime>(
                name: "created_at",
                table: "client_group_configs",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldDefaultValueSql: "GETUTCDATE()");
        }
    }
}
