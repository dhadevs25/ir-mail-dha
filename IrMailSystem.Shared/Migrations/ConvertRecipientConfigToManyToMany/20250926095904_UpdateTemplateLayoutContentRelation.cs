using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations.ConvertRecipientConfigToManyToMany
{
    /// <inheritdoc />
    public partial class UpdateTemplateLayoutContentRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "layout_id",
                table: "templates",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "layout_name",
                table: "layouts",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
            // NOTE: Do not attempt to ALTER the computed column `layout_code` at runtime.
            // SQL Server does not allow altering computed columns this way. The `layout_code`
            // is already configured as a computed column in the model (`Layout` entity). If
            // the column definition must be changed, handle it manually in a safe migration
            // (drop & recreate) after verifying side-effects. For now, skip altering it.

            migrationBuilder.CreateIndex(
                name: "IX_templates_layout_id",
                table: "templates",
                column: "layout_id");

            migrationBuilder.AddForeignKey(
                name: "FK_templates_layouts_layout_id",
                table: "templates",
                column: "layout_id",
                principalTable: "layouts",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_templates_layouts_layout_id",
                table: "templates");

            migrationBuilder.DropIndex(
                name: "IX_templates_layout_id",
                table: "templates");

            migrationBuilder.DropColumn(
                name: "layout_id",
                table: "templates");

            migrationBuilder.AlterColumn<string>(
                name: "layout_name",
                table: "layouts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(255)",
                oldMaxLength: 255);
            // Skipped reverting the computed `layout_code` column here for the same reason —
            // it should not be altered via a simple ALTER COLUMN. No action is required
            // because the computed property remains defined on the model.
        }
    }
}
