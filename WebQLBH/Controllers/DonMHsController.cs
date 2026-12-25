using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class DonMHsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private static readonly object _metaLock = new object();

        public DonMHsController(AppDbContext context, IWebHostEnvironment env)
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
                return Path.Combine(dir, "donmh_meta.json");
            }
        }

        private DonMHMetaStore LoadMeta()
        {
            lock (_metaLock)
            {
                try
                {
                    if (!System.IO.File.Exists(MetaFilePath))
                        return new DonMHMetaStore();

                    var json = System.IO.File.ReadAllText(MetaFilePath);
                    return JsonSerializer.Deserialize<DonMHMetaStore>(json) ?? new DonMHMetaStore();
                }
                catch
                {
                    return new DonMHMetaStore();
                }
            }
        }

        private void SaveMeta(DonMHMetaStore store)
        {
            lock (_metaLock)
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

        // GET: DonMHs
        public async Task<IActionResult> Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "DonMH"))
            {
                return RedirectToAction("Login", "Account");
            }

            var list = await _context.DonMH
                .Include(d => d.NhaCC)
                .Include(d => d.NhanVien)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            var chiTiets = await _context.Set<CTMH>().ToListAsync();
            var tongTienMap = chiTiets
                .GroupBy(c => (c.MaDMH ?? "").Trim())
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(x => Convert.ToDecimal(x.SLM) * Convert.ToDecimal(x.DGM))
                );

            var metaStore = LoadMeta();

            ViewBag.TongTienMap = tongTienMap;
            ViewBag.PendingMap = metaStore.PendingRequests;
            ViewBag.DeletedLogs = metaStore.DeletedLogs
                .OrderByDescending(x => x.ThoiGianXoa)
                .ToList();
            ViewBag.CanCreateEdit = PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonMH");
            ViewBag.IsAdmin = PermissionHelper.IsAdminKyThuat(HttpContext.Session);

            return View(list);
        }

        // GET: DonMHs/Details/5
        public async Task<IActionResult> Details(string? id)
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "DonMH"))
            {
                return RedirectToAction("Login", "Account");
            }

            if (id == null) return NotFound();

            var donMH = await _context.DonMH
                .Include(d => d.NhaCC)
                .Include(d => d.NhanVien)
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == id.Trim());
            if (donMH == null) return NotFound();

            return View(donMH);
        }

        // GET: DonMHs/Create
        public IActionResult Create()
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Bạn không có quyền thêm mới đơn mua hàng (Kế toán chỉ có quyền xem).";
                return RedirectToAction(nameof(Index));
            }

            ViewData["MaNCC"] = new SelectList(_context.NhaCC, "MaNCC", "TenNCC");
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV");
            return View();
        }

        // POST: DonMHs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaDMH,NgayDat,NgayGiao,MaNV,MaNCC")] DonMH donMH)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Bạn không có quyền thêm mới đơn mua hàng.";
                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                donMH.MaDMH = donMH.MaDMH?.Trim()!;
                _context.Add(donMH);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã thêm đơn mua hàng {donMH.MaDMH} thành công.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaNCC"] = new SelectList(_context.NhaCC, "MaNCC", "TenNCC", donMH.MaNCC);
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", donMH.MaNV);
            return View(donMH);
        }

        // GET: DonMHs/Edit/5
        public async Task<IActionResult> Edit(string? id)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa đơn mua hàng (Kế toán chỉ có quyền xem).";
                return RedirectToAction(nameof(Index));
            }

            if (id == null) return NotFound();

            var meta = LoadMeta();
            if (meta.PendingRequests.ContainsKey(id.Trim()))
            {
                TempData["Error"] = $"Đơn mua hàng {id.Trim()} đang chờ Admin duyệt xóa, tạm thời không thể chỉnh sửa.";
                return RedirectToAction(nameof(Index));
            }

            var donMH = await _context.DonMH
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == id.Trim());
            if (donMH == null) return NotFound();

            ViewData["MaNCC"] = new SelectList(_context.NhaCC, "MaNCC", "TenNCC", donMH.MaNCC);
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", donMH.MaNV);
            return View(donMH);
        }

        // POST: DonMHs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaDMH,NgayDat,NgayGiao,MaNV,MaNCC")] DonMH donMH)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa đơn mua hàng.";
                return RedirectToAction(nameof(Index));
            }

            if (id.Trim() != donMH.MaDMH?.Trim()) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(donMH);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã cập nhật đơn mua hàng {donMH.MaDMH?.Trim()} thành công.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DonMHExists(donMH.MaDMH!)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaNCC"] = new SelectList(_context.NhaCC, "MaNCC", "TenNCC", donMH.MaNCC);
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", donMH.MaNV);
            return View(donMH);
        }

        // POST: DonMHs/RequestDelete (Kho vận gửi yêu cầu xóa kèm lý do bắt buộc lên Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestDelete(string maDMH, string lyDo)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Bạn không có quyền gửi yêu cầu xóa đơn mua hàng.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (maDMH ?? "").Trim();
            if (string.IsNullOrWhiteSpace(cleanId))
            {
                TempData["Error"] = "Không xác định được mã đơn mua hàng.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(lyDo))
            {
                TempData["Error"] = "Bắt buộc phải nhập lý do khi gửi yêu cầu xóa đơn mua hàng!";
                return RedirectToAction(nameof(Index));
            }

            var donMH = await _context.DonMH.FirstOrDefaultAsync(m => m.MaDMH.Trim() == cleanId);
            if (donMH == null)
            {
                TempData["Error"] = $"Không tìm thấy đơn mua hàng {cleanId}.";
                return RedirectToAction(nameof(Index));
            }

            var store = LoadMeta();
            store.PendingRequests[cleanId] = new DonMHDeleteRequest
            {
                MaDMH = cleanId,
                LyDo = lyDo.Trim(),
                NguoiYeuCau = GetCurrentActor(),
                ThoiGianYeuCau = DateTime.Now
            };
            SaveMeta(store);

            TempData["Success"] = $"⏳ Đã gửi yêu cầu xóa đơn mua hàng {cleanId} lên Phòng Kỹ thuật (Admin) phê duyệt.";
            return RedirectToAction(nameof(Index));
        }

        // POST: DonMHs/ApproveDelete (Admin duyệt xóa đơn mua hàng)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveDelete(string maDMH)
        {
            if (!PermissionHelper.IsAdminKyThuat(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Phòng Kỹ thuật (Admin) mới có quyền duyệt xóa đơn mua hàng.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (maDMH ?? "").Trim();
            var donMH = await _context.DonMH
                .Include(d => d.NhaCC)
                .Include(d => d.NhanVien)
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == cleanId);

            if (donMH == null)
            {
                TempData["Error"] = $"Không tìm thấy đơn mua hàng {cleanId}.";
                return RedirectToAction(nameof(Index));
            }

            var store = LoadMeta();
            store.PendingRequests.TryGetValue(cleanId, out var req);

            var chiTiets = await _context.Set<CTMH>()
                .Where(c => c.MaDMH.Trim() == cleanId)
                .ToListAsync();
            var tongTien = chiTiets.Sum(x => Convert.ToDecimal(x.SLM) * Convert.ToDecimal(x.DGM));

            store.DeletedLogs.Add(new DeletedDonMHLog
            {
                MaDMH = cleanId,
                NgayDat = donMH.NgayDat,
                NgayGiao = donMH.NgayGiao,
                TenNCC = donMH.NhaCC?.TenNCC ?? donMH.MaNCC.ToString(),
                TenNV = donMH.NhanVien != null ? $"{donMH.NhanVien.HoNV} {donMH.NhanVien.TenNV}".Trim() : donMH.MaNV.ToString(),
                TongTien = tongTien,
                LyDoXoa = req?.LyDo ?? "Admin duyệt xóa đơn mua hàng",
                NguoiYeuCau = req?.NguoiYeuCau ?? "Không rõ",
                NguoiDuyet = GetCurrentActor(),
                ThoiGianXoa = DateTime.Now
            });
            store.PendingRequests.Remove(cleanId);

            if (chiTiets.Any())
            {
                _context.Set<CTMH>().RemoveRange(chiTiets);
            }
            _context.DonMH.Remove(donMH);
            await _context.SaveChangesAsync();
            SaveMeta(store);

            TempData["Success"] = $"✅ Đã duyệt xóa đơn mua hàng {cleanId} và lưu lịch sử kiểm toán cho Kế toán.";
            return RedirectToAction(nameof(Index));
        }

        // POST: DonMHs/RejectDelete (Admin từ chối yêu cầu xóa)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectDelete(string maDMH)
        {
            if (!PermissionHelper.IsAdminKyThuat(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Phòng Kỹ thuật (Admin) mới có quyền từ chối yêu cầu xóa.";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (maDMH ?? "").Trim();
            var store = LoadMeta();
            if (store.PendingRequests.Remove(cleanId))
            {
                SaveMeta(store);
                TempData["Success"] = $"❌ Đã từ chối yêu cầu xóa đơn mua hàng {cleanId}. Đơn hàng được giữ lại.";
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: DonMHs/Delete/5 (Chỉ Admin Kỹ thuật mới được vào trang xóa trực tiếp)
        public async Task<IActionResult> Delete(string? id)
        {
            if (!PermissionHelper.CanDeleteDirect(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Phòng Kho vận và Kế toán không được phép xóa trực tiếp đơn mua hàng!";
                return RedirectToAction(nameof(Index));
            }

            if (id == null) return NotFound();

            var donMH = await _context.DonMH
                .Include(d => d.NhaCC)
                .Include(d => d.NhanVien)
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == id.Trim());
            if (donMH == null) return NotFound();

            return View(donMH);
        }

        // POST: DonMHs/Delete/5 (Admin xóa trực tiếp kèm lý do bắt buộc)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id, string? lyDoXoa)
        {
            if (!PermissionHelper.CanDeleteDirect(HttpContext.Session, "DonMH"))
            {
                TempData["Error"] = "Bạn không có quyền xóa trực tiếp đơn mua hàng!";
                return RedirectToAction(nameof(Index));
            }

            var cleanId = (id ?? "").Trim();
            if (string.IsNullOrWhiteSpace(lyDoXoa))
            {
                TempData["Error"] = "Vui lòng nhập lý do xóa đơn mua hàng để lưu vết kiểm toán cho Kế toán!";
                return RedirectToAction(nameof(Index));
            }

            var donMH = await _context.DonMH
                .Include(d => d.NhaCC)
                .Include(d => d.NhanVien)
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == cleanId);

            if (donMH != null)
            {
                var chiTiets = await _context.Set<CTMH>()
                    .Where(c => c.MaDMH.Trim() == cleanId)
                    .ToListAsync();
                var tongTien = chiTiets.Sum(x => Convert.ToDecimal(x.SLM) * Convert.ToDecimal(x.DGM));

                var store = LoadMeta();
                store.PendingRequests.Remove(cleanId);
                store.DeletedLogs.Add(new DeletedDonMHLog
                {
                    MaDMH = cleanId,
                    NgayDat = donMH.NgayDat,
                    NgayGiao = donMH.NgayGiao,
                    TenNCC = donMH.NhaCC?.TenNCC ?? donMH.MaNCC.ToString(),
                    TenNV = donMH.NhanVien != null ? $"{donMH.NhanVien.HoNV} {donMH.NhanVien.TenNV}".Trim() : donMH.MaNV.ToString(),
                    TongTien = tongTien,
                    LyDoXoa = lyDoXoa.Trim(),
                    NguoiYeuCau = GetCurrentActor(),
                    NguoiDuyet = GetCurrentActor(),
                    ThoiGianXoa = DateTime.Now
                });

                if (chiTiets.Any())
                {
                    _context.Set<CTMH>().RemoveRange(chiTiets);
                }
                _context.DonMH.Remove(donMH);
                await _context.SaveChangesAsync();
                SaveMeta(store);

                TempData["Success"] = $"🗑️ Đã xóa đơn mua hàng {cleanId} và lưu lý do cho Kế toán kiểm tra.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool DonMHExists(string id)
        {
            return _context.DonMH.Any(e => e.MaDMH.Trim() == id.Trim());
        }
    }

    public class DonMHMetaStore
    {
        public Dictionary<string, DonMHDeleteRequest> PendingRequests { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public List<DeletedDonMHLog> DeletedLogs { get; set; } = new();
    }

    public class DonMHDeleteRequest
    {
        public string MaDMH { get; set; } = "";
        public string LyDo { get; set; } = "";
        public string NguoiYeuCau { get; set; } = "";
        public DateTime ThoiGianYeuCau { get; set; }
    }

    public class DeletedDonMHLog
    {
        public string MaDMH { get; set; } = "";
        public DateTime? NgayDat { get; set; }
        public DateTime? NgayGiao { get; set; }
        public string TenNCC { get; set; } = "";
        public string TenNV { get; set; } = "";
        public decimal TongTien { get; set; }
        public string LyDoXoa { get; set; } = "";
        public string NguoiYeuCau { get; set; } = "";
        public string NguoiDuyet { get; set; } = "";
        public DateTime ThoiGianXoa { get; set; }
    }
}