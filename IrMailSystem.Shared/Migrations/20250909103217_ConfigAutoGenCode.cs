using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations
{
    /// <inheritdoc />
    public partial class ConfigAutoGenCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "template_code",
                table: "templates",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'TMP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "template_group_code",
                table: "template_groups",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'TGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "config_code",
                table: "smtp_configs",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'SMTP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "layout_code",
                table: "layouts",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'LAY' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "campaign_code",
                table: "campaigns",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'CGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "template_code",
                table: "templates",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'TMP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)");

            migrationBuilder.AlterColumn<string>(
                name: "template_group_code",
                table: "template_groups",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'TGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)");

            migrationBuilder.AlterColumn<string>(
                name: "config_code",
                table: "smtp_configs",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'SMTP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)");

            migrationBuilder.AlterColumn<string>(
                name: "layout_code",
                table: "layouts",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'LAY' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)");

            migrationBuilder.AlterColumn<string>(
                name: "campaign_code",
                table: "campaigns",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'CGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)");
        }
    }
}
