using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations.ConvertRecipientConfigToManyToMany
{
    /// <inheritdoc />
    public partial class RemoveDeletedMailContentField : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_campaigns_content_id",
                table: "campaigns");

            // Drop any foreign key and index that depend on mail_contents.campaign_id before removing the column
            // These names match the ones created by earlier migrations / the existing database
            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_mail_contents_campaigns_campaign_id')
BEGIN
    ALTER TABLE [mail_contents] DROP CONSTRAINT [FK_mail_contents_campaigns_campaign_id]
END");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_mail_contents_campaign_id')
BEGIN
    DROP INDEX [IX_mail_contents_campaign_id] ON [mail_contents]
END");

            migrationBuilder.DropColumn(
                name: "campaign_id",
                table: "mail_contents");

            migrationBuilder.CreateIndex(
                name: "IX_campaigns_content_id",
                table: "campaigns",
                column: "content_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_campaigns_content_id",
                table: "campaigns");

            // Recreate campaign_id column and dependent index/foreign key if rolling back
            migrationBuilder.AddColumn<int>(
                name: "campaign_id",
                table: "mail_contents",
                type: "int",
                nullable: true);

            // Recreate index on mail_contents.campaign_id if it doesn't exist
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_mail_contents_campaign_id' AND object_id = OBJECT_ID('mail_contents'))
BEGIN
    CREATE INDEX [IX_mail_contents_campaign_id] ON [mail_contents]([campaign_id])
END");

            // Recreate foreign key to campaigns table
            migrationBuilder.Sql(@"IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_mail_contents_campaigns_campaign_id')
BEGIN
    ALTER TABLE [mail_contents] ADD CONSTRAINT [FK_mail_contents_campaigns_campaign_id] FOREIGN KEY ([campaign_id]) REFERENCES [campaigns]([id]) ON DELETE SET NULL
END");

            migrationBuilder.CreateIndex(
                name: "IX_campaigns_content_id",
                table: "campaigns",
                column: "content_id",
                unique: true,
                filter: "[content_id] IS NOT NULL");
        }
    }
}
