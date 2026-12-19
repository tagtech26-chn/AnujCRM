using System.ComponentModel.DataAnnotations.Schema;

namespace AnujCRM.Models
{
    public class ActivityVisit
    {
        public int Id { get; set; }

        public int? CalendarEventId { get; set; }

        [ForeignKey("CalendarEventId")]
        public CalendarEvent? CalendarEvent { get; set; }

        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        public int? DealId { get; set; }

        [ForeignKey("DealId")]
        public Deal? Deal { get; set; }

        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public decimal? CheckInLatitude { get; set; }
        public decimal? CheckInLongitude { get; set; }
        public decimal? CheckOutLatitude { get; set; }
        public decimal? CheckOutLongitude { get; set; }
        public string? CheckInAddress { get; set; }
        public string? CheckOutAddress { get; set; }

        public int? DurationMinutes { get; set; }
        public string? Remarks { get; set; }
        public string Status { get; set; } = "NotStarted";
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public int? UpdatedBy { get; set; }
    }
}