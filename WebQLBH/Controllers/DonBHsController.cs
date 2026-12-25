using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class DonBHsController : Controller
    {
        private readonly AppDbContext _context;

        public DonBHsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: DonBHs
        public async Task<IActionResult> Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "DonBH"))
            {
                TempData["Error"] = "Bạn không có quyền truy cập chức năng Đơn bán hàng.";
                return RedirectToAction("Index", "Home");
            }

            var allOrders = await _context.DonBH
                .Include(d => d.XaPhuong)
                .Include(d => d.NhanVien)
                .Include(d => d.KhachHang)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            bool canSeeDeleted = PermissionHelper.CanViewDeletedOrders(HttpContext.Session);

            // Nếu không phải Kế toán hoặc Admin, ẩn các đơn đã được Admin duyệt xóa
            var visibleOrders = canSeeDeleted
                ? allOrders
                : allOrders.Where(d => !OrderMetaHelper.GetDonBH(d.MaDBH, d.NgayGiao).DaXoaMem).ToList();

            // Tính tổng tiền từng đơn từ bảng CTBH
            var maDonList = visibleOrders.Select(d => d.MaDBH.Trim()).ToList();
            var chiTietList = await _context.Set<CTBH>()
                .Where(c => maDonList.Contains(c.MaDBH.Trim()))
                .ToListAsync();

            var tongTienTheoDon = chiTietList
                .GroupBy(c => c.MaDBH.Trim())
                .ToDictionary(g => g.Key, g => g.Sum(x => x.SLB * x.DGB));

            ViewBag.TongTienTheoDon = tongTienTheoDon;
            return View(visibleOrders);
        }

        // GET: DonBHs/Details/5
        public async Task<IActionResult> Details(string? id)
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "DonBH"))
                return RedirectToAction("Index", "Home");

            if (id == null) return NotFound();

            var donBH = await _context.DonBH
                .Include(d => d.XaPhuong)
                .Include(d => d.NhanVien)
                .Include(d => d.KhachHang)
                .FirstOrDefaultAsync(m => m.MaDBH.Trim() == id.Trim());

            if (donBH == null) return NotFound();

            var meta = OrderMetaHelper.GetDonBH(donBH.MaDBH, donBH.NgayGiao);
            if (meta.DaXoaMem && !PermissionHelper.CanViewDeletedOrders(HttpContext.Session))
                return NotFound();

            ViewBag.ChiTietDon = await _context.Set<CTBH>()
                .Include(c => c.SanPham)
                .Where(c => c.MaDBH.Trim() == id.Trim())
                .ToListAsync();

            return View(donBH);
        }

        // GET: DonBHs/Create
        public IActionResult Create()
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonBH"))
            {
                TempData["Error"] = "Bạn không có quyền tạo mới đơn bán hàng.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP");
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV");
            ViewData["MaKH"] = new SelectList(_context.KhachHang, "MaKH", "TenKH");
            return View();
        }

        // POST: DonBHs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaDBH,NgayDat,NgayGiao,DCGH,MaXP,MaNV,MaKH")] DonBH donBH)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonBH"))
                return RedirectToAction(nameof(Index));

            if (ModelState.IsValid)
            {
                donBH.MaDBH = donBH.MaDBH?.Trim()!;
                donBH.MaXP = donBH.MaXP?.Trim()!;
                _context.Add(donBH);
                await _context.SaveChangesAsync();

                OrderMetaHelper.SaveDonBHStatus(
                    donBH.MaDBH,
                    donBH.NgayGiao.HasValue ? "Đang vận chuyển" : "Đang xử lý");

                TempData["Success"] = $"Đã tạo đơn bán hàng {donBH.MaDBH}.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", donBH.MaXP);
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", donBH.MaNV);
            ViewData["MaKH"] = new SelectList(_context.KhachHang, "MaKH", "TenKH", donBH.MaKH);
            return View(donBH);
        }

        // GET: DonBHs/Edit/5
        public async Task<IActionResult> Edit(string? id)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonBH"))
            {
                TempData["Error"] = "Bạn không có quyền chỉnh sửa đơn bán hàng.";
                return RedirectToAction(nameof(Index));
            }

            if (id == null) return NotFound();

            var donBH = await _context.DonBH.FirstOrDefaultAsync(m => m.MaDBH.Trim() == id.Trim());
            if (donBH == null) return NotFound();

            var meta = OrderMetaHelper.GetDonBH(donBH.MaDBH, donBH.NgayGiao);
            if (meta.DaXoaMem)
            {
                TempData["Error"] = "Đơn hàng đã bị xóa, không thể chỉnh sửa.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", donBH.MaXP);
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", donBH.MaNV);
            ViewData["MaKH"] = new SelectList(_context.KhachHang, "MaKH", "TenKH", donBH.MaKH);
            return View(donBH);
        }

        // POST: DonBHs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaDBH,NgayDat,NgayGiao,DCGH,MaXP,MaNV,MaKH")] DonBH donBH)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonBH"))
                return RedirectToAction(nameof(Index));

            if (id.Trim() != donBH.MaDBH?.Trim()) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    donBH.MaDBH = donBH.MaDBH?.Trim()!;
                    donBH.MaXP = donBH.MaXP?.Trim()!;
                    _context.Update(donBH);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã cập nhật thông tin đơn {donBH.MaDBH}.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!DonBHExists(donBH.MaDBH)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", donBH.MaXP);
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", donBH.MaNV);
            ViewData["MaKH"] = new SelectList(_context.KhachHang, "MaKH", "TenKH", donBH.MaKH);
            return View(donBH);
        }

        // POST: Cập nhật ngày giao hàng & trạng thái (Đang xử lý / Đang vận chuyển / Đã giao)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhatGiaoHang(string maDBH, DateTime? ngayGiao, string trangThai)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonBH"))
            {
                TempData["Error"] = "Bạn không có quyền cập nhật trạng thái giao hàng.";
                return RedirectToAction(nameof(Index));
            }

            var don = await _context.DonBH.FirstOrDefaultAsync(d => d.MaDBH.Trim() == maDBH.Trim());
            if (don == null) return NotFound();

            var meta = OrderMetaHelper.GetDonBH(don.MaDBH, don.NgayGiao);
            if (meta.DaXoaMem || meta.TrangThai == "Đã hủy")
            {
                TempData["Error"] = "Đơn hàng đã bị hủy hoặc xóa, không thể cập nhật giao hàng.";
                return RedirectToAction(nameof(Index));
            }

            don.NgayGiao = ngayGiao;
            await _context.SaveChangesAsync();

            var trangThaiMoi = string.IsNullOrWhiteSpace(trangThai) ? "Đang xử lý" : trangThai.Trim();
            OrderMetaHelper.SaveDonBHStatus(don.MaDBH, trangThaiMoi);

            TempData["Success"] = $"Đã cập nhật giao hàng đơn {don.MaDBH.Trim()} → {trangThaiMoi}.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Nhân viên hủy đơn hàng (bắt buộc nhập lý do cho khách hàng xem)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HuyDonHangNhanVien(string maDBH, string lyDoHuy)
        {
            if (!PermissionHelper.CanCreateOrEdit(HttpContext.Session, "DonBH"))
            {
                TempData["Error"] = "Bạn không có quyền hủy đơn bán hàng.";
                return RedirectToAction(nameof(Index));
            }

            var don = await _context.DonBH.FirstOrDefaultAsync(d => d.MaDBH.Trim() == maDBH.Trim());
            if (don == null) return NotFound();

            if (string.IsNullOrWhiteSpace(lyDoHuy))
            {
                TempData["Error"] = "Bắt buộc phải nhập lý do hủy đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            OrderMetaHelper.SaveDonBHStatus(don.MaDBH, "Đã hủy", lyDoHuy.Trim());
            TempData["Success"] = $"Đã hủy đơn hàng {don.MaDBH.Trim()} (Lý do: {lyDoHuy.Trim()}).";
            return RedirectToAction(nameof(Index));
        }

        // POST: Nhân viên Kinh doanh gửi yêu cầu xóa đơn lên Admin duyệt (bắt buộc nhập lý do)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> YeuCauXoaDon(string maDBH, string lyDoXoa)
        {
            if (!PermissionHelper.CanRequestDeleteOrder(HttpContext.Session) && !PermissionHelper.CanApproveDeleteOrder(HttpContext.Session))
            {
                TempData["Error"] = "Bạn không có quyền xóa đơn bán hàng.";
                return RedirectToAction(nameof(Index));
            }

            var don = await _context.DonBH.FirstOrDefaultAsync(d => d.MaDBH.Trim() == maDBH.Trim());
            if (don == null) return NotFound();

            if (string.IsNullOrWhiteSpace(lyDoXoa))
            {
                TempData["Error"] = "Vui lòng nhập lý do xóa đơn hàng!";
                return RedirectToAction(nameof(Index));
            }

            var nguoiThaoTac = HttpContext.Session.GetString("HoTen") ?? HttpContext.Session.GetString("TenDN") ?? "Nhân viên";

            // Nếu chính Admin Phòng Kỹ thuật xóa trực tiếp -> lưu vết xóa mềm luôn để Kế toán đối soát
            if (PermissionHelper.CanApproveDeleteOrder(HttpContext.Session))
            {
                OrderMetaHelper.RequestDelete("BH", don.MaDBH, nguoiThaoTac, lyDoXoa.Trim());
                OrderMetaHelper.ApproveDelete("BH", don.MaDBH, nguoiThaoTac);
                TempData["Success"] = $"Admin đã xóa đơn bán hàng {don.MaDBH.Trim()} (đã lưu vết cho Kế toán).";
            }
            else
            {
                OrderMetaHelper.RequestDelete("BH", don.MaDBH, nguoiThaoTac, lyDoXoa.Trim());
                TempData["Success"] = $"Đã gửi yêu cầu xóa đơn {don.MaDBH.Trim()} lên Admin duyệt.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Admin Phòng Kỹ thuật duyệt yêu cầu xóa đơn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DuyetXoaDon(string maDBH)
        {
            if (!PermissionHelper.CanApproveDeleteOrder(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Admin Phòng Kỹ thuật mới có quyền duyệt xóa đơn hàng.";
                return RedirectToAction(nameof(Index));
            }

            var nguoiDuyet = HttpContext.Session.GetString("HoTen") ?? HttpContext.Session.GetString("TenDN") ?? "Admin";
            OrderMetaHelper.ApproveDelete("BH", maDBH, nguoiDuyet);
            TempData["Success"] = $"Đã duyệt xóa đơn bán hàng {maDBH.Trim()} khỏi danh sách quản trị.";
            return RedirectToAction(nameof(Index));
        }

        // POST: Admin Phòng Kỹ thuật từ chối yêu cầu xóa đơn
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TuChoiXoaDon(string maDBH)
        {
            if (!PermissionHelper.CanApproveDeleteOrder(HttpContext.Session))
            {
                TempData["Error"] = "Chỉ Admin Phòng Kỹ thuật mới có quyền từ chối yêu cầu xóa.";
                return RedirectToAction(nameof(Index));
            }

            OrderMetaHelper.RejectDelete("BH", maDBH);
            TempData["Success"] = $"Đã từ chối yêu cầu xóa đơn bán hàng {maDBH.Trim()}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: DonBHs/Delete/5 (Chuyển hướng về Index dùng luồng modal chuẩn)
        public IActionResult Delete(string? id)
        {
            return RedirectToAction(nameof(Index));
        }

        private bool DonBHExists(string id)
        {
            return _context.DonBH.Any(e => e.MaDBH.Trim() == id.Trim());
        }
    }
}