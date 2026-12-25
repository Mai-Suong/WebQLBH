using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("XaPhuong")]
    public class XaPhuong
    {
        [Key]
        public string MaXP { get; set; }
        public string TenXP { get; set; }
        public string? MaTinh { get; set; }

        [ForeignKey("MaTinh")]
        public virtual Tinh? Tinh { get; set; }
    }
}