using System.Text.Json;
using GYM.DAL.Models;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GYM.DAL.Data
{
    public class AuditEntry
    {
        public EntityEntry Entry { get; }
        public string? UserId { get; set; }
        public string? UserName { get; set; }
        public string TableName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public Dictionary<string, object?> KeyValues { get; } = new();
        public Dictionary<string, object?> OldValues { get; } = new();
        public Dictionary<string, object?> NewValues { get; } = new();
        public List<PropertyEntry> TemporaryProperties { get; } = new();
        public List<string> ChangedColumns { get; } = new();

        public AuditEntry(EntityEntry entry)
        {
            Entry = entry;
        }

        public AuditLog ToAuditLog()
        {
            return new AuditLog
            {
                UserId = UserId,
                UserName = UserName,
                Action = Action,
                TableName = TableName,
                DateTime = DateTime.UtcNow,
                PrimaryKey = KeyValues.Count > 0 ? JsonSerializer.Serialize(KeyValues) : null,
                OldValues = OldValues.Count > 0 ? JsonSerializer.Serialize(OldValues) : null,
                NewValues = NewValues.Count > 0 ? JsonSerializer.Serialize(NewValues) : null,
                AffectedColumns = ChangedColumns.Count > 0 ? JsonSerializer.Serialize(ChangedColumns) : null
            };
        }
    }
}
