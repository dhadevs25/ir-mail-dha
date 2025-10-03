namespace IrMailSystem.Shared.Models
{
    public class BaseModel
    {
        public int? Id { get; set; }

        /// <summary>
        /// Người thực hiện
        /// </summary>
        public int? ActorId { get; set; }

        /// <summary>
        /// Role của người thực hiện
        /// </summary>
        public string? ActorRole { get; set; }
    }
}
