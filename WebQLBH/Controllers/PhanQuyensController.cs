using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class PhanQuyensController : Controller
    {
        private readonly AppDbContext _context;

        public PhanQuyensController(AppDbContext context)
        {
            _context = context;
        }

        // GET: PhanQuyens
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.PhanQuyen
                .Include(p => p.NhanVien)
                .Include(p => p.Quyen);
            return View(await appDbContext.ToListAsync());
        }

        // GET: PhanQuyens/Details?maQuyen=1&maNV=1
        public async Task<IActionResult> Details(byte? maQuyen, byte? maNV)
        {
            if (maQuyen == null || maNV == null)
            {
                return NotFound();
            }

            var phanQuyen = await _context.PhanQuyen
                .Include(p => p.NhanVien)
                .Include(p => p.Quyen)
                .FirstOrDefaultAsync(m => m.MaQuyen == maQuyen && m.MaNV == maNV);
            if (phanQuyen == null)
            {
                return NotFound();
            }

            return View(phanQuyen);
        }

        // GET: PhanQuyens/Create
        public IActionResult Create()
        {
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV");
            ViewData["MaQuyen"] = new SelectList(_context.Quyen, "MaQuyen", "TenQuyen");
            return View();
        }

        // POST: PhanQuyens/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaQuyen,MaNV")] PhanQuyen phanQuyen)
        {
            if (_context.PhanQuyen.Any(p => p.MaQuyen == phanQuyen.MaQuyen && p.MaNV == phanQuyen.MaNV))
            {
                ModelState.AddModelError("", "Nhân viên này đã được cấp quyền này rồi.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(phanQuyen);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", phanQuyen.MaNV);
            ViewData["MaQuyen"] = new SelectList(_context.Quyen, "MaQuyen", "TenQuyen", phanQuyen.MaQuyen);
            return View(phanQuyen);
        }

        // GET: PhanQuyens/Edit?maQuyen=1&maNV=1
        public async Task<IActionResult> Edit(byte? maQuyen, byte? maNV)
        {
            if (maQuyen == null || maNV == null)
            {
                return NotFound();
            }

            var phanQuyen = await _context.PhanQuyen.FindAsync(maQuyen, maNV);
            if (phanQuyen == null)
            {
                return NotFound();
            }

            ViewBag.MaQuyenCu = maQuyen;
            ViewBag.MaNVCu = maNV;
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", phanQuyen.MaNV);
            ViewData["MaQuyen"] = new SelectList(_context.Quyen, "MaQuyen", "TenQuyen", phanQuyen.MaQuyen);
            return View(phanQuyen);
        }

        // POST: PhanQuyens/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(byte maQuyenCu, byte maNVCu, [Bind("MaQuyen,MaNV")] PhanQuyen phanQuyen)
        {
            if (ModelState.IsValid)
            {
                // Vì khóa chính không update trực tiếp được trong EF Core nên xóa bản ghi cũ và thêm bản ghi mới
                var pqCu = await _context.PhanQuyen.FindAsync(maQuyenCu, maNVCu);
                if (pqCu != null)
                {
                    _context.PhanQuyen.Remove(pqCu);
                }
                _context.PhanQuyen.Add(phanQuyen);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewBag.MaQuyenCu = maQuyenCu;
            ViewBag.MaNVCu = maNVCu;
            ViewData["MaNV"] = new SelectList(_context.NhanVien, "MaNV", "TenNV", phanQuyen.MaNV);
            ViewData["MaQuyen"] = new SelectList(_context.Quyen, "MaQuyen", "TenQuyen", phanQuyen.MaQuyen);
            return View(phanQuyen);
        }

        // GET: PhanQuyens/Delete?maQuyen=1&maNV=1
        public async Task<IActionResult> Delete(byte? maQuyen, byte? maNV)
        {
            if (maQuyen == null || maNV == null)
            {
                return NotFound();
            }

            var phanQuyen = await _context.PhanQuyen
                .Include(p => p.NhanVien)
                .Include(p => p.Quyen)
                .FirstOrDefaultAsync(m => m.MaQuyen == maQuyen && m.MaNV == maNV);
            if (phanQuyen == null)
            {
                return NotFound();
            }

            return View(phanQuyen);
        }

        // POST: PhanQuyens/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(byte maQuyen, byte maNV)
        {
            var phanQuyen = await _context.PhanQuyen.FindAsync(maQuyen, maNV);
            if (phanQuyen != null)
            {
                _context.PhanQuyen.Remove(phanQuyen);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}