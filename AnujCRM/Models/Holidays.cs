namespace AnujCRM.Models
{
    public class Holidays
    {
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public string Holiday { get; set; } = string.Empty;

        public string HolidayType { get; set; } = string.Empty;

        public string? Division { get; set; }

        public string? Designation { get; set; }

        public string? Location { get; set; }

        public DateTime CreatedAt { get; set; }

        public int? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public int? UpdatedBy { get; set; }
    }
}
