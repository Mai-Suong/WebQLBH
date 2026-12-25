using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("NhomSP")]
    public class NhomSP
    {
        [Key]
        public byte MaNSP { get; set; }
        public string TenNSP { get; set; }
    }
}