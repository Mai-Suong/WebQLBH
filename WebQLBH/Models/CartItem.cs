namespace WebQLBH.Models
{
    public class CartItem
    {
        public string MaSP { get; set; } = "";
        public string TenSP { get; set; } = "";
        public string? AnhSP { get; set; }
        public decimal DonGia { get; set; }
        public string DonViTinh { get; set; } = "Chiếc";
        public int SoLuong { get; set; } = 1;
        public decimal ThanhTien => DonGia * SoLuong;
    }
}