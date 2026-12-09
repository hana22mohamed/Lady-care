namespace ladycare.ViewModels.DoctorPanel
{
    public class DoctorServiceItemViewModel
    {
        public int ServiceId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }

        // سعر الدكتور لو معمول له سعر خاص، وسعر الخدمة العام للمقارنة
        public decimal DoctorPrice { get; set; }
        public decimal ClinicPrice { get; set; }

        // الخدمة مفعّلة عند الدكتور وفي العيادة
        public bool IsActiveForDoctor { get; set; }
        public bool IsActiveInClinic { get; set; }
    }
}