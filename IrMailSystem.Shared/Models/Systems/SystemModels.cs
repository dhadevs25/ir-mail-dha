using System.ComponentModel.DataAnnotations;

namespace IrMailSystem.Shared.Models.Systems
{

    public class FileAttachmentModel : BaseModel
    {
        [Required]
        [MaxLength(255)]
        public string FileName { get; set; } = null!;

        [Required]
        [MaxLength(255)]
        public string FilePath { get; set; } = null!;

        [MaxLength(100)]
        public string? ContentType { get; set; }

        public long? FileSize { get; set; }

        // Display properties
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
        public string? FileSizeFormatted { get; set; }
    }

    public class OpenAIConfigModel : BaseModel
    {
        [Required]
        [MaxLength(255)]
        public string ApiKey { get; set; } = null!;

        [MaxLength(255)]
        public string? ApiEndpoint { get; set; }

        [MaxLength(100)]
        public string? Model { get; set; }

        public bool IsActive { get; set; } = true;

        // Display properties
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}