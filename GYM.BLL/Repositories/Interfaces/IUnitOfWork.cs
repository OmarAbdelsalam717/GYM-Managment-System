using GYM.DAL.Models;

namespace GYM.BLL.Repositories.Interfaces
{
    public interface IUnitOfWork : IDisposable
    {
        IGenericRepository<Plan> Plans { get; }
        IGenericRepository<Trainer> Trainers { get; }
        IGenericRepository<Member> Members { get; }
        IGenericRepository<Category> Categories { get; }
        IGenericRepository<Session> Sessions { get; }
        IGenericRepository<Membership> Memberships { get; }
        IGenericRepository<Booking> Bookings { get; }
        IGenericRepository<AuditLog> AuditLogs { get; }

        IGenericRepository<T> Repository<T>() where T : class;

        Task<int> CompleteAsync();
    }
}
