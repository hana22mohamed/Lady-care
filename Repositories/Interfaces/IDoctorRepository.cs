using ladycare.Models;

namespace ladycare.Repositories.Interfaces
{
    public interface IDoctorRepository
    {
        Task<IEnumerable<Doctor>> GetAllAsync();

        Task<Doctor?> GetByIdAsync(int id);

        Task AddAsync(Doctor doctor);

        void Update(Doctor doctor);

        Task<Doctor?> GetByUserIdAsync(string userId);

        Task<IEnumerable<DoctorService>> GetDoctorServicesAsync(int doctorId);


    }
}