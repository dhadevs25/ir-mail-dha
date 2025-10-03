using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IrMailSystem.Shared.Migrations
{
    /// <inheritdoc />
    public partial class FinalUpdate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "USER_TAG_CLASSIFY",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClassifyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LastModifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Deleted = table.Column<bool>(type: "bit", nullable: true),
                    TrackingAction = table.Column<bool>(type: "bit", nullable: true),
                    IdentityCode = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER_TAG_CLASSIFY", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    user_code = table.Column<int>(type: "int", nullable: true),
                    user_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    password = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    user_role = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    sex = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    full_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    first_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    last_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    middle_name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    birthday = table.Column<long>(type: "bigint", nullable: true),
                    phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    language = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    nationality = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    timezone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    photo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    level_id = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    introduction = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    status = table.Column<int>(type: "int", nullable: true),
                    token = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    token_expire = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: true),
                    created_by = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    updated_at = table.Column<long>(type: "bigint", nullable: true),
                    updated_by = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    deleted = table.Column<int>(type: "int", nullable: true),
                    name = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    academic_degree = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    company_review = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    profile_photo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    user_type = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    video = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    device_id = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    region = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    affiliate_id = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    app_code = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    international = table.Column<bool>(type: "bit", nullable: false),
                    staff_care = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    staff_accept_time = table.Column<DateTime>(type: "datetime2", nullable: true),
                    seeding_source = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    email_verified = table.Column<bool>(type: "bit", nullable: true),
                    home_directory = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    is_paid = table.Column<bool>(type: "bit", nullable: true),
                    is_prime = table.Column<bool>(type: "bit", nullable: true),
                    password_remote = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    REGISTERED_HISTORY = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    REGISTER_TIMESTAMP = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: true),
                    domain_account_created = table.Column<bool>(type: "bit", nullable: true),
                    parsec_active = table.Column<bool>(type: "bit", nullable: true),
                    is_send_mail = table.Column<bool>(type: "bit", nullable: true),
                    SuspiciousBlocked = table.Column<bool>(type: "bit", nullable: true),
                    PartnerId = table.Column<int>(type: "int", nullable: true),
                    PartnerUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsNeedUpdatePassword = table.Column<bool>(type: "bit", nullable: true),
                    sftp_account_created = table.Column<bool>(type: "bit", nullable: true),
                    folder_user_created = table.Column<bool>(type: "bit", nullable: true),
                    LoginedInstance = table.Column<int>(type: "int", nullable: true),
                    SuspiciousStatus = table.Column<short>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "USER_CLASSIFY_REL",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClassifyId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER_CLASSIFY_REL", x => new { x.UserId, x.ClassifyId });
                    table.ForeignKey(
                        name: "FK_USER_CLASSIFY_REL_USER_TAG_CLASSIFY_ClassifyId",
                        column: x => x.ClassifyId,
                        principalTable: "USER_TAG_CLASSIFY",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_USER_CLASSIFY_REL_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_USER_CLASSIFY_REL_ClassifyId",
                table: "USER_CLASSIFY_REL",
                column: "ClassifyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "USER_CLASSIFY_REL");

            migrationBuilder.DropTable(
                name: "USER_TAG_CLASSIFY");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
