using System.ComponentModel.DataAnnotations;

namespace AnujCRM.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public string Role { get; set; } = "User";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public string? Phone { get; set; }
        public string? AlterPhone { get; set; }
        public string? Address { get; set; }
        public string? AlterAddress { get; set; }
        public string? City { get; set; }

        public bool IsActive { get; set; } = true;
        public string? Department { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public ICollection<Deal> Deals { get; set; } = new List<Deal>();
        public ICollection<TaskItem>? Tasks { get; set; } = new List<TaskItem>();
        public int? CreatedBy { get; set; }
        public int? UpdatedBy { get; set; }
    }
}