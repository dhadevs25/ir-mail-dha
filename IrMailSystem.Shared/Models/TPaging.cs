namespace IrMailSystem.Shared.Models
{
    public class TPaging<T>
    {
        public int TotalRecords { get; set; }
        public int Pages { get; set; }
        public int TotalRecordsPerPage { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; }
        public IEnumerable<T> Items { get; set; } = new List<T>();
    }
}
