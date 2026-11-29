using ladycare.Data;
using ladycare.Models;
using ladycare.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Repositories.Implementations
{
    public class SpecializationRepository : ISpecializationRepository
    {
        private readonly ApplicationDbContext _context;

        public SpecializationRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Specialization>> GetAllAsync()
        {
            return await _context.Specializations
                .Include(s => s.Doctors)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }

        public async Task<Specialization?> GetByIdAsync(int id)
        {
            return await _context.Specializations
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task AddAsync(Specialization specialization)
        {
            await _context.Specializations.AddAsync(specialization);
        }

        public void Update(Specialization specialization)
        {
            _context.Specializations.Update(specialization);
        }

        public void Delete(Specialization specialization)
        {
            _context.Specializations.Remove(specialization);
        }

        public async Task<bool> ExistsByNameAsync(
     string name,
     int? excludeId = null)
        {
            return await _context.Specializations
                .AnyAsync(s =>
                    s.Name.ToLower() == name.ToLower() &&
                    (!excludeId.HasValue || s.Id != excludeId.Value));
        }

       
    }
}