using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class TinhsController : Controller
    {
        private readonly AppDbContext _context;

        public TinhsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Tinhs
        public async Task<IActionResult> Index()
        {
            return View(await _context.Tinh.ToListAsync());
        }

        // GET: Tinhs/Details/5
        public async Task<IActionResult> Details(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tinh = await _context.Tinh
                .FirstOrDefaultAsync(m => m.MaTinh.Trim() == id.Trim());
            if (tinh == null)
            {
                return NotFound();
            }

            return View(tinh);
        }

        // GET: Tinhs/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: Tinhs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaTinh,TenTinh")] Tinh tinh)
        {
            if (ModelState.IsValid)
            {
                tinh.MaTinh = tinh.MaTinh?.Trim();
                _context.Add(tinh);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(tinh);
        }

        // GET: Tinhs/Edit/5
        public async Task<IActionResult> Edit(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tinh = await _context.Tinh
                .FirstOrDefaultAsync(m => m.MaTinh.Trim() == id.Trim());
            if (tinh == null)
            {
                return NotFound();
            }
            return View(tinh);
        }

        // POST: Tinhs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaTinh,TenTinh")] Tinh tinh)
        {
            if (id.Trim() != tinh.MaTinh?.Trim())
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(tinh);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!TinhExists(tinh.MaTinh))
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
            return View(tinh);
        }

        // GET: Tinhs/Delete/5
        public async Task<IActionResult> Delete(string? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tinh = await _context.Tinh
                .FirstOrDefaultAsync(m => m.MaTinh.Trim() == id.Trim());
            if (tinh == null)
            {
                return NotFound();
            }

            return View(tinh);
        }

        // POST: Tinhs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var tinh = await _context.Tinh
                .FirstOrDefaultAsync(m => m.MaTinh.Trim() == id.Trim());
            if (tinh != null)
            {
                _context.Tinh.Remove(tinh);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool TinhExists(string id)
        {
            return _context.Tinh.Any(e => e.MaTinh.Trim() == id.Trim());
        }
    }
}