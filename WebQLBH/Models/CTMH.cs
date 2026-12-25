using System.ComponentModel.DataAnnotations.Schema;

namespace WebQLBH.Models
{
    [Table("CTMH")]
    public class CTMH
    {
        public string MaDMH { get; set; }
        public string MaSP { get; set; }
        public short SLM { get; set; }
        public decimal DGM { get; set; }

        [ForeignKey("MaDMH")]
        public virtual DonMH? DonMH { get; set; }

        [ForeignKey("MaSP")]
        public virtual SanPham? SanPham { get; set; }
    }
}