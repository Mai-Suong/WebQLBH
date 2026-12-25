using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class KhachHangsController : Controller
    {
        private readonly AppDbContext _context;

        public KhachHangsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: KhachHangs
        public async Task<IActionResult> Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "KhachHang"))
                return RedirectToAction("Login", "Account");

            var appDbContext = _context.KhachHang.Include(k => k.XaPhuong);
            return View(await appDbContext.ToListAsync());
        }

        // GET: KhachHangs/Details/5
        public async Task<IActionResult> Details(short? id)
        {
            if (id == null) return NotFound();

            var khachHang = await _context.KhachHang
                .Include(k => k.XaPhuong)
                .FirstOrDefaultAsync(m => m.MaKH == id);
            if (khachHang == null) return NotFound();

            return View(khachHang);
        }

        // GET: KhachHangs/Create
        public IActionResult Create()
        {
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP");
            return View();
        }

        // POST: KhachHangs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaKH,HoKH,TenKH,DienThoai,Email,DiaChi,MaXP,TenDN")] KhachHang khachHang, string matKhauNhap)
        {
            ModelState.Remove("MatKhau");
            if (string.IsNullOrWhiteSpace(matKhauNhap))
                ModelState.AddModelError("MatKhau", "Vui lòng nhập mật khẩu.");
            else
                khachHang.MatKhau = Encoding.UTF8.GetBytes(matKhauNhap);

            if (ModelState.IsValid)
            {
                khachHang.MaXP = khachHang.MaXP?.Trim()!;
                _context.Add(khachHang);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã thêm khách hàng '{khachHang.HoKH} {khachHang.TenKH}' thành công.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", khachHang.MaXP);
            return View(khachHang);
        }

        // GET: KhachHangs/Edit/5
        public async Task<IActionResult> Edit(short? id)
        {
            if (id == null) return NotFound();

            var khachHang = await _context.KhachHang.FindAsync(id);
            if (khachHang == null) return NotFound();

            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", khachHang.MaXP);
            return View(khachHang);
        }

        // POST: KhachHangs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(short id, [Bind("MaKH,HoKH,TenKH,DienThoai,Email,DiaChi,MaXP,TenDN")] KhachHang khachHang, string? matKhauNhap)
        {
            if (id != khachHang.MaKH) return NotFound();
            ModelState.Remove("MatKhau");

            var khCu = await _context.KhachHang.AsNoTracking().FirstOrDefaultAsync(k => k.MaKH == id);
            if (khCu == null) return NotFound();

            khachHang.MatKhau = !string.IsNullOrWhiteSpace(matKhauNhap)
                ? Encoding.UTF8.GetBytes(matKhauNhap)
                : khCu.MatKhau;

            if (ModelState.IsValid)
            {
                try
                {
                    khachHang.MaXP = khachHang.MaXP?.Trim()!;
                    _context.Update(khachHang);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã cập nhật khách hàng '{khachHang.HoKH} {khachHang.TenKH}'.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!KhachHangExists(khachHang.MaKH)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", khachHang.MaXP);
            return View(khachHang);
        }

        // GET: KhachHangs/Delete/5
        public async Task<IActionResult> Delete(short? id)
        {
            if (id == null) return NotFound();

            var khachHang = await _context.KhachHang
                .Include(k => k.XaPhuong)
                .FirstOrDefaultAsync(m => m.MaKH == id);
            if (khachHang == null) return NotFound();

            return View(khachHang);
        }

        // POST: KhachHangs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(short id)
        {
            var khachHang = await _context.KhachHang.FindAsync(id);
            if (khachHang != null)
            {
                try
                {
                    _context.KhachHang.Remove(khachHang);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã xóa tài khoản khách hàng '{khachHang.HoKH} {khachHang.TenKH}' thành công.";
                }
                catch (DbUpdateException)
                {
                    TempData["Error"] = $"Không thể xóa khách hàng '{khachHang.HoKH} {khachHang.TenKH}' vì tài khoản này đã có đơn đặt hàng trong hệ thống!";
                }
            }
            return RedirectToAction(nameof(Index));
        }

        private bool KhachHangExists(short id)
        {
            return _context.KhachHang.Any(e => e.MaKH == id);
        }
    }
}