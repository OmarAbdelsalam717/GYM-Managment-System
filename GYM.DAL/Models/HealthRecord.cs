namespace GYM.DAL.Models
{
    public class HealthRecord
    {
        public decimal Height { get; set; }
        public decimal Weight { get; set; }
        public string BloodType { get; set; } = string.Empty;
        public string? Note { get; set; }
    }
}
