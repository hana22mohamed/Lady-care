using ladycare.Models;

namespace ladycare.Repositories.Interfaces
{
    public interface IServiceRepository
    {
        Task<IEnumerable<Service>> GetAllAsync();

        Task<Service?> GetByIdAsync(int id);

        Task AddAsync(Service service);

        void Update(Service service);

        Task<bool> ExistsByNameAsync(string name, int? excludeId = null);
    }
}