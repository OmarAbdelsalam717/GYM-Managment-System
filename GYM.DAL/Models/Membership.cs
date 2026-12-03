using System.ComponentModel.DataAnnotations.Schema;

namespace GYM.DAL.Models
{
    public class Membership : IAuditableEntity
    {
        public int MemberId { get; set; }
        public Member? Member { get; set; }

        public int PlanId { get; set; }
        public Plan? Plan { get; set; }

        public DateTime StartDate { get; set; } = DateTime.UtcNow;
        public DateTime EndDate { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string? CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }

        [NotMapped]
        public string Status => EndDate > DateTime.Now ? "Active" : "Expired";
    }
}
