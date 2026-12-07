namespace ladycare.ViewModels.Patient
{
    public class DoctorListViewModel
    {
        public int Id { get; set; }

        public string FullName { get; set; } = string.Empty;

        public string Specialization { get; set; } = string.Empty;

        public decimal ConsultationFee { get; set; }
    }
}