using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("Quyen")]
    public class Quyen
    {
        [Key]
        public byte MaQuyen { get; set; }
        public string TenQuyen { get; set; }
        public string? MoTa { get; set; }
    }
}