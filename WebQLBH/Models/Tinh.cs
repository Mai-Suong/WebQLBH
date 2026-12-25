using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("Tinh")]
    public class Tinh
    {
        [Key]
        public string MaTinh { get; set; }
        public string TenTinh { get; set; }
    }
}