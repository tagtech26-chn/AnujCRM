namespace AnujCRM.DTOs
{
    public class ReportFilterDto
    {
        public int? UserId { get; set; }
        public int? CompanyId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
    }
}