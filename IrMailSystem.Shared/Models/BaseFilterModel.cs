namespace IrMailSystem.Shared.Models
{
    public class BaseFilterModel
    {
        public string? GlobalSearch { get; set; }
        public int? Id { get; set; }
        public int PageIndex { get; set; } 
        public int PageSize { get; set; }
    }
}
