namespace IrMailSystem.Shared.Models
{
    public class BaseResModel
    {
        public int? Id { get; set; }

        public DateTime? CreatedAt { get; set; }

        public int? CreatedBy { get; set; }

        public string? CreatedByEmail { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public int? UpdatedBy { get; set; }
        
        public string? UpdatedByEmail { get; set; }

        public DateTime? DeletedAt { get; set; }

        public int? DeletedBy { get; set; }
        
        public string? DeletedByEmail { get; set; }
    }
}
