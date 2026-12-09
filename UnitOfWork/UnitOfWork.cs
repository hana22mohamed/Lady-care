using ladycare.Repositories.Implementations;
using ladycare.Repositories.Interfaces;
using ladycare.Data;
using ladycare.UnitOfWork.Interfaces;

namespace ladycare.UnitOfWork
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;

        private ISpecializationRepository? _specializations;
        private IDoctorRepository? _doctors;

        private IServiceRepository? _services;

        private IAppointmentRepository? _appointments;

        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context;
        }

        public ISpecializationRepository Specializations
        {
            get
            {
                if (_specializations == null)
                {
                    _specializations =
                        new SpecializationRepository(_context);
                }

                return _specializations;
            }
        }
        public IDoctorRepository Doctors
        {
            get
            {
                if (_doctors == null)
                {
                    _doctors = new DoctorRepository(_context);
                }

                return _doctors;
            }
        }

        public IServiceRepository Services
        {
            get
            {
                if (_services == null)
                {
                    _services = new ServiceRepository(_context);
                }

                return _services;
            }
        }

        public IAppointmentRepository Appointments
        {
            get
            {
                if (_appointments == null)
                {
                    _appointments = new AppointmentRepository(_context);
                }

                return _appointments;
            }
        }

        public async Task SaveAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}