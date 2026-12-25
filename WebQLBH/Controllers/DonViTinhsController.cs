using Microsoft.AspNetCore.Mvc;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class DonViTinhsController : Controller
    {
        private readonly AppDbContext _context;

        public DonViTinhsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. GET: DONVITINHS
        public IActionResult Index()
        {
            return View(_context.DonViTinh_DS());
        }

        // 2. GET: DONVITINHS/Details/5
        public IActionResult Details(byte? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var donvitinh = _context.DonViTinh_CT(id.Value);
            if (donvitinh == null)
            {
                return NotFound();
            }

            return View(donvitinh);
        }

        // 3. GET: DONVITINHS/Create
        public IActionResult Create()
        {
            return View();
        }

        // 4. POST: DONVITINHS/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("MaDVT,TenDVT")] DonViTinh donvitinh)
        {
            if (ModelState.IsValid)
            {
                _context.DonViTinh_Them(donvitinh);
                return RedirectToAction(nameof(Index));
            }
            return View(donvitinh);
        }

        // 5. GET: DONVITINHS/Edit/5
        public IActionResult Edit(byte? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var donvitinh = _context.DonViTinh_CT(id.Value);
            if (donvitinh == null)
            {
                return NotFound();
            }
            return View(donvitinh);
        }

        // 6. POST: DONVITINHS/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(byte id, [Bind("MaDVT,TenDVT")] DonViTinh donvitinh)
        {
            if (id != donvitinh.MaDVT)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                _context.DonViTinh_Sua(donvitinh);
                return RedirectToAction(nameof(Index));
            }
            return View(donvitinh);
        }

        // 7. GET: DONVITINHS/Delete/5
        public IActionResult Delete(byte? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var donvitinh = _context.DonViTinh_CT(id.Value);
            if (donvitinh == null)
            {
                return NotFound();
            }

            return View(donvitinh);
        }

        // 8. POST: DONVITINHS/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(byte id)
        {
            _context.DonViTinh_Xoa(id);
            return RedirectToAction(nameof(Index));
        }
    }
}