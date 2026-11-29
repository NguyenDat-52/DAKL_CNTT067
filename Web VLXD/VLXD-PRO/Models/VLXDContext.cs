using System.Data.Entity;

namespace VLXD_PRO.Models
{
    public class VLXDContext : DbContext
    {
        public VLXDContext() : base("name=VLXDContext")
        {
            this.Configuration.LazyLoadingEnabled = true;
        }

        public VLXDContext(string nameOrConnectionString) : base(nameOrConnectionString)
        {
            this.Configuration.LazyLoadingEnabled = true;
        }

        public virtual DbSet<DanhMuc> DanhMucs { get; set; }
        public virtual DbSet<SanPham> SanPhams { get; set; }
        public virtual DbSet<GiaBan> GiaBans { get; set; }
        public virtual DbSet<ChienDichKhuyenMai> ChienDichKhuyenMais { get; set; }
        public virtual DbSet<KhuyenMai> KhuyenMais { get; set; }
        public virtual DbSet<SanPham_KhuyenMai> SanPham_KhuyenMais { get; set; }
        public virtual DbSet<KhachHang> KhachHangs { get; set; }
        public virtual DbSet<NhanVien> NhanViens { get; set; }
        public virtual DbSet<NhaCungCap> NhaCungCaps { get; set; }
        public virtual DbSet<PhieuNhap> PhieuNhaps { get; set; }
        public virtual DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; }
        public virtual DbSet<DonHang> DonHangs { get; set; }
        public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; }
        public virtual DbSet<ThanhToan> ThanhToans { get; set; }
        public virtual DbSet<GiaoHang> GiaoHangs { get; set; }
        public virtual DbSet<DoiTra> DoiTras { get; set; }
        public virtual DbSet<ChiTietDoiTra> ChiTietDoiTras { get; set; }
        public virtual DbSet<DanhGia> DanhGias { get; set; }
        public virtual DbSet<TaiKhoan> TaiKhoans { get; set; }
        public virtual DbSet<NhaCungCap_SanPham> NhaCungCap_SanPhams { get; set; }
        public virtual DbSet<QuyDoiDonVi> QuyDoiDonVis { get; set; }
        public virtual DbSet<PhuongTien> PhuongTiens { get; set; }
        public virtual DbSet<BienTheSanPham> BienTheSanPhams { get; set; }
        public virtual DbSet<BienDongTonKho> BienDongTonKhos { get; set; }
        public virtual DbSet<XacThucOTP> XacThucOTPs { get; set; }
        public virtual DbSet<CauHinhThanhToan> CauHinhThanhToans { get; set; }
        public virtual DbSet<BienBanSuCoNhap> BienBanSuCoNhaps { get; set; }
        public virtual DbSet<CongNoNCC> CongNoNCCs { get; set; }
        public virtual DbSet<QuyCachKyThuat> QuyCachKyThuats { get; set; }
        public virtual DbSet<DonViTinh> DonViTinhs { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
        }
    }
}
