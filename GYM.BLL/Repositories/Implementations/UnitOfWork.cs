using System.Collections.Concurrent;
using GYM.BLL.Repositories.Interfaces;
using GYM.DAL.Data;
using GYM.DAL.Models;

namespace GYM.BLL.Repositories.Implementations
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly GymDbContext _context;
        private readonly ConcurrentDictionary<string, object> _repositories;

        public UnitOfWork(GymDbContext context)
        {
            _context = context;
            _repositories = new ConcurrentDictionary<string, object>();
        }

        public IGenericRepository<Plan> Plans => Repository<Plan>();
        public IGenericRepository<Trainer> Trainers => Repository<Trainer>();
        public IGenericRepository<Member> Members => Repository<Member>();
        public IGenericRepository<Category> Categories => Repository<Category>();
        public IGenericRepository<Session> Sessions => Repository<Session>();
        public IGenericRepository<Membership> Memberships => Repository<Membership>();
        public IGenericRepository<Booking> Bookings => Repository<Booking>();
        public IGenericRepository<AuditLog> AuditLogs => Repository<AuditLog>();

        public IGenericRepository<T> Repository<T>() where T : class
        {
            var typeName = typeof(T).Name;
            return (IGenericRepository<T>)_repositories.GetOrAdd(typeName, _ => new GenericRepository<T>(_context));
        }

        public async Task<int> CompleteAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }
}
