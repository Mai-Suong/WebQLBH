using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class NhanViensController : Controller
    {
        private readonly AppDbContext _context;

        public NhanViensController(AppDbContext context)
        {
            _context = context;
        }

        // GET: NhanViens
        public async Task<IActionResult> Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "NhanVien"))
                return RedirectToAction("Login", "Account");

            var appDbContext = _context.NhanVien.Include(n => n.PhongBan);
            return View(await appDbContext.ToListAsync());
        }

        // GET: NhanViens/Details/5
        public async Task<IActionResult> Details(byte? id)
        {
            if (id == null) return NotFound();

            var nhanVien = await _context.NhanVien
                .Include(n => n.PhongBan)
                .FirstOrDefaultAsync(m => m.MaNV == id);
            if (nhanVien == null) return NotFound();

            return View(nhanVien);
        }

        // GET: NhanViens/Create
        public IActionResult Create()
        {
            ViewData["MaPB"] = new SelectList(_context.PhongBan, "MaPB", "TenPB");
            return View();
        }

        // POST: NhanViens/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaNV,HoNV,TenNV,DienThoai,Email,TenDN,AnhNV,MaPB")] NhanVien nhanVien, string? matKhauNhap)
        {
            ModelState.Remove("MatKhau");
            if (string.IsNullOrWhiteSpace(matKhauNhap))
                ModelState.AddModelError("MatKhau", "Vui lòng nhập mật khẩu.");

            if (ModelState.IsValid)
            {
                nhanVien.MatKhau = Encoding.UTF8.GetBytes(matKhauNhap!);
                _context.Add(nhanVien);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã thêm nhân viên '{nhanVien.HoNV} {nhanVien.TenNV}' thành công.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaPB"] = new SelectList(_context.PhongBan, "MaPB", "TenPB", nhanVien.MaPB);
            return View(nhanVien);
        }

        // GET: NhanViens/Edit/5
        public async Task<IActionResult> Edit(byte? id)
        {
            if (id == null) return NotFound();

            var nhanVien = await _context.NhanVien.FindAsync(id);
            if (nhanVien == null) return NotFound();

            ViewData["MaPB"] = new SelectList(_context.PhongBan, "MaPB", "TenPB", nhanVien.MaPB);
            return View(nhanVien);
        }

        // POST: NhanViens/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(byte id, [Bind("MaNV,HoNV,TenNV,DienThoai,Email,TenDN,AnhNV,MaPB")] NhanVien nhanVien, string? matKhauNhap)
        {
            if (id != nhanVien.MaNV) return NotFound();
            ModelState.Remove("MatKhau");

            if (ModelState.IsValid)
            {
                try
                {
                    var nvCu = await _context.NhanVien.AsNoTracking().FirstOrDefaultAsync(n => n.MaNV == id);
                    if (nvCu == null) return NotFound();

                    nhanVien.MatKhau = !string.IsNullOrWhiteSpace(matKhauNhap)
                        ? Encoding.UTF8.GetBytes(matKhauNhap)
                        : nvCu.MatKhau;

                    _context.Update(nhanVien);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã cập nhật nhân viên '{nhanVien.HoNV} {nhanVien.TenNV}'.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NhanVienExists(nhanVien.MaNV)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaPB"] = new SelectList(_context.PhongBan, "MaPB", "TenPB", nhanVien.MaPB);
            return View(nhanVien);
        }

        // GET: NhanViens/Delete/5
        public async Task<IActionResult> Delete(byte? id)
        {
            if (id == null) return NotFound();

            var nhanVien = await _context.NhanVien
                .Include(n => n.PhongBan)
                .FirstOrDefaultAsync(m => m.MaNV == id);
            if (nhanVien == null) return NotFound();

            var currentTenDN = HttpContext.Session.GetString("TenDN") ?? "";
            if (!string.IsNullOrEmpty(nhanVien.TenDN) && nhanVien.TenDN.Trim().Equals(currentTenDN.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = "Không thể tự xóa tài khoản quản trị đang đăng nhập!";
                return RedirectToAction(nameof(Index));
            }

            return View(nhanVien);
        }

        // POST: NhanViens/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(byte id)
        {
            var nhanVien = await _context.NhanVien.FindAsync(id);
            if (nhanVien != null)
            {
                var currentTenDN = HttpContext.Session.GetString("TenDN") ?? "";
                if (!string.IsNullOrEmpty(nhanVien.TenDN) && nhanVien.TenDN.Trim().Equals(currentTenDN.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    TempData["Error"] = "Không thể tự xóa tài khoản quản trị đang đăng nhập!";
                    return RedirectToAction(nameof(Index));
                }

                try
                {
                    _context.NhanVien.Remove(nhanVien);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã xóa nhân viên '{nhanVien.HoNV} {nhanVien.TenNV}' thành công.";
                }
                catch (DbUpdateException)
                {
                    TempData["Error"] = $"Không thể xóa nhân viên '{nhanVien.HoNV} {nhanVien.TenNV}' vì nhân viên này đã lập đơn hàng trong hệ thống!";
                }
            }
            return RedirectToAction(nameof(Index));
        }

        private bool NhanVienExists(byte id)
        {
            return _context.NhanVien.Any(e => e.MaNV == id);
        }
    }
}