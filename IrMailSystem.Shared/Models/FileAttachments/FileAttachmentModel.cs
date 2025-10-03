using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace IrMailSystem.Shared.Models.FileAttachments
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
        public DateTime? CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? CreatedByName { get; set; }
        public string? FileSizeFormatted { get; set; }
    }

    public class FileUploadModel
    {
        [Required]
        public IFormFile File { get; set; } = null!;

        public string? Description { get; set; }
    }

    public class FileAttachmentFilterModel : BaseFilterModel
    {
        public string? FileName { get; set; }
        public string? ContentType { get; set; }
        public long? FileSizeFrom { get; set; }
        public long? FileSizeTo { get; set; }
    }
}