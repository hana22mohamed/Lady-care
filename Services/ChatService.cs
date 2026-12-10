using System.Globalization;
using ladycare.Data;
using ladycare.Models;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Services
{
    /// <summary>
    /// Builds chat answers from the database. Read-only: it never changes data
    /// and only shows doctors that are approved and active.
    /// </summary>
    public class ChatService
    {
        private const string Currency = "EGP";   // change if needed
        private const int MaxButtons = 10;
        private const int MaxServices = 15;

        private static readonly DayOfWeek[] WeekOrder =
        {
            DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday,
            DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
        };

        private readonly ApplicationDbContext _db;
        private readonly ILogger<ChatService> _logger;

        public ChatService(ApplicationDbContext db, ILogger<ChatService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<ChatNode> GetNodeAsync(string? id)
        {
            id = string.IsNullOrWhiteSpace(id) ? "start" : id.Trim();

            var fixedNode = ChatFlow.Get(id);
            if (fixedNode != null) return fixedNode;

            try
            {
                switch (id)
                {
                    case "hours": return await HoursAsync();
                    case "services": return await ServicesAsync();
                    case "specs": return await SpecializationsAsync();
                }

                if (id.StartsWith("spec:") && int.TryParse(id.Substring(5), out var specId))
                    return await DoctorsAsync(specId);

                if (id.StartsWith("doc:") && int.TryParse(id.Substring(4), out var docId))
                    return await DoctorAsync(docId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chat lookup failed for node {NodeId}", id);
                return Node("error",
                    "Sorry, I couldn't load that right now. Please try again later.",
                    ChatFlow.Menu);
            }

            return ChatFlow.Get("start")!;
        }

        // ---------- Opening hours ----------

        private async Task<ChatNode> HoursAsync()
        {
            var rows = await _db.DoctorAvailabilities.AsNoTracking()
                .Where(a => a.IsAvailable && a.Doctor.IsApproved && a.Doctor.IsActive)
                .Select(a => new { a.DayOfWeek, a.StartTime, a.EndTime })
                .ToListAsync();

            if (rows.Count == 0)
            {
                return Node("hours",
                    "Our working hours aren't listed yet.",
                    ChatFlow.Menu);
            }

            var lines = WeekOrder.Select(day =>
            {
                var d = rows.Where(r => r.DayOfWeek == day).ToList();
                return d.Count == 0
                    ? $"{day}: closed"
                    : $"{day}: {Clock(d.Min(r => r.StartTime))} – {Clock(d.Max(r => r.EndTime))}";
            });

            return Node("hours",
                "Clinic hours (from the first doctor's start to the last doctor's finish):\n" + string.Join("\n", lines),
                ChatFlow.Go("Book an appointment", "book"),
                ChatFlow.Menu);
        }

        // ---------- Services and prices ----------

        private async Task<ChatNode> ServicesAsync()
        {
            var services = await _db.Services.AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { s.Name, s.Price })
                .Take(MaxServices + 1)
                .ToListAsync();

            var fees = await _db.Doctors.AsNoTracking()
                .Where(d => d.IsApproved && d.IsActive)
                .Select(d => d.ConsultationFee)
                .ToListAsync();

            var parts = new List<string>();

            if (services.Count > 0)
            {
                parts.Add("Our services:\n" + string.Join("\n",
                    services.Take(MaxServices).Select(s => $"• {s.Name} – {Money(s.Price)}")));
                if (services.Count > MaxServices)
                    parts.Add("…and more services are available at the clinic.");
            }

            if (fees.Count > 0)
            {
                var min = fees.Min();
                var max = fees.Max();
                parts.Add("Consultation fee: " + (max > min ? $"{Money(min)} – {Money(max)}" : Money(min))
                          + ", depending on the doctor.");
            }

            if (parts.Count == 0)
                parts.Add("Prices aren't listed yet.");
            else
                parts.Add("Prices can differ by doctor. Open a doctor to see theirs.");

            return Node("services",
                string.Join("\n\n", parts),
                ChatFlow.Go("Our doctors", "specs"),
                ChatFlow.Go("Book an appointment", "book"),
                ChatFlow.Menu);
        }

        // ---------- Doctors: specialty -> doctor list -> doctor details ----------

        private async Task<ChatNode> SpecializationsAsync()
        {
            var specs = await _db.Specializations.AsNoTracking()
                .Where(s => s.IsActive && s.Doctors.Any(d => d.IsApproved && d.IsActive))
                .OrderBy(s => s.Name)
                .Select(s => new { s.Id, s.Name })
                .Take(MaxButtons)
                .ToListAsync();

            if (specs.Count == 0)
            {
                return Node("specs",
                    "No doctors are listed right now.",
                    ChatFlow.Menu);
            }

            var options = specs.Select(s => ChatFlow.Go(s.Name, "spec:" + s.Id)).ToList();
            options.Add(ChatFlow.Menu);

            return Node("specs", "Which specialty are you looking for?", options.ToArray());
        }

        private async Task<ChatNode> DoctorsAsync(int specId)
        {
            var specName = await _db.Specializations.AsNoTracking()
                .Where(s => s.Id == specId && s.IsActive)
                .Select(s => s.Name)
                .FirstOrDefaultAsync();

            if (specName == null) return await SpecializationsAsync();

            var doctors = await _db.Doctors.AsNoTracking()
                .Where(d => d.SpecializationId == specId && d.IsApproved && d.IsActive)
                .OrderBy(d => d.ApplicationUser.FullName)
                .Select(d => new { d.Id, d.ApplicationUser.FullName })
                .Take(MaxButtons)
                .ToListAsync();

            var options = doctors.Select(d => ChatFlow.Go(d.FullName, "doc:" + d.Id)).ToList();
            options.Add(ChatFlow.Go("Back to specialties", "specs"));
            options.Add(ChatFlow.Menu);

            return Node("spec:" + specId,
                doctors.Count == 0 ? $"No {specName} doctors are listed right now." : $"{specName} doctors:",
                options.ToArray());
        }

        private async Task<ChatNode> DoctorAsync(int doctorId)
        {
            var doc = await _db.Doctors.AsNoTracking()
                .Where(d => d.Id == doctorId && d.IsApproved && d.IsActive)
                .Select(d => new
                {
                    Name = d.ApplicationUser.FullName,
                    Spec = d.Specialization.Name,
                    d.SpecializationId,
                    d.ConsultationFee,
                    Services = d.DoctorServices
                        .Where(ds => ds.IsActive && ds.Service.IsActive)
                        .Select(ds => new { ds.Service.Name, ds.Price })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (doc == null) return await SpecializationsAsync();

            var days = await _db.DoctorAvailabilities.AsNoTracking()
                .Where(a => a.DoctorId == doctorId && a.IsAvailable)
                .Select(a => new { a.DayOfWeek, a.StartTime, a.EndTime, a.BreakStart, a.BreakEnd })
                .ToListAsync();

            var lines = new List<string>
            {
                $"{doc.Name} – {doc.Spec}",
                $"Consultation fee: {Money(doc.ConsultationFee)}"
            };

            if (days.Count > 0)
            {
                lines.Add("");
                lines.Add("Working days:");
                foreach (var a in days.OrderBy(a => Array.IndexOf(WeekOrder, a.DayOfWeek)))
                {
                    var line = $"{a.DayOfWeek}: {Clock(a.StartTime)} – {Clock(a.EndTime)}";
                    if (a.BreakStart.HasValue && a.BreakEnd.HasValue)
                        line += $" (break {Clock(a.BreakStart.Value)} – {Clock(a.BreakEnd.Value)})";
                    lines.Add(line);
                }
            }

            if (doc.Services.Count > 0)
            {
                lines.Add("");
                lines.Add("Services:");
                foreach (var s in doc.Services.OrderBy(s => s.Name))
                    lines.Add($"• {s.Name} – {Money(s.Price)}");
            }

            return Node("doc:" + doctorId,
                string.Join("\n", lines),
                ChatFlow.Go("Book an appointment", "book"),
                ChatFlow.Go("Back to " + doc.Spec, "spec:" + doc.SpecializationId),
                ChatFlow.Menu);
        }

        // ---------- helpers ----------

        private static ChatNode Node(string id, string text, params ChatOption[] options)
        {
            return new ChatNode { Id = id, Text = text, Options = options.ToList() };
        }

        private static string Money(decimal value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture) + " " + Currency;
        }

        private static string Clock(TimeSpan time)
        {
            return DateTime.Today.Add(time).ToString("h:mm tt", CultureInfo.InvariantCulture);
        }
    }
}