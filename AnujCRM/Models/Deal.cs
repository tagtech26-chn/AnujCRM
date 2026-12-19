using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnujCRM.Models
{
    public class Deal
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public int? ContactId { get; set; }
        [ForeignKey("ContactId")]
        public Contact? Contact { get; set; }

        public int? CompanyId { get; set; }
        [ForeignKey("CompanyId")]
        public Company? Company { get; set; }

        public int? OwnerId { get; set; }
        [ForeignKey("OwnerId")]
        public User? Owner { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Value { get; set; } 

        public string Stage { get; set; } = "New";
        public int Probability { get; set; } = 20;

        public DateTime? CloseDate { get; set; }

        public string? Description { get; set; }
        public string Status { get; set; } = "Active";
        public string? Type { get; set; }
        public string? Priority { get; set; }

        public int? CreatedBy { get; set; } 
        public int? UpdatedBy { get; set; } 

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}