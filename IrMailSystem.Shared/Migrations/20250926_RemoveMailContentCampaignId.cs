using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations
{
    public partial class RemoveMailContentCampaignId : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop campaign_id column from mail_contents if exists
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.mail_contents') AND name = 'campaign_id')
BEGIN
    ALTER TABLE dbo.mail_contents DROP COLUMN campaign_id
END
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Add campaign_id column back (nullable)
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.mail_contents') AND name = 'campaign_id')
BEGIN
    ALTER TABLE dbo.mail_contents ADD campaign_id int NULL
END");
        }
    }
}
