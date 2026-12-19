using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnujCRM.Models
{
    public class ContactTag
    {
        public int Id { get; set; }

        public int ContactId { get; set; }

        [ForeignKey("ContactId")]
        public Contact Contact { get; set; } = null!;
        public string Tag { get; set; } = string.Empty;
    }
}