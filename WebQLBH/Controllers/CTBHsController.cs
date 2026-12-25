using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class CTBHsController : Controller
    {
        private readonly AppDbContext _context;

        public CTBHsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: CTBHs
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.CTBH
                .Include(c => c.DonBH)
                .Include(c => c.SanPham);
            return View(await appDbContext.ToListAsync());
        }

        // GET: CTBHs/Details?maDBH=DBH000001&maSP=SP00000001
        public async Task<IActionResult> Details(string? maDBH, string? maSP)
        {
            if (maDBH == null || maSP == null)
            {
                return NotFound();
            }

            var ctbh = await _context.CTBH
                .Include(c => c.DonBH)
                .Include(c => c.SanPham)
                .FirstOrDefaultAsync(m => m.MaDBH.Trim() == maDBH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctbh == null)
            {
                return NotFound();
            }

            return View(ctbh);
        }

        // GET: CTBHs/Create
        public IActionResult Create()
        {
            ViewData["MaDBH"] = new SelectList(_context.DonBH, "MaDBH", "MaDBH");
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP");
            return View();
        }

        // POST: CTBHs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaDBH,MaSP,SLB,DGB")] CTBH ctbh)
        {
            ctbh.MaDBH = ctbh.MaDBH?.Trim()!;
            ctbh.MaSP = ctbh.MaSP?.Trim()!;

            if (_context.CTBH.Any(c => c.MaDBH.Trim() == ctbh.MaDBH && c.MaSP.Trim() == ctbh.MaSP))
            {
                ModelState.AddModelError("", "Sản phẩm này đã có trong đơn bán hàng này rồi.");
            }

            if (ModelState.IsValid)
            {
                _context.Add(ctbh);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaDBH"] = new SelectList(_context.DonBH, "MaDBH", "MaDBH", ctbh.MaDBH);
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP", ctbh.MaSP);
            return View(ctbh);
        }

        // GET: CTBHs/Edit?maDBH=DBH000001&maSP=SP00000001
        public async Task<IActionResult> Edit(string? maDBH, string? maSP)
        {
            if (maDBH == null || maSP == null)
            {
                return NotFound();
            }

            var ctbh = await _context.CTBH
                .FirstOrDefaultAsync(m => m.MaDBH.Trim() == maDBH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctbh == null)
            {
                return NotFound();
            }

            ViewData["MaDBH"] = new SelectList(_context.DonBH, "MaDBH", "MaDBH", ctbh.MaDBH);
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP", ctbh.MaSP);
            return View(ctbh);
        }

        // POST: CTBHs/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string maDBH, string maSP, [Bind("MaDBH,MaSP,SLB,DGB")] CTBH ctbh)
        {
            if (maDBH.Trim() != ctbh.MaDBH?.Trim() || maSP.Trim() != ctbh.MaSP?.Trim())
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(ctbh);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CTBHExists(ctbh.MaDBH, ctbh.MaSP))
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
            ViewData["MaDBH"] = new SelectList(_context.DonBH, "MaDBH", "MaDBH", ctbh.MaDBH);
            ViewData["MaSP"] = new SelectList(_context.SanPhams, "MaSP", "TenSP", ctbh.MaSP);
            return View(ctbh);
        }

        // GET: CTBHs/Delete?maDBH=DBH000001&maSP=SP00000001
        public async Task<IActionResult> Delete(string? maDBH, string? maSP)
        {
            if (maDBH == null || maSP == null)
            {
                return NotFound();
            }

            var ctbh = await _context.CTBH
                .Include(c => c.DonBH)
                .Include(c => c.SanPham)
                .FirstOrDefaultAsync(m => m.MaDBH.Trim() == maDBH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctbh == null)
            {
                return NotFound();
            }

            return View(ctbh);
        }

        // POST: CTBHs/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string maDBH, string maSP)
        {
            var ctbh = await _context.CTBH
                .FirstOrDefaultAsync(m => m.MaDBH.Trim() == maDBH.Trim() && m.MaSP.Trim() == maSP.Trim());
            if (ctbh != null)
            {
                _context.CTBH.Remove(ctbh);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CTBHExists(string maDBH, string maSP)
        {
            return _context.CTBH.Any(e => e.MaDBH.Trim() == maDBH.Trim() && e.MaSP.Trim() == maSP.Trim());
        }
    }
}