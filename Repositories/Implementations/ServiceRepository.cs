using ladycare.Data;
using ladycare.Models;
using ladycare.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Repositories.Implementations
{
    public class ServiceRepository : IServiceRepository
    {
        private readonly ApplicationDbContext _context;

        public ServiceRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Service>> GetAllAsync()
        {
            return await _context.Services
                .Include(s => s.DoctorServices)
                    .ThenInclude(ds => ds.Doctor)
                        .ThenInclude(d => d.ApplicationUser)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<Service?> GetByIdAsync(int id)
        {
            return await _context.Services
                .Include(s => s.DoctorServices)
                    .ThenInclude(ds => ds.Doctor)
                        .ThenInclude(d => d.ApplicationUser)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task AddAsync(Service service)
        {
            await _context.Services.AddAsync(service);
        }

        public void Update(Service service)
        {
            _context.Services.Update(service);
        }

        public async Task<bool> ExistsByNameAsync(
            string name,
            int? excludeId = null)
        {
            return await _context.Services.AnyAsync(s =>
                s.Name.ToLower() == name.ToLower() &&
                (!excludeId.HasValue || s.Id != excludeId.Value));
        }
    }
}