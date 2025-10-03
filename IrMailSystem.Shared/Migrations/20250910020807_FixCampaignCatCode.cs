                                                                                                                                                                                      using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations
{
    /// <inheritdoc />
    public partial class FixCampaignCatCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "campaign_code",
                table: "campaigns",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'CMP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'CGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                oldStored: true);

            migrationBuilder.AlterColumn<string>(
                name: "category_code",
                table: "campaign_categories",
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
                name: "category_code",
                table: "campaign_categories",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'CGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)");

            migrationBuilder.AlterColumn<string>(
                name: "campaign_code",
                table: "campaigns",
                type: "nvarchar(max)",
                nullable: false,
                computedColumnSql: "'CGR' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                stored: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldComputedColumnSql: "'CMP' + RIGHT('000' + CONVERT(varchar(10), [id]), 3)",
                oldStored: true);
        }
    }
}
