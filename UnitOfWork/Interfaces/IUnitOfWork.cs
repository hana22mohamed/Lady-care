using ladycare.Repositories.Interfaces;

namespace ladycare.UnitOfWork.Interfaces
{
    public interface IUnitOfWork
    {
        ISpecializationRepository Specializations { get; }

        IDoctorRepository Doctors { get; }

        IServiceRepository Services { get; }

        Task SaveAsync();
    }
}