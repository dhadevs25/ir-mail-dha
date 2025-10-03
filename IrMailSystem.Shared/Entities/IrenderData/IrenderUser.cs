using System.ComponentModel.DataAnnotations.Schema;

namespace IrMailSystem.Shared.Entities.IrenderData;

[Table("users")]
public class IrenderUser
{
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    [Column("user_code")]
    public int? UserCode { get; set; }

    [Column("user_name")]
    public string? UserName { get; set; }

    [Column("password")]
    public string? Password { get; set; }

    [Column("user_role")]
    public string? UserRole { get; set; }

    [Column("email")]
    public string? Email { get; set; }

    [Column("sex")]
    public string? Sex { get; set; }

    [Column("full_name")]
    public string? FullName { get; set; }

    [Column("first_name")]
    public string? FirstName { get; set; }

    [Column("last_name")]
    public string? LastName { get; set; }

    [Column("middle_name")]
    public string? MiddleName { get; set; }

    [Column("birthday")]
    public long? Birthday { get; set; }

    [Column("phone")]
    public string? Phone { get; set; }

    [Column("language")]
    public string? Language { get; set; }

    [Column("nationality")]
    public string? Nationality { get; set; }

    [Column("timezone")]
    public string? Timezone { get; set; }

    [Column("photo")]
    public string? Photo { get; set; }

    [Column("address")]
    public string? Address { get; set; }

    [Column("level_id")]
    public string? LevelId { get; set; }

    [Column("introduction")]
    public string? Introduction { get; set; }

    [Column("status")]
    public int? Status { get; set; }

    [Column("token")]
    public string? Token { get; set; }

    [Column("token_expire")]
    public long? TokenExpire { get; set; }

    [Column("created_at")]
    public long? CreatedAt { get; set; }

    [Column("created_by")]
    public string? CreatedBy { get; set; }

    [Column("updated_at")]
    public long? UpdatedAt { get; set; }

    [Column("updated_by")]
    public string? UpdatedBy { get; set; }

    [Column("deleted")]
    public int? Deleted { get; set; }

    [Column("name")]
    public string? Name { get; set; }

    [Column("academic_degree")]
    public string? AcademicDegree { get; set; }

    [Column("company_review")]
    public string? CompanyReview { get; set; }

    [Column("profile_photo")]
    public string? ProfilePhoto { get; set; }

    [Column("user_type")]
    public string? UserType { get; set; }

    [Column("video")]
    public string? Video { get; set; }

    [Column("device_id")]
    public string? DeviceId { get; set; }

    [Column("region")]
    public string? Region { get; set; }

    [Column("affiliate_id")]
    public string? AffiliateId { get; set; }

    [Column("app_code")]
    public string? AppCode { get; set; }

    [Column("international")]
    public bool International { get; set; }

    [Column("staff_care")]
    public string? StaffCare { get; set; }

    [Column("staff_accept_time")]
    public DateTime? StaffAcceptTime { get; set; }

    [Column("seeding_source")]
    public string? SeedingSource { get; set; }

    [Column("email_verified")]
    public bool? EmailVerified { get; set; }

    [Column("home_directory")]
    public string? HomeDirectory { get; set; }

    [Column("is_paid")]
    public bool? IsPaid { get; set; }

    [Column("is_prime")]
    public bool? IsPrime { get; set; }

    [Column("password_remote")]
    public string? PasswordRemote { get; set; }

    [Column("REGISTERED_HISTORY")]
    public string? RegisteredHistory { get; set; }

    [Column("REGISTER_TIMESTAMP")]
    public DateTime? RegisterTimestamp { get; set; }

    [Column("TwoFactorEnabled")]
    public bool? TwoFactorEnabled { get; set; }

    [Column("domain_account_created")]
    public bool? DomainAccountCreated { get; set; }

    [Column("parsec_active")]
    public bool? ParsecActive { get; set; }

    [Column("is_send_mail")]
    public bool? IsSendMail { get; set; }

    [Column("SuspiciousBlocked")]
    public bool? SuspiciousBlocked { get; set; }

    [Column("PartnerId")]
    public int? PartnerId { get; set; }

    [Column("PartnerUserId")]
    public string? PartnerUserId { get; set; }

    [Column("IsNeedUpdatePassword")]
    public bool? IsNeedUpdatePassword { get; set; }

    [Column("sftp_account_created")]
    public bool? SftpAccountCreated { get; set; }

    [Column("folder_user_created")]
    public bool? FolderUserCreated { get; set; }

    [Column("LoginedInstance")]
    public int? LoginedInstance { get; set; }

    [Column("SuspiciousStatus")]
    public short? SuspiciousStatus { get; set; }

    // Navigation properties
    public virtual ICollection<UserClassifyRel> UserClassifyRels { get; set; } = new List<UserClassifyRel>();
}
