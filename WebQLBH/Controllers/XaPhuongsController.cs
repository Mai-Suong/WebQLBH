using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class XaPhuongsController : Controller
    {
        private readonly AppDbContext _context;

        public XaPhuongsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: XaPhuongs
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.XaPhuong.Include(x => x.Tinh);
            return View(await appDbContext.ToListAsync());
        }

        // GET: XaPhuongs/Details/5
        public async Task<IActionResult> Details(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var xaPhuong = await _context.XaPhuong
                .Include(x => x.Tinh)
                .FirstOrDefaultAsync(m => m.MaXP.Trim() == id.Trim());
            if (xaPhuong == null)
            {
                return NotFound();
            }

            return View(xaPhuong);
        }

        // GET: XaPhuongs/Create
        public IActionResult Create()
        {
            ViewData["MaTinh"] = new SelectList(_context.Tinh, "MaTinh", "TenTinh");
            return View();
        }

        // POST: XaPhuongs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaXP,TenXP,MaTinh")] XaPhuong xaPhuong)
        {
            if (ModelState.IsValid)
            {
                xaPhuong.MaXP = xaPhuong.MaXP?.Trim();
                xaPhuong.MaTinh = xaPhuong.MaTinh?.Trim();
                _context.Add(xaPhuong);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MaTinh"] = new SelectList(_context.Tinh, "MaTinh", "TenTinh", xaPhuong.MaTinh);
            return View(xaPhuong);
        }

        // GET: XaPhuongs/Edit/5
        public async Task<IActionResult> Edit(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var xaPhuong = await _context.XaPhuong
                .FirstOrDefaultAsync(m => m.MaXP.Trim() == id.Trim());
            if (xaPhuong == null)
            {
                return NotFound();
            }
            ViewData["MaTinh"] = new SelectList(_context.Tinh, "MaTinh", "TenTinh", xaPhuong.MaTinh);
            return View(xaPhuong);
        }

        // POST: XaPhuongs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaXP,TenXP,MaTinh")] XaPhuong xaPhuong)
        {
            if (id.Trim() != xaPhuong.MaXP?.Trim())
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    xaPhuong.MaTinh = xaPhuong.MaTinh?.Trim();
                    _context.Update(xaPhuong);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!XaPhuongExists(xaPhuong.MaXP))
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
            ViewData["MaTinh"] = new SelectList(_context.Tinh, "MaTinh", "TenTinh", xaPhuong.MaTinh);
            return View(xaPhuong);
        }

        // GET: XaPhuongs/Delete/5
        public async Task<IActionResult> Delete(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var xaPhuong = await _context.XaPhuong
                .Include(x => x.Tinh)
                .FirstOrDefaultAsync(m => m.MaXP.Trim() == id.Trim());
            if (xaPhuong == null)
            {
                return NotFound();
            }

            return View(xaPhuong);
        }

        // POST: XaPhuongs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var xaPhuong = await _context.XaPhuong
                .FirstOrDefaultAsync(m => m.MaXP.Trim() == id.Trim());
            if (xaPhuong != null)
            {
                _context.XaPhuong.Remove(xaPhuong);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool XaPhuongExists(string id)
        {
            return _context.XaPhuong.Any(e => e.MaXP.Trim() == id.Trim());
        }
    }
}