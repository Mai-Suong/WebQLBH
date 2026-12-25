using System.Text.Json;

namespace WebQLBH.Models
{
    public class OrderMetaRecord
    {
        // Trạng thái giao hàng (dành cho DonBH): Đang xử lý | Đang vận chuyển | Đã giao | Đã hủy
        public string TrangThai { get; set; } = "Đang xử lý";
        public string? LyDoHuy { get; set; }

        // Luồng nhân viên Kinh doanh gửi yêu cầu xóa -> Admin duyệt -> Kế toán xem lịch sử xóa
        public bool ChoDuyetXoa { get; set; } = false;
        public string? LyDoYeuCauXoa { get; set; }
        public string? NguoiYeuCauXoa { get; set; }
        public DateTime? NgayYeuCauXoa { get; set; }

        // Đã được Admin duyệt xóa (ẩn khỏi trang quản trị thường, hiện cho Kế toán đối soát)
        public bool DaXoaMem { get; set; } = false;
        public string? LyDoXoa { get; set; }
        public string? NguoiDuyetXoa { get; set; }
        public DateTime? NgayDuyetXoa { get; set; }
    }

    public static class OrderMetaHelper
    {
        private static readonly string FilePath = Path.Combine(
            Directory.GetCurrentDirectory(), "App_Data", "order_meta.json");

        public static Dictionary<string, OrderMetaRecord> LoadAll()
        {
            if (!File.Exists(FilePath))
                return new Dictionary<string, OrderMetaRecord>(StringComparer.OrdinalIgnoreCase);

            try
            {
                var json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<Dictionary<string, OrderMetaRecord>>(json)
                       ?? new Dictionary<string, OrderMetaRecord>(StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new Dictionary<string, OrderMetaRecord>(StringComparer.OrdinalIgnoreCase);
            }
        }

        private static void SaveAll(Dictionary<string, OrderMetaRecord> all)
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var json = JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }

        // loaiDon: "BH" (Đơn bán hàng) hoặc "MH" (Đơn mua hàng)
        private static string BuildKey(string loaiDon, string maDon) =>
            $"{loaiDon.Trim().ToUpperInvariant()}_{(maDon ?? "").Trim()}";

        public static OrderMetaRecord GetDonBH(string maDBH, DateTime? ngayGiao)
        {
            var all = LoadAll();
            var key = BuildKey("BH", maDBH);
            if (all.TryGetValue(key, out var info))
                return info;

            return new OrderMetaRecord
            {
                TrangThai = ngayGiao.HasValue ? "Đang vận chuyển" : "Đang xử lý"
            };
        }

        public static OrderMetaRecord GetDonMH(string maDMH)
        {
            var all = LoadAll();
            var key = BuildKey("MH", maDMH);
            if (all.TryGetValue(key, out var info))
                return info;

            return new OrderMetaRecord { TrangThai = "Hoàn tất" };
        }

        public static void SaveDonBHStatus(string maDBH, string trangThai, string? lyDoHuy = null)
        {
            var all = LoadAll();
            var key = BuildKey("BH", maDBH);
            if (!all.TryGetValue(key, out var record))
                record = new OrderMetaRecord();

            record.TrangThai = trangThai;
            record.LyDoHuy = lyDoHuy;
            all[key] = record;
            SaveAll(all);
        }

        // Nhân viên Kinh doanh gửi yêu cầu xóa (chờ Admin duyệt)
        public static void RequestDelete(string loaiDon, string maDon, string nguoiYeuCau, string lyDo)
        {
            var all = LoadAll();
            var key = BuildKey(loaiDon, maDon);
            if (!all.TryGetValue(key, out var record))
                record = new OrderMetaRecord();

            record.ChoDuyetXoa = true;
            record.NguoiYeuCauXoa = nguoiYeuCau;
            record.LyDoYeuCauXoa = lyDo.Trim();
            record.NgayYeuCauXoa = DateTime.Now;
            all[key] = record;
            SaveAll(all);
        }

        // Admin đồng ý duyệt xóa -> Chuyển sang DaXoaMem để ẩn khỏi trang quản trị & lưu vết cho Kế toán
        public static void ApproveDelete(string loaiDon, string maDon, string nguoiDuyet)
        {
            var all = LoadAll();
            var key = BuildKey(loaiDon, maDon);
            if (!all.TryGetValue(key, out var record))
                record = new OrderMetaRecord();

            record.ChoDuyetXoa = false;
            record.DaXoaMem = true;
            record.LyDoXoa = string.IsNullOrWhiteSpace(record.LyDoYeuCauXoa)
                ? "Admin phê duyệt xóa đơn"
                : record.LyDoYeuCauXoa;
            record.NguoiDuyetXoa = nguoiDuyet;
            record.NgayDuyetXoa = DateTime.Now;
            all[key] = record;
            SaveAll(all);
        }

        // Admin từ chối yêu cầu xóa
        public static void RejectDelete(string loaiDon, string maDon)
        {
            var all = LoadAll();
            var key = BuildKey(loaiDon, maDon);
            if (all.TryGetValue(key, out var record))
            {
                record.ChoDuyetXoa = false;
                record.LyDoYeuCauXoa = null;
                record.NguoiYeuCauXoa = null;
                record.NgayYeuCauXoa = null;
                all[key] = record;
                SaveAll(all);
            }
        }
    }
}