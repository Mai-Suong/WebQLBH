using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("PhongBan")]
    public class PhongBan
    {
        [Key]
        public byte MaPB { get; set; }
        public string TenPB { get; set; }
    }
}