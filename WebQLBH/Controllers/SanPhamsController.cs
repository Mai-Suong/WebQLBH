using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class SanPhamsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private static readonly object _spLock = new object();

        public SanPhamsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string MetaFilePath
        {
            get
            {
                var dir = Path.Combine(_env.ContentRootPath, "App_Data");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                return Path.Combine(dir, "sanpham_delete_meta.json");
            }
        }

        private CatalogDeleteStore LoadStore()
        {
            lock (_spLock)
            {
                try
                {
                    if (!System.IO.File.Exists(MetaFilePath))
                        return new CatalogDeleteStore();
                    var json = System.IO.File.ReadAllText(MetaFilePath);
                    return JsonSerializer.Deserialize<CatalogDeleteStore>(json) ?? new CatalogDeleteStore();
                }
                catch
                {
                    return new CatalogDeleteStore();
                }
            }
        }

        private void SaveStore(CatalogDeleteStore store)
        {
            lock (_spLock)
            {
                var json = JsonSerializer.Serialize(store, new JsonSerializerOptions { WriteIndented = true });
                System.IO.File.WriteAllText(MetaFilePath, json);
            }
        }

        private string GetCurrentActor()
        {
            var hoTen = HttpContext.Session.GetString("HoTen") ?? "";
            var tenDN = HttpContext.Session.GetString("TenDN") ?? "";
            var pb = HttpContext.Session.GetString("TenPhongBan") ?? "";
            if (!string.IsNullOrEmpty(hoTen) && !string.IsNullOrEmpty(pb))
                return $"{hoTen} ({tenDN} - {pb})";
            return !string.IsNullOrEmpty(hoTen) ? $"{hoTen} ({tenDN})" : tenDN;
        }

        // 1. GET: SanPhams
        public IActionResult Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "SanPham"))
                return RedirectToAction("Login", "Account");

            var store = LoadStore();
            ViewBag.PendingMap = store.PendingRequests;
            ViewBag.CanCreateEdit = PermissionHelper.CanCreateOrEdit(HttpContext.Session, "SanPham");
            ViewBag.IsAdmin = PermissionHelper.IsAdminKyThuat(HttpContext.Session);
            ViewBag.CanRequestDelete = PermissionHelper.CanRequestDeleteCatalog(HttpContext.Session, "SanPham");

            return View(_context.SanPham_DS());
        }

        // 2. GET: SanPhams/Details/5
        public IActionResult Details(string id)
        {
            var sanPham = _context.SanPham_CT(id);
            if (sanPham == null) return NotFound();
            return View(sanPham);
        }

        // 3. GET: SanPhams/Create
        public IActionResult Create()
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Bạn không có quyền thêm mới sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.MaLSP = new SelectList(_context.LoaiSP_DS(), "MaLSP", "TenLSP");
            ViewBag.MaDVT = new SelectList(_context.DonViTinh_DS(), "MaDVT", "TenDVT");
            return View();
        }

        // POST: SanPhams/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("MaSP,TenSP,DonGia,AnhSP,MoTaTT,ThongTinCT,MaLSP,MaDVT")] SanPham sanPham)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Bạn không có quyền thêm mới sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            _context.SanPham_Them(sanPham);
            TempData["Success"] = $"Đã thêm sản phẩm '{sanPham.TenSP}' thành công.";
            return RedirectToAction(nameof(Index));
        }

        // 4. GET: SanPhams/Edit/5
        public IActionResult Edit(string id)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (id ?? "").Trim();
            if (LoadStore().PendingRequests.ContainsKey(cleanId))
            {
                TempData["Error"] = $"Sản phẩm {cleanId} đang chờ Admin duyệt xóa, tạm thời không thể chỉnh sửa.";
                return RedirectToAction(nameof(Index));
            }

            var sanPham = _context.SanPham_CT(id);
            if (sanPham == null) return NotFound();

            ViewBag.MaLSP = new SelectList(_context.LoaiSP_DS(), "MaLSP", "TenLSP", sanPham.MaLSP);
            ViewBag.MaDVT = new SelectList(_context.DonViTinh_DS(), "MaDVT", "TenDVT", sanPham.MaDVT);
            return View(sanPham);
        }

        // POST: SanPhams/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(string id, [Bind("MaSP,TenSP,DonGia,AnhSP,MoTaTT,ThongTinCT,MaLSP,MaDVT")] SanPham sanPham)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            _context.SanPham_Sua(sanPham);
            TempData["Success"] = $"Đã cập nhật sản phẩm '{sanPham.TenSP}' thành công.";
            return RedirectToAction(nameof(Index));
        }

        // POST: SanPhams/RequestDelete (Quản lý bán hàng / Kho vận gửi yêu cầu xóa chờ Admin duyệt)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RequestDelete(string maSP, string lyDo)
        {
            if (!PermissionHelper.CanRequestDeleteCatalog(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Bạn không có quyền gửi yêu cầu xóa sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (maSP ?? "").Trim();
            var sp = _context.SanPham_CT(cleanId);
            if (sp == null)
            {
                TempData["Error"] = $"Không tìm thấy sản phẩm {cleanId}.";
                return RedirectToAction(nameof(Index));
            }

            var store = LoadStore();
            store.PendingRequests[cleanId] = new CatalogDeleteRequest
            {
                MaItem = cleanId,
                TenItem = sp.TenSP ?? cleanId,
                LyDo = string.IsNullOrWhiteSpace(lyDo) ? "Đề xuất xóa sản phẩm ngừng kinh doanh" : lyDo.Trim(),
                NguoiYeuCau = GetCurrentActor(),
                ThoiGianYeuCau = DateTime.Now
            };
            SaveStore(store);

            TempData["Success"] = $"⏳ Đã gửi yêu cầu xóa sản phẩm '{sp.TenSP}' ({cleanId})! Vui lòng chờ Admin duyệt trước khi xóa khỏi website.";
            return RedirectToAction(nameof(Index));
        }

        // POST: SanPhams/ApproveDelete (Admin duyệt xóa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveDelete(string maSP)
        {
            if (!PermissionHelper.IsAdminKyThuat(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Admin mới có quyền duyệt xóa sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (maSP ?? "").Trim();
            try
            {
                _context.SanPham_Xoa(cleanId);
                var store = LoadStore();
                store.PendingRequests.Remove(cleanId);
                SaveStore(store);
                TempData["Success"] = $"✅ Đã duyệt xóa sản phẩm {cleanId} khỏi hệ thống.";
            }
            catch (Exception)
            {
                TempData["ErrorMsg"] = $"Không thể xóa sản phẩm {cleanId} vì đã phát sinh dữ liệu trong đơn mua hàng hoặc đơn bán hàng!";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: SanPhams/RejectDelete (Admin từ chối yêu cầu xóa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectDelete(string maSP)
        {
            if (!PermissionHelper.IsAdminKyThuat(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Admin mới có quyền từ chối yêu cầu xóa.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (maSP ?? "").Trim();
            var store = LoadStore();
            if (store.PendingRequests.Remove(cleanId))
            {
                SaveStore(store);
                TempData["Success"] = $"❌ Đã từ chối yêu cầu xóa sản phẩm {cleanId}. Sản phẩm được giữ lại.";
            }
            return RedirectToAction(nameof(Index));
        }

        // 5. GET: SanPhams/Delete/5 (Chỉ Admin xóa trực tiếp)
        public IActionResult Delete(string id)
        {
            if (!PermissionHelper.CanDeleteDirect(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Vui lòng dùng chức năng gửi yêu cầu xóa trên danh sách để Admin phê duyệt!";
                return RedirectToAction(nameof(Index));
            }

            var sanPham = _context.SanPham_CT(id);
            if (sanPham == null) return NotFound();
            return View(sanPham);
        }

        // POST: SanPhams/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(string id)
        {
            if (!PermissionHelper.CanDeleteDirect(HttpContext.Session, "SanPham"))
            {
                TempData["Error"] = "Bạn không có quyền xóa trực tiếp sản phẩm!";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.SanPham_Xoa(id);
                var store = LoadStore();
                store.PendingRequests.Remove((id ?? "").Trim());
                SaveStore(store);
                TempData["Success"] = "Đã xóa sản phẩm thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception)
            {
                TempData["ErrorMsg"] = "Không thể xóa sản phẩm này vì đã phát sinh dữ liệu trong đơn mua hàng hoặc đơn bán hàng!";
                return RedirectToAction(nameof(Index));
            }
        }
    }
}