namespace ladycare.ViewModels.Admin
{
    public class PatientViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }

        public bool IsLockedOut { get; set; }
    }
}