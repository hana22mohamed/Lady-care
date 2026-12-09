using ladycare.Data;
using ladycare.Models;
using ladycare.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Repositories.Implementations
{
    public class DoctorRepository : IDoctorRepository
    {
        private readonly ApplicationDbContext _context;

        public DoctorRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Doctor>> GetAllAsync()
        {
            return await _context.Doctors
                .Include(d => d.ApplicationUser)
                .Include(d => d.Specialization)
                .OrderBy(d => d.ApplicationUser.FullName)
                .ToListAsync();
        }

        public async Task<Doctor?> GetByIdAsync(int id)
        {
            return await _context.Doctors
                .Include(d => d.ApplicationUser)
                .Include(d => d.Specialization)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task AddAsync(Doctor doctor)
        {
            await _context.Doctors.AddAsync(doctor);
        }

        public void Update(Doctor doctor)
        {
            _context.Doctors.Update(doctor);
        }

        public async Task<Doctor?> GetByUserIdAsync(string userId)
        {
            return await _context.Doctors
                .Include(d => d.ApplicationUser)
                .Include(d => d.Specialization)
                .FirstOrDefaultAsync(d => d.ApplicationUserId == userId);
        }

        public async Task<IEnumerable<DoctorService>> GetDoctorServicesAsync(int doctorId)
        {
            return await _context.DoctorServices
                .Include(ds => ds.Service)
                .Where(ds => ds.DoctorId == doctorId)
                .OrderBy(ds => ds.Service.Name)
                .ToListAsync();
        }



    }
}