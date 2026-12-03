namespace GYM.DAL.Models
{
    public class AuditLog
    {
        public int Id { get; set; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string Action { get; set; } = string.Empty; // Create, Update, Delete
        public string TableName { get; set; } = string.Empty; // Members, Plans, Trainers, Sessions, etc.
        public DateTime DateTime { get; set; } = DateTime.UtcNow;
        public string? PrimaryKey { get; set; }
        public string? OldValues { get; set; } // JSON of values before change
        public string? NewValues { get; set; } // JSON of values after change
        public string? AffectedColumns { get; set; } // JSON array of modified property names
    }
}
