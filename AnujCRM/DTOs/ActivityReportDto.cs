namespace AnujCRM.DTOs
{
    public class ActivityReportDto
    {
        public DateTime ActivityDate { get; set; }
        public string Module { get; set; } = string.Empty;       // "Deal" or "Calendar"
        public string UserName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string ContactName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;       // Visit status, or "Not Started"
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public int? DurationMinutes { get; set; }
        public string CompanyAddress { get; set; } = string.Empty;
        public string CheckInAddress { get; set; } = string.Empty;
        public string CheckOutAddress { get; set; } = string.Empty;
    }

    public class ActivityBaseDto
    {
        public int? DealId { get; set; }
        public int? CalendarEventId { get; set; }
        public int? OwnerOrCreatorId { get; set; }   // Deal.OwnerId / CalendarEvent.CreatedById — used only for "Not Started" fallback
        public DateTime ActivityDate { get; set; }
        public string Module { get; set; } = string.Empty;
        public string OwnerOrCreatorName { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string ContactName { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string CompanyAddress { get; set; } = string.Empty;
    }

    public class ActivityVisitLookupDto
    {
        public int? DealId { get; set; }
        public int? CalendarEventId { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public int? DurationMinutes { get; set; }
        public string? Status { get; set; }
        public string? CheckInAddress { get; set; }
        public string? CheckOutAddress { get; set; }
    }
}