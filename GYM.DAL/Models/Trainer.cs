using GYM.DAL.Models.Enums;

namespace GYM.DAL.Models
{
    public class Trainer : GymUser
    {
        public string? Photo { get; set; }
        public Specialties Specialties { get; set; } = Specialties.GeneralFitness;
        public DateTime HireDate { get; set; } = DateTime.UtcNow;

        public ICollection<Session> Sessions { get; set; } = new List<Session>();
    }
}
