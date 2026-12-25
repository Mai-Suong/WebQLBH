using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("CTBH")]
    public class CTBH
    {
        public string MaDBH { get; set; }
        public string MaSP { get; set; }
        public byte SLB { get; set; }
        public decimal DGB { get; set; }

        [ForeignKey("MaDBH")]
        public virtual DonBH? DonBH { get; set; }

        [ForeignKey("MaSP")]
        public virtual SanPham? SanPham { get; set; }
    }
}