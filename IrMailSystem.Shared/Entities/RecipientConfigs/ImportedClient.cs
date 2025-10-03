using System.ComponentModel.DataAnnotations.Schema;
using static IrMailSystem.Shared.Constants.MessageCodes;

namespace IrMailSystem.Shared.Entities.RecipientConfigs
{
    [Table("imported_clients")]
    public partial class ImportedClient : BaseEntity
    {
        [Column("recipient_config_id")]
        public int RecipientConfigId { get; set; }

        [ForeignKey("RecipientConfigId")]
        public virtual RecipientConfig RecipientConfig { get; set; } = null!;

        [Column("raw_data")]
        public string? RawData { get; set; }

        [Column("email")]
        public string Email { get; set; } = null!;

        [Column("user_name")]
        public string? UserName { get; set; }

        [Column("phone_number")]
        public string? PhoneNumber { get; set; }

        [Column("address")]
        public string? Address { get; set; }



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
    }
}
