using ladycare.Models;

namespace ladycare.Repositories.Interfaces
{
    public interface IDoctorRepository
    {
        Task<IEnumerable<Doctor>> GetAllAsync();
        Task<IEnumerable<Doctor>> GetApprovedDoctorsAsync();

        Task<Doctor?> GetByIdAsync(int id);

        Task AddAsync(Doctor doctor);

        void Update(Doctor doctor);

      
    }
}