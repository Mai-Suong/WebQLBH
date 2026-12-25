using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata.Ecma335;
using WebQLBH.Models;

namespace WebQLBH.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> opts) : base(opts) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<PhanQuyen>().HasKey(p => new { p.MaQuyen, p.MaNV });
            modelBuilder.Entity<CTMH>().HasKey(c => new { c.MaDMH, c.MaSP });
            modelBuilder.Entity<CTBH>().HasKey(c => new { c.MaDBH, c.MaSP });
        }
        public DbSet<DonBH> DonBH { get; set; }
        public DbSet<CTBH> CTBH { get; set; }
        public DbSet<CTMH> CTMH { get; set; }
        public DbSet<KhachHang> KhachHang { get; set; }
        public DbSet<Quyen> Quyen { get; set; }
        public DbSet<PhanQuyen> PhanQuyen { get; set; }
        public DbSet<NhaCC> NhaCC { get; set; }
        public DbSet<DonMH> DonMH { get; set; }
        public DbSet<WebQLBH.Models.NhanVien> NhanVien { get; set; }
        public DbSet<WebQLBH.Models.PhongBan> PhongBan { get; set; }
        public DbSet<WebQLBH.Models.XaPhuong> XaPhuong { get; set; }
        public DbSet<WebQLBH.Models.Tinh> Tinh { get; set; }

        public DbSet<NhomSP> NhomSPs { get; set; }
        public List<NhomSP> NhomSP_DS()
        {
            return NhomSPs.FromSqlRaw("EXEC NhomSP_DS").ToList();
        }
        public DbSet<LoaiSP> LoaiSPs { get; set; }

        // SanPham
        public DbSet<SanPham> SanPhams { get; set; }

        // 1. Lấy danh sách Sản phẩm (kèm thông tin Loại SP và Đơn vị tính)
        public List<SanPham> SanPham_DS()
        {
            var ds = SanPhams.FromSqlRaw("EXEC SanPham_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.LoaiSP).Load();
                Entry(item).Reference(x => x.DonViTinh).Load();
            }
            return ds;
        }

        // 2. Lấy chi tiết 1 Sản phẩm theo MaSP (kiểu string)
        public SanPham? SanPham_CT(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            return SanPhams
                .Include(x => x.LoaiSP)
                .Include(x => x.DonViTinh)
                .FirstOrDefault(x => x.MaSP.Trim() == id.Trim());
        }

        // 3. Thêm mới Sản phẩm
        public void SanPham_Them(SanPham item)
        {
            Database.ExecuteSqlRaw(
                "EXEC SanPham_Them @TenSP = {0}, @DonGia = {1}, @AnhSP = {2}, @MoTaTT = {3}, @ThongTinCT = {4}, @MaLSP = {5}, @MaDVT = {6}",
                item.TenSP, item.DonGia, item.AnhSP ?? "", item.MoTaTT ?? "", item.ThongTinCT ?? "", item.MaLSP, item.MaDVT
            );
        }

        // 4. Sửa Sản phẩm
        public void SanPham_Sua(SanPham item)
        {
            Database.ExecuteSqlRaw(
                "EXEC SanPham_Sua @MaSP = {0}, @TenSP = {1}, @DonGia = {2}, @AnhSP = {3}, @MoTaTT = {4}, @ThongTinCT = {5}, @MaLSP = {6}, @MaDVT = {7}",
                item.MaSP, item.TenSP, item.DonGia, item.AnhSP ?? "", item.MoTaTT ?? "", item.ThongTinCT ?? "", item.MaLSP, item.MaDVT
            );
        }

        // 5. Xóa Sản phẩm
        public void SanPham_Xoa(string id)
        {
            Database.ExecuteSqlRaw("EXEC SanPham_Xoa @MaSP = {0}", id);
        }

        //NhomSP

        // 2. Lấy chi tiết 1 NhomSP theo MaNSP
        public NhomSP NhomSP_CT(byte id)
        {
            var p = new[]
            {
        new Microsoft.Data.SqlClient.SqlParameter("@MaNSP", id)
    };
            return NhomSPs.FromSqlRaw("EXEC NhomSP_CT @MaNSP", p).ToList().FirstOrDefault();
        }

        // 3. Thêm NhomSP
        public void NhomSP_Them(NhomSP item)
        {
            Database.ExecuteSqlRaw("EXEC NhomSP_Them @TenNSP = {0}", item.TenNSP);
        }

        // 4. Sửa NhomSP
        public void NhomSP_Sua(NhomSP item)
        {
            Database.ExecuteSqlRaw("EXEC NhomSP_Sua @MaNSP = {0}, @TenNSP = {1}", item.MaNSP, item.TenNSP);
        }

        // 5. Xóa NhomSP
        public void NhomSP_Xoa(byte id)
        {
            Database.ExecuteSqlRaw("EXEC NhomSP_Xoa @MaNSP = {0}", id);
        }

        //LoaiSP

        public List<LoaiSP> LoaiSP_DS()
        {
            var dsLoaiSP = LoaiSPs.FromSqlRaw("EXEC LoaiSP_DS").ToList();

            foreach (var item in dsLoaiSP)
            {
                Entry(item).Reference(x => x.NhomSP).Load();
            }

            return dsLoaiSP;
        }
        public LoaiSP LoaiSP_CT(short MaLSP)
        {
            var p = new[]
            {
                new Microsoft.Data.SqlClient.SqlParameter("@MaLSP", MaLSP)
            };
            var loaiSP = LoaiSPs.FromSqlRaw("EXEC LoaiSP_CT @MaLSP", p).ToList().FirstOrDefault();
            if (loaiSP != null)
            {
                loaiSP.NhomSP = NhomSP_CT(loaiSP.MaNSP);
            }
            return loaiSP;
        }
        // Thêm
        public void LoaiSP_Them(LoaiSP item)
        {
            Database.ExecuteSqlRaw("EXEC LoaiSP_Them @TenLSP = {0}, @MaNSP = {1}", item.TenLSP, item.MaNSP);
        }

        // Sửa
        public void LoaiSP_Sua(LoaiSP item)
        {
            Database.ExecuteSqlRaw("EXEC LoaiSP_Sua @MaLSP = {0}, @TenLSP = {1}, @MaNSP = {2}", item.MaLSP, item.TenLSP, item.MaNSP);
        }

        // Xóa
        public void LoaiSP_Xoa(short id)
        {
            Database.ExecuteSqlRaw("EXEC LoaiSP_Xoa @MaLSP = {0}", id);
        }

        public DbSet<DonViTinh> DonViTinhs { get; set; }

        //Lấy danh sách đơn vị tính
        public List<DonViTinh> DonViTinh_DS()
        {
            return DonViTinhs.FromSqlRaw("EXEC DonViTinh_DS").ToList();
        }
        // 2. Lấy chi tiết 1 Đơn vị tính theo MaDVT
        public DonViTinh? DonViTinh_CT(object id)
        {
            return DonViTinhs.FromSqlRaw("EXEC DonViTinh_CT @MaDVT = {0}", id).AsEnumerable().FirstOrDefault();
        }

        // 3. Thêm mới Đơn vị tính
        public int DonViTinh_Them(DonViTinh dvt)
        {
            return Database.ExecuteSqlRaw("EXEC DonViTinh_Them @MaDVT = {0}, @TenDVT = {1}", dvt.MaDVT, dvt.TenDVT);
        }

        // 4. Sửa Đơn vị tính
        public int DonViTinh_Sua(DonViTinh dvt)
        {
            return Database.ExecuteSqlRaw("EXEC DonViTinh_Sua @MaDVT = {0}, @TenDVT = {1}", dvt.MaDVT, dvt.TenDVT);
        }

        // 5. Xóa Đơn vị tính
        public int DonViTinh_Xoa(object id)
        {
            return Database.ExecuteSqlRaw("EXEC DonViTinh_Xoa @MaDVT = {0}", id);
        }

        //TINH (5 CHỨC NĂNG)
        public List<Tinh> Tinh_DS()
        {
            return Tinh.FromSqlRaw("EXEC Tinh_DS").ToList();
        }

        public Tinh? Tinh_CT(string id)
        {
            return Tinh.FromSqlRaw("EXEC Tinh_CT @MaTinh = {0}", id).AsEnumerable().FirstOrDefault();
        }

        public void Tinh_Them(Tinh item)
        {
            Database.ExecuteSqlRaw("EXEC Tinh_Them @MaTinh = {0}, @TenTinh = {1}", item.MaTinh, item.TenTinh);
        }

        public void Tinh_Sua(Tinh item)
        {
            Database.ExecuteSqlRaw("EXEC Tinh_Sua @MaTinh = {0}, @TenTinh = {1}", item.MaTinh, item.TenTinh);
        }

        public void Tinh_Xoa(string id)
        {
            Database.ExecuteSqlRaw("EXEC Tinh_Xoa @MaTinh = {0}", id);
        }

        //XA PHUONG (5 CHỨC NĂNG)
        public List<XaPhuong> XaPhuong_DS()
        {
            var ds = XaPhuong.FromSqlRaw("EXEC XaPhuong_DS").ToList();
            foreach (var item in ds)
            {
                if (item.MaTinh != null)
                {
                    Entry(item).Reference(x => x.Tinh).Load();
                }
            }
            return ds;
        }

        public XaPhuong? XaPhuong_CT(string id)
        {
            var xp = XaPhuong.FromSqlRaw("EXEC XaPhuong_CT @MaXP = {0}", id).AsEnumerable().FirstOrDefault();
            if (xp != null && xp.MaTinh != null)
            {
                Entry(xp).Reference(x => x.Tinh).Load();
            }
            return xp;
        }

        public void XaPhuong_Them(XaPhuong item)
        {
            Database.ExecuteSqlRaw(
                "EXEC XaPhuong_Them @MaXP = {0}, @TenXP = {1}, @MaTinh = {2}",
                item.MaXP, item.TenXP, (object?)item.MaTinh ?? DBNull.Value
            );
        }

        public void XaPhuong_Sua(XaPhuong item)
        {
            Database.ExecuteSqlRaw(
                "EXEC XaPhuong_Sua @MaXP = {0}, @TenXP = {1}, @MaTinh = {2}",
                item.MaXP, item.TenXP, (object?)item.MaTinh ?? DBNull.Value
            );
        }

        public void XaPhuong_Xoa(string id)
        {
            Database.ExecuteSqlRaw("EXEC XaPhuong_Xoa @MaXP = {0}", id);
        }

        // PHONG BAN (5 CHỨC NĂNG)
        public List<PhongBan> PhongBan_DS()
        {
            return PhongBan.FromSqlRaw("EXEC PhongBan_DS").ToList();
        }

        public PhongBan? PhongBan_CT(byte id)
        {
            return PhongBan.FromSqlRaw("EXEC PhongBan_CT @MaPB = {0}", id).AsEnumerable().FirstOrDefault();
        }

        public void PhongBan_Them(PhongBan item)
        {
            Database.ExecuteSqlRaw("EXEC PhongBan_Them @MaPB = {0}, @TenPB = {1}", item.MaPB, item.TenPB);
        }

        public void PhongBan_Sua(PhongBan item)
        {
            Database.ExecuteSqlRaw("EXEC PhongBan_Sua @MaPB = {0}, @TenPB = {1}", item.MaPB, item.TenPB);
        }

        public void PhongBan_Xoa(byte id)
        {
            Database.ExecuteSqlRaw("EXEC PhongBan_Xoa @MaPB = {0}", id);
        }

        // NHAN VIEN (5 CHỨC NĂNG)
        public List<NhanVien> NhanVien_DS()
        {
            var ds = NhanVien.FromSqlRaw("EXEC NhanVien_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.PhongBan).Load();
            }
            return ds;
        }

        public NhanVien? NhanVien_CT(byte id)
        {
            var nv = NhanVien.FromSqlRaw("EXEC NhanVien_CT @MaNV = {0}", id).AsEnumerable().FirstOrDefault();
            if (nv != null)
            {
                Entry(nv).Reference(x => x.PhongBan).Load();
            }
            return nv;
        }

        public void NhanVien_Them(NhanVien item, string matKhau)
        {
            Database.ExecuteSqlRaw(
                "EXEC NhanVien_Them @MaNV = {0}, @HoNV = {1}, @TenNV = {2}, @DienThoai = {3}, @Email = {4}, @TenDN = {5}, @MatKhau = {6}, @AnhNV = {7}, @MaPB = {8}",
                item.MaNV, item.HoNV, item.TenNV, item.DienThoai, item.Email, item.TenDN, matKhau, (object?)item.AnhNV ?? DBNull.Value, item.MaPB
            );
        }

        public void NhanVien_Sua(NhanVien item, string matKhau)
        {
            Database.ExecuteSqlRaw(
                "EXEC NhanVien_Sua @MaNV = {0}, @HoNV = {1}, @TenNV = {2}, @DienThoai = {3}, @Email = {4}, @TenDN = {5}, @MatKhau = {6}, @AnhNV = {7}, @MaPB = {8}",
                item.MaNV, item.HoNV, item.TenNV, item.DienThoai, item.Email, item.TenDN, matKhau, (object?)item.AnhNV ?? DBNull.Value, item.MaPB
            );
        }

        public void NhanVien_Xoa(byte id)
        {
            Database.ExecuteSqlRaw("EXEC NhanVien_Xoa @MaNV = {0}", id);
        }

        //QUYEN (5 CHỨC NĂNG)
        public List<Quyen> Quyen_DS()
        {
            return Quyen.FromSqlRaw("EXEC Quyen_DS").ToList();
        }

        public Quyen? Quyen_CT(byte id)
        {
            return Quyen.FromSqlRaw("EXEC Quyen_CT @MaQuyen = {0}", id).AsEnumerable().FirstOrDefault();
        }

        public void Quyen_Them(Quyen item)
        {
            Database.ExecuteSqlRaw(
                "EXEC Quyen_Them @MaQuyen = {0}, @TenQuyen = {1}, @MoTa = {2}",
                item.MaQuyen, item.TenQuyen, (object?)item.MoTa ?? DBNull.Value
            );
        }

        public void Quyen_Sua(Quyen item)
        {
            Database.ExecuteSqlRaw(
                "EXEC Quyen_Sua @MaQuyen = {0}, @TenQuyen = {1}, @MoTa = {2}",
                item.MaQuyen, item.TenQuyen, (object?)item.MoTa ?? DBNull.Value
            );
        }

        public void Quyen_Xoa(byte id)
        {
            Database.ExecuteSqlRaw("EXEC Quyen_Xoa @MaQuyen = {0}", id);
        }

        //PHAN QUYEN (5 CHỨC NĂNG)
        public List<PhanQuyen> PhanQuyen_DS()
        {
            var ds = PhanQuyen.FromSqlRaw("EXEC PhanQuyen_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.Quyen).Load();
                Entry(item).Reference(x => x.NhanVien).Load();
            }
            return ds;
        }

        public PhanQuyen? PhanQuyen_CT(byte maQuyen, byte maNV)
        {
            var pq = PhanQuyen.FromSqlRaw("EXEC PhanQuyen_CT @MaQuyen = {0}, @MaNV = {1}", maQuyen, maNV)
                .AsEnumerable().FirstOrDefault();
            if (pq != null)
            {
                Entry(pq).Reference(x => x.Quyen).Load();
                Entry(pq).Reference(x => x.NhanVien).Load();
            }
            return pq;
        }

        public void PhanQuyen_Them(PhanQuyen item)
        {
            Database.ExecuteSqlRaw("EXEC PhanQuyen_Them @MaQuyen = {0}, @MaNV = {1}", item.MaQuyen, item.MaNV);
        }

        public void PhanQuyen_Sua(byte maQuyenCu, byte maNVCu, byte maQuyenMoi, byte maNVMoi)
        {
            Database.ExecuteSqlRaw(
                "EXEC PhanQuyen_Sua @MaQuyenCu = {0}, @MaNVCu = {1}, @MaQuyenMoi = {2}, @MaNVMoi = {3}",
                maQuyenCu, maNVCu, maQuyenMoi, maNVMoi
            );
        }

        public void PhanQuyen_Xoa(byte maQuyen, byte maNV)
        {
            Database.ExecuteSqlRaw("EXEC PhanQuyen_Xoa @MaQuyen = {0}, @MaNV = {1}", maQuyen, maNV);
        }

        //NHA CC (5 CHỨC NĂNG)
        public List<NhaCC> NhaCC_DS()
        {
            var ds = NhaCC.FromSqlRaw("EXEC NhaCC_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.XaPhuong).Load();
            }
            return ds;
        }

        public NhaCC? NhaCC_CT(short id)
        {
            var ncc = NhaCC.FromSqlRaw("EXEC NhaCC_CT @MaNCC = {0}", id).AsEnumerable().FirstOrDefault();
            if (ncc != null)
            {
                Entry(ncc).Reference(x => x.XaPhuong).Load();
            }
            return ncc;
        }

        public void NhaCC_Them(NhaCC item)
        {
            Database.ExecuteSqlRaw(
                "EXEC NhaCC_Them @MaNCC = {0}, @TenNCC = {1}, @DienThoai = {2}, @Email = {3}, @DiaChi = {4}, @MaXP = {5}",
                item.MaNCC, item.TenNCC, (object?)item.DienThoai ?? DBNull.Value, (object?)item.Email ?? DBNull.Value, item.DiaChi, item.MaXP
            );
        }

        public void NhaCC_Sua(NhaCC item)
        {
            Database.ExecuteSqlRaw(
                "EXEC NhaCC_Sua @MaNCC = {0}, @TenNCC = {1}, @DienThoai = {2}, @Email = {3}, @DiaChi = {4}, @MaXP = {5}",
                item.MaNCC, item.TenNCC, (object?)item.DienThoai ?? DBNull.Value, (object?)item.Email ?? DBNull.Value, item.DiaChi, item.MaXP
            );
        }

        public void NhaCC_Xoa(short id)
        {
            Database.ExecuteSqlRaw("EXEC NhaCC_Xoa @MaNCC = {0}", id);
        }

        //DON MH (5 CHỨC NĂNG)
        public List<DonMH> DonMH_DS()
        {
            var ds = DonMH.FromSqlRaw("EXEC DonMH_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.NhanVien).Load();
                Entry(item).Reference(x => x.NhaCC).Load();
            }
            return ds;
        }

        public DonMH? DonMH_CT(string id)
        {
            var dmh = DonMH.FromSqlRaw("EXEC DonMH_CT @MaDMH = {0}", id).AsEnumerable().FirstOrDefault();
            if (dmh != null)
            {
                Entry(dmh).Reference(x => x.NhanVien).Load();
                Entry(dmh).Reference(x => x.NhaCC).Load();
            }
            return dmh;
        }

        public void DonMH_Them(DonMH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC DonMH_Them @MaDMH = {0}, @NgayDat = {1}, @NgayGiao = {2}, @MaNV = {3}, @MaNCC = {4}",
                item.MaDMH, item.NgayDat, (object?)item.NgayGiao ?? DBNull.Value, item.MaNV, item.MaNCC
            );
        }

        public void DonMH_Sua(DonMH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC DonMH_Sua @MaDMH = {0}, @NgayDat = {1}, @NgayGiao = {2}, @MaNV = {3}, @MaNCC = {4}",
                item.MaDMH, item.NgayDat, (object?)item.NgayGiao ?? DBNull.Value, item.MaNV, item.MaNCC
            );
        }

        public void DonMH_Xoa(string id)
        {
            Database.ExecuteSqlRaw("EXEC DonMH_Xoa @MaDMH = {0}", id);
        }

        //CTMH (5 CHỨC NĂNG)
        public List<CTMH> CTMH_DS()
        {
            var ds = CTMH.FromSqlRaw("EXEC CTMH_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.DonMH).Load();
                Entry(item).Reference(x => x.SanPham).Load();
            }
            return ds;
        }

        public CTMH? CTMH_CT(string maDMH, string maSP)
        {
            var ct = CTMH.FromSqlRaw("EXEC CTMH_CT @MaDMH = {0}, @MaSP = {1}", maDMH, maSP)
                .AsEnumerable().FirstOrDefault();
            if (ct != null)
            {
                Entry(ct).Reference(x => x.DonMH).Load();
                Entry(ct).Reference(x => x.SanPham).Load();
            }
            return ct;
        }

        public void CTMH_Them(CTMH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC CTMH_Them @MaDMH = {0}, @MaSP = {1}, @SLM = {2}, @DGM = {3}",
                item.MaDMH, item.MaSP, item.SLM, item.DGM
            );
        }

        public void CTMH_Sua(CTMH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC CTMH_Sua @MaDMH = {0}, @MaSP = {1}, @SLM = {2}, @DGM = {3}",
                item.MaDMH, item.MaSP, item.SLM, item.DGM
            );
        }

        public void CTMH_Xoa(string maDMH, string maSP)
        {
            Database.ExecuteSqlRaw("EXEC CTMH_Xoa @MaDMH = {0}, @MaSP = {1}", maDMH, maSP);
        }

        //KHACH HANG (5 CHỨC NĂNG)
        public List<KhachHang> KhachHang_DS()
        {
            var ds = KhachHang.FromSqlRaw("EXEC KhachHang_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.XaPhuong).Load();
            }
            return ds;
        }

        public KhachHang? KhachHang_CT(short id)
        {
            var kh = KhachHang.FromSqlRaw("EXEC KhachHang_CT @MaKH = {0}", id).AsEnumerable().FirstOrDefault();
            if (kh != null)
            {
                Entry(kh).Reference(x => x.XaPhuong).Load();
            }
            return kh;
        }

        public void KhachHang_Them(KhachHang item, string matKhau)
        {
            Database.ExecuteSqlRaw(
                "EXEC KhachHang_Them @MaKH = {0}, @HoKH = {1}, @TenKH = {2}, @DienThoai = {3}, @Email = {4}, @DiaChi = {5}, @MaXP = {6}, @TenDN = {7}, @MatKhau = {8}",
                item.MaKH, item.HoKH, item.TenKH, (object?)item.DienThoai ?? DBNull.Value, (object?)item.Email ?? DBNull.Value, item.DiaChi, item.MaXP, item.TenDN, matKhau
            );
        }

        public void KhachHang_Sua(KhachHang item, string matKhau)
        {
            Database.ExecuteSqlRaw(
                "EXEC KhachHang_Sua @MaKH = {0}, @HoKH = {1}, @TenKH = {2}, @DienThoai = {3}, @Email = {4}, @DiaChi = {5}, @MaXP = {6}, @TenDN = {7}, @MatKhau = {8}",
                item.MaKH, item.HoKH, item.TenKH, (object?)item.DienThoai ?? DBNull.Value, (object?)item.Email ?? DBNull.Value, item.DiaChi, item.MaXP, item.TenDN, matKhau
            );
        }

        public void KhachHang_Xoa(short id)
        {
            Database.ExecuteSqlRaw("EXEC KhachHang_Xoa @MaKH = {0}", id);
        }

        //DON BH (5 CHỨC NĂNG)
        public List<DonBH> DonBH_DS()
        {
            var ds = DonBH.FromSqlRaw("EXEC DonBH_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.XaPhuong).Load();
                Entry(item).Reference(x => x.NhanVien).Load();
                Entry(item).Reference(x => x.KhachHang).Load();
            }
            return ds;
        }

        public DonBH? DonBH_CT(string id)
        {
            var dbh = DonBH.FromSqlRaw("EXEC DonBH_CT @MaDBH = {0}", id).AsEnumerable().FirstOrDefault();
            if (dbh != null)
            {
                Entry(dbh).Reference(x => x.XaPhuong).Load();
                Entry(dbh).Reference(x => x.NhanVien).Load();
                Entry(dbh).Reference(x => x.KhachHang).Load();
            }
            return dbh;
        }

        public void DonBH_Them(DonBH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC DonBH_Them @MaDBH = {0}, @NgayDat = {1}, @NgayGiao = {2}, @DCGH = {3}, @MaXP = {4}, @MaNV = {5}, @MaKH = {6}",
                item.MaDBH, item.NgayDat, (object?)item.NgayGiao ?? DBNull.Value, item.DCGH, item.MaXP, item.MaNV, item.MaKH
            );
        }

        public void DonBH_Sua(DonBH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC DonBH_Sua @MaDBH = {0}, @NgayDat = {1}, @NgayGiao = {2}, @DCGH = {3}, @MaXP = {4}, @MaNV = {5}, @MaKH = {6}",
                item.MaDBH, item.NgayDat, (object?)item.NgayGiao ?? DBNull.Value, item.DCGH, item.MaXP, item.MaNV, item.MaKH
            );
        }

        public void DonBH_Xoa(string id)
        {
            Database.ExecuteSqlRaw("EXEC DonBH_Xoa @MaDBH = {0}", id);
        }

        //CTBH (5 CHỨC NĂNG)
        public List<CTBH> CTBH_DS()
        {
            var ds = CTBH.FromSqlRaw("EXEC CTBH_DS").ToList();
            foreach (var item in ds)
            {
                Entry(item).Reference(x => x.DonBH).Load();
                Entry(item).Reference(x => x.SanPham).Load();
            }
            return ds;
        }

        public CTBH? CTBH_CT(string maDBH, string maSP)
        {
            var ct = CTBH.FromSqlRaw("EXEC CTBH_CT @MaDBH = {0}, @MaSP = {1}", maDBH, maSP)
                .AsEnumerable().FirstOrDefault();
            if (ct != null)
            {
                Entry(ct).Reference(x => x.DonBH).Load();
                Entry(ct).Reference(x => x.SanPham).Load();
            }
            return ct;
        }

        public void CTBH_Them(CTBH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC CTBH_Them @MaDBH = {0}, @MaSP = {1}, @SLB = {2}, @DGB = {3}",
                item.MaDBH, item.MaSP, item.SLB, item.DGB
            );
        }

        public void CTBH_Sua(CTBH item)
        {
            Database.ExecuteSqlRaw(
                "EXEC CTBH_Sua @MaDBH = {0}, @MaSP = {1}, @SLB = {2}, @DGB = {3}",
                item.MaDBH, item.MaSP, item.SLB, item.DGB
            );
        }

        public void CTBH_Xoa(string maDBH, string maSP)
        {
            Database.ExecuteSqlRaw("EXEC CTBH_Xoa @MaDBH = {0}, @MaSP = {1}", maDBH, maSP);
        }
    }
}
