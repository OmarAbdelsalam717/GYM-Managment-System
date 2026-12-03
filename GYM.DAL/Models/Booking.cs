namespace GYM.DAL.Models
{
    public class Booking : IAuditableEntity
    {
        public int MemberId { get; set; }
        public Member? Member { get; set; }

        public int SessionId { get; set; }
        public Session? Session { get; set; }

        public DateTime BookingDate { get; set; } = DateTime.UtcNow;
        public bool IsAttended { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
