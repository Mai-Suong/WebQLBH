using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class NhaCCsController : Controller
    {
        private readonly AppDbContext _context;

        public NhaCCsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: NhaCCs
        public async Task<IActionResult> Index()
        {
            if (!PermissionHelper.CanView(HttpContext.Session, "NhaCC"))
                return RedirectToAction("Login", "Account");

            var appDbContext = _context.NhaCC.Include(n => n.XaPhuong);
            return View(await appDbContext.ToListAsync());
        }

        // GET: NhaCCs/Details/5
        public async Task<IActionResult> Details(short? id)
        {
            if (id == null) return NotFound();

            var nhaCC = await _context.NhaCC
                .Include(n => n.XaPhuong)
                .FirstOrDefaultAsync(m => m.MaNCC == id);
            if (nhaCC == null) return NotFound();

            return View(nhaCC);
        }

        // GET: NhaCCs/Create
        public IActionResult Create()
        {
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP");
            return View();
        }

        // POST: NhaCCs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaNCC,TenNCC,DienThoai,Email,DiaChi,MaXP")] NhaCC nhaCC)
        {
            if (ModelState.IsValid)
            {
                nhaCC.MaXP = nhaCC.MaXP?.Trim()!;
                _context.Add(nhaCC);
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Đã thêm Nhà cung cấp '{nhaCC.TenNCC}' thành công.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", nhaCC.MaXP);
            return View(nhaCC);
        }

        // GET: NhaCCs/Edit/5
        public async Task<IActionResult> Edit(short? id)
        {
            if (id == null) return NotFound();

            var nhaCC = await _context.NhaCC.FindAsync(id);
            if (nhaCC == null) return NotFound();

            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", nhaCC.MaXP);
            return View(nhaCC);
        }

        // POST: NhaCCs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(short id, [Bind("MaNCC,TenNCC,DienThoai,Email,DiaChi,MaXP")] NhaCC nhaCC)
        {
            if (id != nhaCC.MaNCC) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    nhaCC.MaXP = nhaCC.MaXP?.Trim()!;
                    _context.Update(nhaCC);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã cập nhật Nhà cung cấp '{nhaCC.TenNCC}'.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!NhaCCExists(nhaCC.MaNCC)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaXP"] = new SelectList(_context.XaPhuong, "MaXP", "TenXP", nhaCC.MaXP);
            return View(nhaCC);
        }

        // GET: NhaCCs/Delete/5
        public async Task<IActionResult> Delete(short? id)
        {
            if (id == null) return NotFound();

            var nhaCC = await _context.NhaCC
                .Include(n => n.XaPhuong)
                .FirstOrDefaultAsync(m => m.MaNCC == id);
            if (nhaCC == null) return NotFound();

            return View(nhaCC);
        }

        // POST: NhaCCs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(short id)
        {
            var nhaCC = await _context.NhaCC.FindAsync(id);
            if (nhaCC != null)
            {
                try
                {
                    _context.NhaCC.Remove(nhaCC);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"Đã xóa Nhà cung cấp '{nhaCC.TenNCC}' thành công.";
                }
                catch (DbUpdateException)
                {
                    TempData["Error"] = $"Không thể xóa Nhà cung cấp '{nhaCC.TenNCC}' vì đã có đơn mua hàng liên quan trong hệ thống!";
                }
            }
            return RedirectToAction(nameof(Index));
        }

        private bool NhaCCExists(short id)
        {
            return _context.NhaCC.Any(e => e.MaNCC == id);
        }
    }
}