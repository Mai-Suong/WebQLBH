using Microsoft.AspNetCore.Http;

namespace WebQLBH.Models
{
    public static class PermissionHelper
    {
        public static string GetTenDN(ISession session) =>
            (session.GetString("TenDN") ?? "").Trim().ToLowerInvariant();

        public static string GetTenQuyen(ISession session) =>
            (session.GetString("TenQuyen") ?? "").Trim();

        public static string GetPhongBan(ISession session) =>
            (session.GetString("TenPhongBan") ?? GetTenQuyen(session)).Trim();

        public static bool IsLoggedIn(ISession session) =>
            !string.IsNullOrEmpty(GetTenDN(session));

        public static bool IsCustomer(ISession session) =>
            IsLoggedIn(session) && GetTenQuyen(session).Equals("Khách hàng", StringComparison.OrdinalIgnoreCase);

        public static bool IsStaff(ISession session) =>
            IsLoggedIn(session) && !IsCustomer(session);

        // 1. Phòng Kỹ thuật (Admin)
        public static bool IsAdminKyThuat(ISession session)
        {
            if (!IsStaff(session)) return false;
            var pb = GetPhongBan(session);
            var dn = GetTenDN(session);
            return dn == "admin"
                   || pb.Contains("Kỹ thuật", StringComparison.OrdinalIgnoreCase)
                   || pb.Contains("Quản trị", StringComparison.OrdinalIgnoreCase)
                   || pb.Contains("Giám đốc", StringComparison.OrdinalIgnoreCase);
        }

        // 2a. Phòng Kinh doanh - Quản lý bán hàng (Trần Thị Bình - binhtt)
        public static bool IsQuanLyBanHang(ISession session)
        {
            if (!IsStaff(session) || IsAdminKyThuat(session)) return false;
            var pb = GetPhongBan(session);
            var dn = GetTenDN(session);
            var chucVu = (session.GetString("ChucVu") ?? "").Trim();
            return pb.Contains("Kinh doanh", StringComparison.OrdinalIgnoreCase)
                   && (dn == "binhtt" || chucVu.Contains("Quản lý", StringComparison.OrdinalIgnoreCase));
        }

        // 2b. Phòng Kinh doanh - Nhân viên bán hàng (Võ Thị Hà - havt)
        public static bool IsNhanVienBanHang(ISession session)
        {
            if (!IsStaff(session) || IsAdminKyThuat(session) || IsQuanLyBanHang(session)) return false;
            var pb = GetPhongBan(session);
            return pb.Contains("Kinh doanh", StringComparison.OrdinalIgnoreCase)
                   || pb.Contains("Chăm sóc", StringComparison.OrdinalIgnoreCase);
        }

        // 3. Phòng Kho vận (Lê Hoàng Cường - cuonglh)
        public static bool IsKhoVan(ISession session)
        {
            if (!IsStaff(session) || IsAdminKyThuat(session)) return false;
            return GetPhongBan(session).Contains("Kho", StringComparison.OrdinalIgnoreCase);
        }

        // 4. Phòng Kế toán (Phạm Minh Dung - dungpm)
        public static bool IsKeToan(ISession session)
        {
            if (!IsStaff(session) || IsAdminKyThuat(session)) return false;
            return GetPhongBan(session).Contains("Kế toán", StringComparison.OrdinalIgnoreCase);
        }

        // Chỉ khách hàng mới được phép "Mua ngay" hoặc "Mua Hàng"
        public static bool CanCustomerPurchase(ISession session) => IsCustomer(session);

        // Kiểm tra quyền XEM module (ẩn/hiện menu bên trái & chặn vào thẳng URL)
        public static bool CanView(ISession session, string module)
        {
            if (!IsStaff(session)) return false;
            if (IsAdminKyThuat(session)) return true;

            if (IsQuanLyBanHang(session))
            {
                return module is "Dashboard" or "KhachHang" or "NhaCC" or "NhanVien"
                    or "DonBH" or "CTBH" or "SanPham" or "LoaiSP" or "NhomSP"
                    or "DonViTinh" or "DonMH" or "CTMH";
            }

            if (IsNhanVienBanHang(session))
            {
                // Nhân viên bán hàng được XEM đầy đủ 4 bảng nhóm Hàng hóa
                return module is "Dashboard" or "KhachHang" or "DonBH" or "CTBH"
                    or "DonMH" or "CTMH" or "SanPham" or "LoaiSP" or "NhomSP" or "DonViTinh";
            }

            if (IsKhoVan(session))
            {
                return module is "Dashboard" or "DonBH" or "CTBH" or "NhaCC"
                    or "SanPham" or "NhomSP" or "LoaiSP" or "DonViTinh"
                    or "DonMH" or "CTMH";
            }

            if (IsKeToan(session))
            {
                return module is "Dashboard" or "DonBH" or "CTBH"
                    or "DonMH" or "CTMH" or "Tinh" or "XaPhuong";
            }

            return false;
        }

