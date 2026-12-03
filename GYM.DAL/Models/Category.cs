namespace GYM.DAL.Models
{
    public class Category : IAuditableEntity
    {
        public int Id { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }

        public ICollection<Session> Sessions { get; set; } = new List<Session>();
    }
}
