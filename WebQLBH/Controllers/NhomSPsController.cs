using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class NhomSPsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private static readonly object _nspLock = new object();

        public NhomSPsController(AppDbContext context, IWebHostEnvironment env)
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
                return Path.Combine(dir, "nhomsp_delete_meta.json");
            }
        }

        private CatalogDeleteStore LoadStore()
        {
            lock (_nspLock)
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
            lock (_nspLock)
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

        // 1. GET: NhomSPs
        public IActionResult Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "NhomSP"))
                return RedirectToAction("Login", "Account");

            var store = LoadStore();
            ViewBag.PendingMap = store.PendingRequests;
            ViewBag.CanCreateEdit = PermissionHelper.CanCreateOrEdit(HttpContext.Session, "NhomSP");
            ViewBag.IsAdmin = PermissionHelper.IsAdminKyThuat(HttpContext.Session);
            ViewBag.CanRequestDelete = PermissionHelper.CanRequestDeleteCatalog(HttpContext.Session, "NhomSP");

            return View(_context.NhomSP_DS());
        }

        // 2. GET: NhomSPs/Details/5
        public IActionResult Details(byte id)
        {
            var nhomSP = _context.NhomSP_CT(id);
            if (nhomSP == null) return NotFound();
            return View(nhomSP);
        }

        // 3. GET: NhomSPs/Create
        public IActionResult Create()
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Bạn không có quyền thêm mới nhóm sản phẩm.";
                return RedirectToAction(nameof(Index));
            }
            return View();
        }

        // POST: NhomSPs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("MaNSP,TenNSP")] NhomSP nhomSP)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Bạn không có quyền thêm mới nhóm sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            _context.NhomSP_Them(nhomSP);
            TempData["Success"] = $"Đã thêm nhóm sản phẩm '{nhomSP.TenNSP}' thành công.";
            return RedirectToAction(nameof(Index));
        }

        // 4. GET: NhomSPs/Edit/5
        public IActionResult Edit(byte id)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa nhóm sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            if (LoadStore().PendingRequests.ContainsKey(id.ToString()))
            {
                TempData["Error"] = $"Nhóm sản phẩm #{id} đang chờ Admin duyệt xóa, tạm thời không thể chỉnh sửa.";
                return RedirectToAction(nameof(Index));
            }

            var nhomSP = _context.NhomSP_CT(id);
            if (nhomSP == null) return NotFound();
            return View(nhomSP);
        }

        // POST: NhomSPs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(byte id, [Bind("MaNSP,TenNSP")] NhomSP nhomSP)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa nhóm sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            _context.NhomSP_Sua(nhomSP);
            TempData["Success"] = $"Đã cập nhật nhóm sản phẩm '{nhomSP.TenNSP}' thành công.";
            return RedirectToAction(nameof(Index));
        }

        // POST: NhomSPs/RequestDelete (Quản lý bán hàng / Kho vận gửi yêu cầu xóa chờ Admin duyệt)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RequestDelete(byte maNSP, string lyDo)
        {
            if (!PermissionHelper.CanRequestDeleteCatalog(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Bạn không có quyền gửi yêu cầu xóa nhóm sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            var nhom = _context.NhomSP_CT(maNSP);
            if (nhom == null)
            {
                TempData["Error"] = $"Không tìm thấy nhóm sản phẩm #{maNSP}.";
                return RedirectToAction(nameof(Index));
            }

            var store = LoadStore();
            store.PendingRequests[maNSP.ToString()] = new CatalogDeleteRequest
            {
                MaItem = maNSP.ToString(),
                TenItem = nhom.TenNSP ?? $"Nhóm #{maNSP}",
                LyDo = string.IsNullOrWhiteSpace(lyDo) ? "Đề xuất xóa nhóm sản phẩm" : lyDo.Trim(),
                NguoiYeuCau = GetCurrentActor(),
                ThoiGianYeuCau = DateTime.Now
            };
            SaveStore(store);

            TempData["Success"] = $"⏳ Đã gửi yêu cầu xóa nhóm sản phẩm '{nhom.TenNSP}'! Vui lòng chờ Admin duyệt trước khi xóa khỏi website.";
            return RedirectToAction(nameof(Index));
        }

        // POST: NhomSPs/ApproveDelete (Admin duyệt xóa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveDelete(byte maNSP)
        {
            if (!PermissionHelper.IsAdminKyThuat(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Admin mới có quyền duyệt xóa nhóm sản phẩm.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.NhomSP_Xoa(maNSP);
                var store = LoadStore();
                store.PendingRequests.Remove(maNSP.ToString());
                SaveStore(store);
                TempData["Success"] = $"✅ Đã duyệt xóa nhóm sản phẩm #{maNSP} khỏi hệ thống.";
            }
            catch (Exception)
            {
                TempData["Error"] = $"Không thể xóa nhóm sản phẩm #{maNSP} vì đang có loại sản phẩm thuộc nhóm này!";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: NhomSPs/RejectDelete (Admin từ chối yêu cầu xóa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectDelete(byte maNSP)
        {
            if (!PermissionHelper.IsAdminKyThuat(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Admin mới có quyền từ chối yêu cầu xóa.";
                return RedirectToAction(nameof(Index));
            }

            var store = LoadStore();
            if (store.PendingRequests.Remove(maNSP.ToString()))
            {
                SaveStore(store);
                TempData["Success"] = $"❌ Đã từ chối yêu cầu xóa nhóm sản phẩm #{maNSP}. Nhóm sản phẩm được giữ lại.";
            }
            return RedirectToAction(nameof(Index));
        }

        // 5. GET: NhomSPs/Delete/5 (Chỉ Admin xóa trực tiếp)
        public IActionResult Delete(byte id)
        {
            if (!PermissionHelper.CanDeleteDirect(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Vui lòng dùng chức năng gửi yêu cầu xóa trên danh sách để Admin phê duyệt!";
                return RedirectToAction(nameof(Index));
            }

            var nhomSP = _context.NhomSP_CT(id);
            if (nhomSP == null) return NotFound();
            return View(nhomSP);
        }

        // POST: NhomSPs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(byte id)
        {
            if (!PermissionHelper.CanDeleteDirect(HttpContext.Session, "NhomSP"))
            {
                TempData["Error"] = "Bạn không có quyền xóa trực tiếp nhóm sản phẩm!";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _context.NhomSP_Xoa(id);
                var store = LoadStore();
                store.PendingRequests.Remove(id.ToString());
                SaveStore(store);
                TempData["Success"] = "Đã xóa nhóm sản phẩm thành công.";
            }
            catch (Exception)
            {
                TempData["Error"] = $"Không thể xóa nhóm sản phẩm #{id} vì đang có loại sản phẩm thuộc nhóm này!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}