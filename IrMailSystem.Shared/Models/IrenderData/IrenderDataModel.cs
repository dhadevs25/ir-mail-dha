namespace IrMailSystem.Shared.Models.IrenderData
{
    public class IrenderDataModel
    {
        public Dictionary<string, object> Data { get; set; } = new Dictionary<string, object>();
    }

    public class IrenderUserModel
    {
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public string? Email { get; set; }
        public string? FullName { get; set; }
        public Dictionary<string, object> AdditionalData { get; set; } = new Dictionary<string, object>();
    }

    public class UserClassifyRelModel
    {
        public int UserId { get; set; }
        public int ClassifyId { get; set; }
        public string? ClassifyName { get; set; }
        public DateTime? CreatedAt { get; set; }
    }

    public class UserTagClassifyModel
    {
        public int Id { get; set; }
        public string TagName { get; set; } = null!;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? CreatedAt { get; set; }
    }
}