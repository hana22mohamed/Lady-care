using ladycare.Models;

namespace ladycare.Repositories.Interfaces
{
    public interface ISpecializationRepository
    {
        Task<IEnumerable<Specialization>> GetAllAsync();

        Task<Specialization?> GetByIdAsync(int id);

        Task AddAsync(Specialization specialization);

        void Update(Specialization specialization);

        void Delete(Specialization specialization);

        Task<bool> ExistsByNameAsync(string name, int? excludeId = null);

        
    }
}