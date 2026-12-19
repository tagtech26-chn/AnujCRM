using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnujCRM.Models
{
    public class CalendarEvent
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public TimeSpan? StartTime { get; set; }

        public TimeSpan? EndTime { get; set; }

        public string Color { get; set; } = "blue";

        public string Type { get; set; } = "Meeting";

        public string Description { get; set; } = string.Empty;

        [Required]
        public string Attendees { get; set; } = string.Empty;

        public int? DealId { get; set; }

        [ForeignKey("DealId")]
        public Deal? Deal { get; set; }

        public int? ContactId { get; set; }

        [ForeignKey("ContactId")]
        public Contact? Contact { get; set; }

        public string Status { get; set; } = "Pending";

        public string? Venue { get; set; }

        public string? Location { get; set; }

        public int CreatedById { get; set; }

        [ForeignKey("CreatedById")]
        public User? CreatedBy { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int? UpdatedBy { get; set; }

        [ForeignKey("UpdatedBy")]
        public User? UpdatedByNavigation { get; set; }

        public DateTime? UpdatedAt { get; set; }

    }
}