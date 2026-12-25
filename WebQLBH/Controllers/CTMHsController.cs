using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class CTMHsController : Controller
    {
        private readonly AppDbContext _context;

        public CTMHsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: CTMHs
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.CTMH
                .Include(c => c.DonMH)
                .Include(c => c.SanPham);
            return View(await appDbContext.ToListAsync());
        }

        // GET: CTMHs/Details?maDMH=DMH0001&maSP=SP00000001
        public async Task<IActionResult> Details(string? maDMH, string? maSP)
        {
            if (maDMH == null || maSP == null)
            {
                return NotFound();
            }

            var ctmh = await _context.CTMH
                .Include(c => c.DonMH)
                .Include(c => c.SanPham)
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == maDMH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctmh == null)
            {
                return NotFound();
            }

            return View(ctmh);
        }

        // GET: CTMHs/Create
        public IActionResult Create()
        {
            ViewData["MaDMH"] = new SelectList(_context.DonMH, "MaDMH", "MaDMH");
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP");
            return View();
        }

        // POST: CTMHs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaDMH,MaSP,SLM,DGM")] CTMH ctmh)
        {
            ctmh.MaDMH = ctmh.MaDMH?.Trim()!;
            ctmh.MaSP = ctmh.MaSP?.Trim()!;

            if (_context.CTMH.Any(c => c.MaDMH.Trim() == ctmh.MaDMH && c.MaSP.Trim() == ctmh.MaSP))
            {
                ModelState.AddModelError("", "Sản phẩm này đã có trong đơn mua hàng này rồi.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(ctmh);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaDMH"] = new SelectList(_context.DonMH, "MaDMH", "MaDMH", ctmh.MaDMH);
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP", ctmh.MaSP);
            return View(ctmh);
        }

        // GET: CTMHs/Edit?maDMH=DMH0001&maSP=SP00000001
        public async Task<IActionResult> Edit(string? maDMH, string? maSP)
        {
            if (maDMH == null || maSP == null)
            {
                return NotFound();
            }

            var ctmh = await _context.CTMH
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == maDMH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctmh == null)
            {
                return NotFound();
            }

            ViewData["MaDMH"] = new SelectList(_context.DonMH, "MaDMH", "MaDMH", ctmh.MaDMH);
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP", ctmh.MaSP);
            return View(ctmh);
        }

        // POST: CTMHs/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string maDMH, string maSP, [Bind("MaDMH,MaSP,SLM,DGM")] CTMH ctmh)
        {
            if (maDMH.Trim() != ctmh.MaDMH?.Trim() || maSP.Trim() != ctmh.MaSP?.Trim())
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ctmh);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CTMHExists(ctmh.MaDMH, ctmh.MaSP))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaDMH"] = new SelectList(_context.DonMH, "MaDMH", "MaDMH", ctmh.MaDMH);
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP", ctmh.MaSP);
            return View(ctmh);
        }

        // GET: CTMHs/Delete?maDMH=DMH0001&maSP=SP00000001
        public async Task<IActionResult> Delete(string? maDMH, string? maSP)
        {
            if (maDMH == null || maSP == null)
            {
                return NotFound();
            }

            var ctmh = await _context.CTMH
                .Include(c => c.DonMH)
                .Include(c => c.SanPham)
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == maDMH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctmh == null)
            {
                return NotFound();
            }

            return View(ctmh);
        }

        // POST: CTMHs/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string maDMH, string maSP)
        {
            var ctmh = await _context.CTMH
                .FirstOrDefaultAsync(m => m.MaDMH.Trim() == maDMH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctmh != null)
            {
                _context.CTMH.Remove(ctmh);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CTMHExists(string maDMH, string maSP)
        {
            return _context.CTMH.Any(e => e.MaDMH.Trim() == maDMH.Trim() && e.MaSP.Trim() == maSP.Trim());
        }
    }
}