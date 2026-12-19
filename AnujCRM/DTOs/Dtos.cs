namespace AnujCRM.DTOs
{
    // ── AUTH ──────────────────────────────────────────────────────────────────
    public record RegisterDto( string Name, string Email, string Password, string? Phone, string? AlterPhone, string Role, string? Address, string? AlterAddress, string? City, string? Department, int? CreatedBy);
    public record LoginDto(string Email, string Password);
    public record AuthResponseDto(string Token, string Name, string Email, string Role, int Id);
    public record ContactDropdownDto(int Id, string Name, string? Email, string? Phone);

    // ── USER ──────────────────────────────────────────────────────────────────
    public record UserDto(int Id, string Name, string Email, string Role, DateTime CreatedAt, string? Phone,string? AlterPhone, string? Address, string? AlterAddress, string? City, bool IsActive, string? Department, 
        DateTime? UpdatedAt, int? CreatedBy, int? UpdatedBy);

    // ── COMPANY ───────────────────────────────────────────────────────────────
    public record CompanyDto(int Id, string Name, string Industry, string Website, string Email, string Phone, string GSTNumber, int Employees, string Status, DateTime CreatedAt,
        int ContactCount,string? ManagerName = null, string? ManagerPhone = null, string? Address = null, string? City = null, string? State = null, string? Pincode = null, 
        decimal? AnnualRevenue = null, string? Description = null);

    public record CreateCompanyDto(string Name, string? Industry, string? Website, string? Email, string? Phone, string? GSTNumber, int Employees, string Status, string? ManagerName, string? ManagerPhone,string? Address, string? City, string? State, string? Pincode, decimal? AnnualRevenue, string? Description, int? CreatedBy, int? UpdatedBy);

    // ── CONTACT ──────────────────────────────────────────────────────────────
    public record ContactDto(int Id, string Name, string Email, string Phone, int? CompanyId, string? CompanyName, string Status, DateTime CreatedAt, string? Position,
        string? Department, DateTime? DOB, string? Address, string? City, string? State, string? Pincode, DateTime? UpdatedAt);

    public record CreateContactDto(string Name, string Email, string Phone, int? CompanyId, string Status, string? Position, string? Department, DateTime? DOB, string? Address, 
        string? City,string? State, string? Pincode );

    // ── DEAL ──────────────────────────────────────────────────────────────────
    public record DealDto(int Id, string Title, int? ContactId, string? ContactName, int? CompanyId, string? CompanyName, int? OwnerId, string? OwnerName, string? Phone,decimal Value, string Stage, int Probability, DateTime? CloseDate, string? Description, DateTime CreatedAt, DateTime UpdatedAt, string Status, string? Type, int? CreatedBy, int? UpdatedBy, string? Priority);

    public record CreateDealDto(string Title, int? ContactId, int? CompanyId, int? OwnerId, decimal Value, string Stage, int Probability, DateTime? CloseDate, string? Description, 
        string Status, string? Type,string? Priority);
    public record UpdateDealStageDto(string Stage, int Probability);

    // ── TASK ──────────────────────────────────────────────────────────────────
    public record TaskDto(int Id, string Title, int? AssignedTo, string? AssignedUserName, string? Type, DateTime DueDate, string? Company, string? CompanyName, int? ContactId, string? ContactName,int? DealId, string? DealName, string? Status, string? Priority, string? Description, string? Remarks, DateTime CreatedAt, int? CreatedBy, 
        DateTime? UpdatedAt,int? UpdatedBy );

    public record CreateTaskDto(string Title, int? AssignedTo, string? Type, DateTime DueDate, string? Company, int? ContactId, int? DealId, string? Status, string? Priority,
        string? Description, string? Remarks);

    // ── CALENDAR EVENT ────────────────────────────────────────────────────────
    public record CalendarEventDto(int Id, string Title, DateTime Date, TimeSpan? StartTime, TimeSpan? EndTime, string? Color, string? Type, string? Description, string Attendees, 
        int? DealId, string? DealName,int? ContactId, string? ContactName, string? Status, string? Venue, string? Location, int CreatedById, string? CreatedByName, 
        DateTime CreatedAt,int? UpdatedBy,string? UpdatedByName, DateTime? UpdatedAt);

    public record CreateCalendarEventDto(string Title, DateTime Date, TimeSpan? StartTime, TimeSpan? EndTime, string? Color, string? Type, string? Description, string Attendees, 
        int? DealId, int? ContactId,string? Status, string? Venue, string? Location);

    // ── DASHBOARD ─────────────────────────────────────────────────────────────
    public record DashboardMetricsDto(int TotalContacts, int ActiveContacts, int TotalCompanies, int TotalDeals, int OpenDeals, decimal WonRevenue, decimal TotalPipeline, 
        int OpenTasks, int TodayEvents,int WinRate, List<StageSummaryDto> StageBreakdown);
    public record StageSummaryDto(string Stage, int Count, decimal TotalValue);

    // ── PAGINATION ────────────────────────────────────────────────────────────
    public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize, int TotalPages);

    // ── HOLIDAY ───────────────────────────────────────────────────────────────
    public record HolidayDto(int Id, DateTime Date, string Holiday, string HolidayType, string? Division, string? Designation, string? Location, DateTime CreatedAt, int? CreatedBy,
    DateTime? UpdatedAt, int? UpdatedBy);

    // ── Acitivity Visit ───────────────────────────────────────────────────────────────
    public record ActivityVisitDto(int Id, int? CalendarEventId, int UserId,int? DealId, DateTime? CheckInTime, DateTime? CheckOutTime, decimal? CheckInLatitude, decimal? CheckInLongitude, decimal? CheckOutLatitude, decimal? CheckOutLongitude, string? CheckInAddress, string? CheckOutAddress, int? DurationMinutes, string? Remarks, string Status, DateTime CreatedDate, int CreatedBy, DateTime? UpdatedDate, int? UpdatedBy);
    public record CreateCheckInDto(int? CalendarEventId, int UserId, int? DealId, decimal CheckInLatitude, decimal CheckInLongitude, string? CheckInAddress, int CreatedBy);
    public record CheckOutDto(int? CalendarEventId, int UserId, int? DealId, decimal CheckOutLatitude, decimal CheckOutLongitude, string? CheckOutAddress, string? Remarks, int UpdatedBy);
    public record UpdateUserDto(string Name, string Email, string? Phone, string? AlterPhone, string? Address, string? AlterAddress, string? City,string? Department);
}