using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnujCRM.Models
{
    public class TaskItem
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Title { get; set; }

        public int? AssignedTo { get; set; }

        public string? Type { get; set; }

        [Required]
        public DateTime DueDate { get; set; }

        public string? Company { get; set; }

        public int? ContactId { get; set; }

        public int? DealId { get; set; }

        public string? Status { get; set; }

        public string? Priority { get; set; }

        public string? Description { get; set; }

        public string? Remarks { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int? CreatedBy { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public int? UpdatedBy { get; set; }


        [ForeignKey("AssignedTo")]
        public virtual User? AssignedUser { get; set; }

        [ForeignKey("ContactId")]
        public virtual Contact? Contact { get; set; }

        [ForeignKey("DealId")]
        public virtual Deal? Deal { get; set; }
    }
}
