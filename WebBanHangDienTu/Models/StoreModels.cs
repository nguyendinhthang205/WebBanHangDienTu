using System;
using System.Collections.Generic;

namespace WebBanHangDienTu.Models
{
    public class DanhMucModel
    {
        public string MaDM { get; set; } = string.Empty;
        public string TenDM { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public string Icon { get; set; } = "box";
    }

    public class DanhGiaModel
    {
        public string NguoiDanhGia { get; set; } = string.Empty;
        public int Sao { get; set; } = 5;
        public string Ngay { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
        public string NoiDung { get; set; } = string.Empty;
    }

    public class SanPhamModel
    {
        public string MaSP { get; set; } = string.Empty;
        public string TenSP { get; set; } = string.Empty;
        public string MaDM { get; set; } = string.Empty;
        public string TenDM { get; set; } = string.Empty;
        public string HangSX { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
        public decimal GiaGoc { get; set; }
        public int SoLuongTon { get; set; }
        public int BaoHanhThang { get; set; } = 12;
        public string ThongSoKyThuat { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public string HinhAnh { get; set; } = "/images/products/sp01.png";
        public bool NoiBat { get; set; }
        public List<DanhGiaModel> DanhGias { get; set; } = new List<DanhGiaModel>();

        public int PhanTramGiam => GiaGoc > DonGia && GiaGoc > 0
            ? (int)Math.Round((GiaGoc - DonGia) * 100m / GiaGoc)
            : 0;

        public double DiemTrungBinh
        {
            get
            {
                if (DanhGias == null || DanhGias.Count == 0) return 5.0;
                double sum = 0;
                foreach (var dg in DanhGias) sum += dg.Sao;
                return Math.Round(sum / DanhGias.Count, 1);
            }
        }
    }

    public class NhanVienModel
    {
        public string MaNV { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string GioiTinh { get; set; } = "Nam";
        public string NgaySinh { get; set; } = "1998-01-01";
        public string SoDT { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string ChucVu { get; set; } = string.Empty;
        public decimal LuongCoBan { get; set; }
        public string NgayVaoLam { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    }

    public class KhachHangModel
    {
        public string MaKH { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string SoDT { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string HangThanhVien { get; set; } = "Thường";
        public string NgayDangKy { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
    }

    public class TaiKhoanModel
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
        public string HoTenHienThi { get; set; } = string.Empty;
        public string VaiTro { get; set; } = "NhanVien";
        public string MaLienKet { get; set; } = string.Empty;
        public bool TrangThai { get; set; }
    }

    public class HoaDonModel
    {
        public string MaHD { get; set; } = string.Empty;
        public string NgayLap { get; set; } = DateTime.Today.ToString("yyyy-MM-dd");
        public string MaKH { get; set; } = string.Empty;
        public string MaNV { get; set; } = string.Empty;
        public string PhuongThucTT { get; set; } = "Chuyển khoản";
        public string TrangThai { get; set; } = "Chờ xác nhận";
        public decimal TongTien { get; set; }
        public string DiaChiGiao { get; set; } = string.Empty;
        public string GhiChu { get; set; } = string.Empty;
    }

    public class CTHoaDonModel
    {
        public string MaHD { get; set; } = string.Empty;
        public string MaSP { get; set; } = string.Empty;
        public int SoLuong { get; set; } = 1;
        public decimal DonGiaBan { get; set; }
        public decimal ThanhTien { get; set; }
    }

    public class TinTucRssModel
    {
        public string MaTin { get; set; } = string.Empty;
        public string Loai { get; set; } = string.Empty;
        public string TieuDe { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public string DuongDan { get; set; } = string.Empty;
        public string NgayDang { get; set; } = string.Empty;
        public string TacGia { get; set; } = string.Empty;
    }

    public class CartItemModel
    {
        public string MaSP { get; set; } = string.Empty;
        public string TenSP { get; set; } = string.Empty;
        public string HinhAnh { get; set; } = string.Empty;
        public decimal DonGia { get; set; }
        public int SoLuong { get; set; } = 1;
        public int TonKho { get; set; }
        public decimal ThanhTien => DonGia * SoLuong;
    }
}
