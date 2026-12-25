using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using WebQLBH.Data;
using WebQLBH.Models;

namespace WebQLBH.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private const string CartSessionKey = "UserCart";

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString(CartSessionKey);
            if (string.IsNullOrEmpty(json)) return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(CartSessionKey, JsonSerializer.Serialize(cart));
        }

        // GET: / hoặc /Home/Index
        public async Task<IActionResult> Index(string? tuKhoa, short? maLSP, int? maNSP)
        {
            // Hễ chọn Nhóm sản phẩm thì chuyển thẳng sang trang riêng NhomSanPham
            if (maNSP.HasValue)
            {
                return RedirectToAction("NhomSanPham", new { maNSP = maNSP.Value, maLSP = maLSP });
            }

            ViewBag.DanhSachLoai = await _context.LoaiSPs.ToListAsync();
            ViewBag.DanhSachNhom = await _context.NhomSPs.ToListAsync();
            ViewBag.MaLSP = maLSP;
            ViewBag.TuKhoa = tuKhoa;

            if (maLSP.HasValue)
            {
                var loai = await _context.LoaiSPs.FirstOrDefaultAsync(l => l.MaLSP == maLSP.Value);
                ViewBag.TenLoaiDangChon = loai?.TenLSP;
            }

            var query = _context.SanPhams
                .Include(sp => sp.LoaiSP)
                .AsQueryable();

            if (maLSP.HasValue)
                query = query.Where(sp => sp.MaLSP == maLSP.Value);

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                var cacTuKhoa = tuKhoa.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                foreach (var tu in cacTuKhoa)
                {
                    var keyword = tu.ToLower();
                    query = query.Where(sp => sp.TenSP.ToLower().Contains(keyword));
                }
            }

            var danhSachSP = await query.ToListAsync();
            return View(danhSachSP);
        }

        // GET: /Home/NhomSanPham?maNSP=1 (Trang riêng cho Nhóm sản phẩm)
        public async Task<IActionResult> NhomSanPham(int? maNSP, short? maLSP)
        {
            var danhSachNhom = await _context.NhomSPs.ToListAsync();
            ViewBag.DanhSachNhom = danhSachNhom;

            NhomSP? nhomDangChon = null;
            if (maNSP.HasValue)
            {
                nhomDangChon = danhSachNhom.FirstOrDefault(n => n.MaNSP == maNSP.Value);
            }
            else if (danhSachNhom.Any())
            {
                nhomDangChon = danhSachNhom.First();
                maNSP = nhomDangChon.MaNSP;
            }

            ViewBag.NhomDangChon = nhomDangChon;
            ViewBag.MaNSP = maNSP;
            ViewBag.MaLSP = maLSP;

            // Chỉ lấy các Loại sản phẩm thuộc Nhóm sản phẩm đang chọn
            var danhSachLoaiTheoNhom = maNSP.HasValue
                ? await _context.LoaiSPs.Where(l => l.MaNSP == maNSP.Value).ToListAsync()
                : await _context.LoaiSPs.ToListAsync();

            ViewBag.DanhSachLoaiTheoNhom = danhSachLoaiTheoNhom;

            // Chỉ lấy các Sản phẩm thuộc Nhóm sản phẩm đang chọn
            var query = _context.SanPhams
                .Include(sp => sp.LoaiSP)
                .AsQueryable();

            if (maNSP.HasValue)
                query = query.Where(sp => sp.LoaiSP != null && sp.LoaiSP.MaNSP == maNSP.Value);

            if (maLSP.HasValue)
                query = query.Where(sp => sp.MaLSP == maLSP.Value);

            var danhSachSP = await query.ToListAsync();
            return View(danhSachSP);
        }

        // GET: /Home/Details/SP001
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NotFound();

            var sp = await _context.SanPhams
                .Include(s => s.LoaiSP)
                .Include(s => s.DonViTinh)
                .FirstOrDefaultAsync(s => s.MaSP.Trim() == id.Trim());

            if (sp == null) return NotFound();

            return View(sp);
        }

        // POST: /Home/AddToCart (Không cần đăng nhập vẫn thêm được vào giỏ!)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(string maSP, int soLuong = 1, bool muaNgay = false)
        {
            if (string.IsNullOrWhiteSpace(maSP)) return RedirectToAction("Index");

            var sp = await _context.SanPhams
                .Include(s => s.DonViTinh)
                .FirstOrDefaultAsync(s => s.MaSP.Trim() == maSP.Trim());

            if (sp == null) return NotFound();

            var cart = GetCart();
            var existing = cart.FirstOrDefault(c => c.MaSP.Trim() == sp.MaSP.Trim());
            int qtyToAdd = Math.Clamp(soLuong, 1, 99);

            if (existing != null)
            {
                existing.SoLuong = Math.Min(255, existing.SoLuong + qtyToAdd);
            }
            else
            {
                cart.Add(new CartItem
                {
                    MaSP = sp.MaSP.Trim(),
                    TenSP = sp.TenSP,
                    AnhSP = sp.AnhSP,
                    DonGia = sp.DonGia,
                    DonViTinh = sp.DonViTinh?.TenDVT ?? "Chiếc",
                    SoLuong = qtyToAdd
                });
            }

            SaveCart(cart);

            if (muaNgay)
            {
                if (PermissionHelper.IsStaff(HttpContext.Session))
                {
                    TempData["AddCartError"] = "Tài khoản nhân viên chỉ được phép thêm vào giỏ hàng, không thể đặt mua trực tiếp!";
                    return RedirectToAction("Details", "SanPhams", new { id = sp.MaSP.Trim() });
                }

                var tenDN = HttpContext.Session.GetString("TenDN");
                if (string.IsNullOrEmpty(tenDN))
                {
                    return RedirectToAction("Login", "Account", new { returnUrl = "cart" });
                }
                return RedirectToAction("Cart");
            }

            TempData["AddCartSuccess"] = $"Đã thêm \"{sp.TenSP}\" vào giỏ hàng!";
            return RedirectToAction("Details", "SanPhams", new { id = sp.MaSP.Trim() });
        }

        // GET: /Home/Cart (Xem giỏ hàng không cần đăng nhập)
        public async Task<IActionResult> Cart()
        {
            var cart = GetCart();
            var tenDN = HttpContext.Session.GetString("TenDN");

            if (!string.IsNullOrEmpty(tenDN))
            {
                var kh = await _context.KhachHang
                    .FirstOrDefaultAsync(k => k.TenDN.Trim().ToLower() == tenDN.Trim().ToLower());

                ViewBag.HoTenNhan = kh != null ? $"{kh.HoKH} {kh.TenKH}".Trim() : (HttpContext.Session.GetString("HoTen") ?? tenDN);
                ViewBag.DienThoaiNhan = kh?.DienThoai ?? "";
                ViewBag.DiaChiNhan = (kh != null && kh.DiaChi != "Chưa cập nhật") ? kh.DiaChi : "";
                ViewBag.MaXPMacDinh = kh?.MaXP ?? "";
            }

            ViewBag.DanhSachXaPhuong = await _context.Set<XaPhuong>()
                .OrderByDescending(x => x.MaXP.StartsWith("KH"))
                .ThenBy(x => x.MaXP)
                .ToListAsync();

            return View(cart);
        }

        // POST: /Home/UpdateCartQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateCartQuantity(string maSP, int delta)
        {
            if (string.IsNullOrWhiteSpace(maSP)) return RedirectToAction("Cart");

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.MaSP.Trim() == maSP.Trim());
            if (item != null)
            {
                item.SoLuong += delta;
                if (item.SoLuong <= 0)
                    cart.Remove(item);
                else if (item.SoLuong > 255)
                    item.SoLuong = 255;

                SaveCart(cart);
            }
            return RedirectToAction("Cart");
        }

        // POST: /Home/RemoveFromCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveFromCart(string maSP)
        {
            if (string.IsNullOrWhiteSpace(maSP)) return RedirectToAction("Cart");

            var cart = GetCart();
            cart.RemoveAll(c => c.MaSP.Trim() == maSP.Trim());
            SaveCart(cart);
            return RedirectToAction("Cart");
        }

        // POST: /Home/Checkout (Mua hàng mới yêu cầu đăng nhập)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(List<string> selectedMaSPs, string hoTenNhan, string dienThoaiNhan, string dcgh, string maXP)
        {
            var tenDN = HttpContext.Session.GetString("TenDN");
            if (string.IsNullOrEmpty(tenDN))
            {
                return RedirectToAction("Login", "Account", new { returnUrl = "cart" });
            }
            if (PermissionHelper.IsStaff(HttpContext.Session))
            {
                TempData["CartError"] = "Tài khoản nhân viên không được phép mua hàng. Vui lòng đăng xuất và đăng nhập bằng tài khoản Khách hàng!";
                return RedirectToAction("Cart");
            }

            var cart = GetCart();
            if (selectedMaSPs == null || selectedMaSPs.Count == 0)
            {
                TempData["CartError"] = "Vui lòng tích chọn ít nhất 1 sản phẩm để mua hàng!";
                return RedirectToAction("Cart");
            }

            var itemsToBuy = cart.Where(c => selectedMaSPs.Contains(c.MaSP)).ToList();
            if (itemsToBuy.Count == 0)
            {
                TempData["CartError"] = "Không tìm thấy sản phẩm đã chọn trong giỏ hàng!";
                return RedirectToAction("Cart");
            }

            if (string.IsNullOrWhiteSpace(dcgh))
            {
                TempData["CartError"] = "Vui lòng nhập địa chỉ giao hàng!";
                return RedirectToAction("Cart");
            }

            // Lấy đúng MaKH từ bảng KhachHang
            short maKH = 0;
            var kh = await _context.KhachHang
                .FirstOrDefaultAsync(k => k.TenDN.Trim().ToLower() == tenDN.Trim().ToLower());

            if (kh != null)
            {
                maKH = kh.MaKH;
            }
            else
            {
                maKH = await _context.KhachHang.Select(k => k.MaKH).FirstOrDefaultAsync();
            }

            // Lấy đúng chuỗi MaXP nguyên bản từ bảng XaPhuong để khớp khóa ngoại
            string validMaXP = "";
            if (!string.IsNullOrWhiteSpace(maXP))
            {
                var xpObj = await _context.Set<XaPhuong>().FirstOrDefaultAsync(x => x.MaXP.Trim() == maXP.Trim());
                validMaXP = xpObj?.MaXP ?? maXP;
            }
            if (string.IsNullOrEmpty(validMaXP))
            {
                validMaXP = kh?.MaXP ?? await _context.Set<XaPhuong>().Select(x => x.MaXP).FirstOrDefaultAsync() ?? "00001";
            }

            var validMaNV = await _context.NhanVien.Select(n => n.MaNV).FirstOrDefaultAsync();

            // Sinh mã đơn 6 ký tự (ví dụ DH4821) để vừa khít cột CHAR(6) / VARCHAR(6) trong SQL Server
            string maDBH = "DH" + Random.Shared.Next(1000, 9999);
            while (await _context.DonBH.AnyAsync(d => d.MaDBH.Trim() == maDBH))
            {
                maDBH = "DH" + Random.Shared.Next(1000, 9999);
            }

            // Giữ DCGH gọn trong giới hạn độ dài cột SQL Server
            string rawDiaChi = $"{dcgh.Trim()} ({hoTenNhan?.Trim()} - {dienThoaiNhan?.Trim()})";
            if (rawDiaChi.Length > 80) rawDiaChi = rawDiaChi.Substring(0, 80);

            try
            {
                var donBH = new DonBH
                {
                    MaDBH = maDBH,
                    NgayDat = DateTime.Now,
                    NgayGiao = null, // Chưa có ngày giao, chờ nhân viên nhập
                    DCGH = rawDiaChi,
                    MaXP = validMaXP,
                    MaNV = validMaNV,
                    MaKH = maKH
                };

                _context.DonBH.Add(donBH);
                await _context.SaveChangesAsync();
                OrderMetaHelper.SaveDonBHStatus(maDBH, "Đang xử lý");

                foreach (var item in itemsToBuy)
                {
                    var spDb = await _context.SanPhams.FirstOrDefaultAsync(s => s.MaSP.Trim() == item.MaSP.Trim());
                    var ctbh = new CTBH
                    {
                        MaDBH = maDBH,
                        MaSP = spDb?.MaSP ?? item.MaSP,
                        SLB = Convert.ToByte(Math.Clamp(item.SoLuong, 1, 255)),
                        DGB = item.DonGia
                    };
                    _context.Set<CTBH>().Add(ctbh);
                }

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                var innerMsg = ex.InnerException?.Message ?? ex.Message;
                TempData["CartError"] = "Không thể lưu đơn hàng xuống CSDL: " + innerMsg;
                return RedirectToAction("Cart");
            }

            cart.RemoveAll(c => selectedMaSPs.Contains(c.MaSP));
            SaveCart(cart);

            return RedirectToAction("OrderSuccess", new { id = maDBH });
        }

        // GET: /Home/OrderSuccess/DH1234
        public async Task<IActionResult> OrderSuccess(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return RedirectToAction("Index");

            var don = await _context.DonBH
                .Include(d => d.KhachHang)
                .FirstOrDefaultAsync(d => d.MaDBH.Trim() == id.Trim());

            if (don == null) return RedirectToAction("Index");

            var chiTiet = await _context.Set<CTBH>()
                .Include(c => c.SanPham)
                .Where(c => c.MaDBH.Trim() == id.Trim())
                .ToListAsync();

            ViewBag.ChiTietDon = chiTiet;
            return View(don);
        }

        // GET: /Home/MyOrders (Xem lịch sử đơn hàng đã mua của Khách hàng đã đăng nhập)
        public async Task<IActionResult> MyOrders()
        {
            var tenDN = HttpContext.Session.GetString("TenDN");
            var quyen = HttpContext.Session.GetString("TenQuyen");

            if (string.IsNullOrEmpty(tenDN) || quyen != "Khách hàng")
            {
                return RedirectToAction("Login", "Account");
            }

            var kh = await _context.KhachHang
                .FirstOrDefaultAsync(k => k.TenDN.Trim().ToLower() == tenDN.Trim().ToLower());

            if (kh == null)
            {
                return RedirectToAction("Index");
            }

            var danhSachDon = await _context.DonBH
                .Where(d => d.MaKH == kh.MaKH)
                .OrderByDescending(d => d.NgayDat)
                .ToListAsync();

            var dsMaDon = danhSachDon.Select(d => d.MaDBH.Trim()).ToList();

            var tatCaChiTiet = await _context.Set<CTBH>()
                .Include(c => c.SanPham)
                .Where(c => dsMaDon.Contains(c.MaDBH.Trim()))
                .ToListAsync();

            ViewBag.ChiTietTheoDon = tatCaChiTiet;
            ViewBag.TenKhachHang = $"{kh.HoKH} {kh.TenKH}".Trim();

            return View(danhSachDon);
        }

        // POST: /Home/CancelOrderByCustomer (Khách hủy đơn kèm lý do tự nhập)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelOrderByCustomer(string maDBH, string? lyDoHuy)
        {
            var tenDN = HttpContext.Session.GetString("TenDN");
            var quyen = HttpContext.Session.GetString("TenQuyen");

            if (string.IsNullOrEmpty(tenDN) || quyen != "Khách hàng")
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(lyDoHuy))
            {
                TempData["OrderErr"] = "Vui lòng nhập lý do hủy đơn hàng!";
                return RedirectToAction("MyOrders");
            }

            var kh = await _context.KhachHang
                .FirstOrDefaultAsync(k => k.TenDN.Trim().ToLower() == tenDN.Trim().ToLower());
            if (kh == null) return RedirectToAction("MyOrders");

            var don = await _context.DonBH
                .FirstOrDefaultAsync(d => d.MaDBH.Trim() == maDBH.Trim() && d.MaKH == kh.MaKH);
            if (don == null) return RedirectToAction("MyOrders");

            var meta = OrderMetaHelper.GetDonBH(don.MaDBH, don.NgayGiao);
            var trangThai = meta.TrangThai.Trim();

            if (trangThai != "Đang vận chuyển" && trangThai != "Đã giao" && trangThai != "Đã hủy")
            {
                OrderMetaHelper.SaveDonBHStatus(don.MaDBH, "Đã hủy", lyDoHuy.Trim());
                TempData["OrderMsg"] = $"Đã hủy đơn hàng {don.MaDBH.Trim()} thành công.";
            }
            else
            {
                TempData["OrderErr"] = "Đơn hàng đã ở trạng thái đang vận chuyển hoặc hoàn tất nên không thể hủy.";
            }

            return RedirectToAction("MyOrders");
        }

        public IActionResult Privacy()
        {
            return View();
        }
    }
}