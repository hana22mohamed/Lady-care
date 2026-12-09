using ladycare.Models;

namespace ladycare.Repositories.Interfaces
{
    public interface IAppointmentRepository
    {
        Task<IEnumerable<Appointment>> GetByDoctorAsync(int doctorId);

        Task<Appointment?> GetByIdForDoctorAsync(int id, int doctorId);

        void Update(Appointment appointment);
        Task<IEnumerable<Appointment>> GetByDoctorAndPatientAsync(int doctorId, string patientId);
    }
}