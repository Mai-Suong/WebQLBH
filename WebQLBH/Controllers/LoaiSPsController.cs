using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class LoaiSPsController : Controller
    {
        private readonly AppDbContext _context;

        public LoaiSPsController(AppDbContext context)
        {
            _context = context;
        }

        // 1. GET: LoaiSPs (Trang danh sách)
        public IActionResult Index()
        {
            return View(_context.LoaiSP_DS());
        }

        // 2. GET: LoaiSPs/Details/5 (Xem chi tiết)
        public IActionResult Details(short id)
        {
            var loaiSP = _context.LoaiSP_CT(id);
            if (loaiSP == null)
            {
                return NotFound();
            }
            return View(loaiSP);
        }

        // 3. GET: LoaiSPs/Create (Mở form thêm mới)
        public IActionResult Create()
        {
            ViewBag.NhomSPs = new SelectList(_context.NhomSP_DS(), "MaNSP", "TenNSP");
            return View();
        }

        // POST: LoaiSPs/Create (Lưu thêm mới)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create([Bind("MaLSP,TenLSP,MaNSP")] LoaiSP loaiSP)
        {
            _context.LoaiSP_Them(loaiSP);
            return RedirectToAction(nameof(Index));
        }

        // 4. GET: LoaiSPs/Edit/5 (Mở form sửa)
        public IActionResult Edit(short id)
        {
            ViewBag.NhomSPs = new SelectList(_context.NhomSP_DS(), "MaNSP", "TenNSP");
            return View(_context.LoaiSP_CT(id));
        }

        // POST: LoaiSPs/Edit/5 (Lưu sửa - Bạn đang thiếu hàm này!)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(short id, [Bind("MaLSP,TenLSP,MaNSP")] LoaiSP loaiSP)
        {
            _context.LoaiSP_Sua(loaiSP);
            return RedirectToAction(nameof(Index));
        }

        // 5. GET: LoaiSPs/Delete/5 (Mở trang xác nhận xóa)
        public IActionResult Delete(short id)
        {
            var loaiSP = _context.LoaiSP_CT(id);
            if (loaiSP == null)
            {
                return NotFound();
            }
            return View(loaiSP);
        }

        // POST: LoaiSPs/Delete/5 (Thực hiện xóa)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(short id)
        {
            _context.LoaiSP_Xoa(id);
            return RedirectToAction(nameof(Index));
        }
    }
}