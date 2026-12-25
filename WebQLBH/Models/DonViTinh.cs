using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("DonViTinh")]
    public class DonViTinh
    {
        [Key]
        public byte MaDVT { get; set; }
        public string TenDVT { get; set; }
    }
}