        // Kiểm tra quyền THÊM / SỬA
        public static bool CanCreateOrEdit(ISession session, string module)
        {
            if (!IsStaff(session)) return false;
            if (IsAdminKyThuat(session)) return true;

            if (IsQuanLyBanHang(session))
            {
                return module is "KhachHang" or "NhaCC" or "NhanVien"
                    or "DonBH" or "CTBH" or "SanPham" or "LoaiSP" or "NhomSP"
                    or "DonViTinh" or "DonMH" or "CTMH";
            }

            if (IsNhanVienBanHang(session))
            {
                // Nhân viên bán hàng KHÔNG được thêm/sửa/xóa nhóm Hàng hóa
                return module is "KhachHang" or "DonBH" or "CTBH" or "DonMH" or "CTMH";
            }

            if (IsKhoVan(session))
            {
                return module is "DonBH" or "CTBH" or "NhaCC"
                    or "SanPham" or "NhomSP" or "LoaiSP" or "DonViTinh"
                    or "DonMH" or "CTMH";
            }

            if (IsKeToan(session))
            {
                return module is "Tinh" or "XaPhuong";
            }

            return false;
        }

        // Kiểm tra quyền XÓA trực tiếp
        public static bool CanDeleteDirect(ISession session, string module, bool nvHasDepartment = false)
        {
            if (!IsStaff(session)) return false;

            if (IsAdminKyThuat(session))
                return true;

            if (module is "NhaCC" or "KhachHang" or "NhanVien")
                return false;

            if (IsKhoVan(session) && module is "DonMH" or "CTMH" or "DonBH" or "CTBH")
                return false;

            if (IsKeToan(session) && module is "DonBH" or "CTBH" or "DonMH" or "CTMH")
                return false;

            if ((IsQuanLyBanHang(session) || IsNhanVienBanHang(session)) && module is "DonBH" or "DonMH")
                return false;

            // Quản lý bán hàng & Kho vận xóa SanPham / NhomSP phải gửi yêu cầu chờ Admin duyệt
            if (IsQuanLyBanHang(session))
                return module is "CTBH" or "LoaiSP" or "DonViTinh" or "CTMH";

            if (IsNhanVienBanHang(session))
                return module is "CTBH" or "CTMH";

            if (IsKhoVan(session))
                return module is "LoaiSP" or "DonViTinh";

            if (IsKeToan(session))
                return module is "Tinh" or "XaPhuong";

            return false;
        }

        // Quản lý bán hàng & Kho vận được gửi yêu cầu xóa Sản phẩm / Nhóm sản phẩm chờ Admin duyệt
        public static bool CanRequestDeleteCatalog(ISession session, string module) =>
            (IsQuanLyBanHang(session) || IsKhoVan(session))
            && (module is "SanPham" or "NhomSP");

        public static bool CanRequestDeleteOrder(ISession session) =>
            IsQuanLyBanHang(session) || IsNhanVienBanHang(session) || IsKhoVan(session);

        public static bool CanApproveDeleteOrder(ISession session) =>
            IsAdminKyThuat(session);

        public static bool CanViewDeletedOrders(ISession session) =>
            IsKeToan(session) || IsAdminKyThuat(session);
    }

    // Model dùng chung lưu yêu cầu xóa Sản phẩm / Nhóm sản phẩm chờ Admin duyệt
    public class CatalogDeleteRequest
    {
        public string MaItem { get; set; } = "";
        public string TenItem { get; set; } = "";
        public string LyDo { get; set; } = "";
        public string NguoiYeuCau { get; set; } = "";
        public DateTime ThoiGianYeuCau { get; set; }
    }

    public class CatalogDeleteStore
    {
        public Dictionary<string, CatalogDeleteRequest> PendingRequests { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}