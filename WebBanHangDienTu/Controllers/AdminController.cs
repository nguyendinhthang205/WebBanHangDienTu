using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin,NhanVien")]
    public class AdminController : Controller
    {
        private readonly SanPhamXmlService _sanPhamService;
        private readonly DanhMucXmlService _danhMucService;
        private readonly HoaDonLinqService _hoaDonService;
        private readonly SqlXmlService _sqlXmlService;

        public AdminController(
            SanPhamXmlService sanPhamService,
            DanhMucXmlService danhMucService,
            HoaDonLinqService hoaDonService,
            SqlXmlService sqlXmlService)
        {
            _sanPhamService = sanPhamService;
            _danhMucService = danhMucService;
            _hoaDonService = hoaDonService;
            _sqlXmlService = sqlXmlService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            bool isAdmin = User.IsInRole("Admin");
            var products = _sanPhamService.GetAll();
            var cats = _danhMucService.GetAllDanhMuc();
            var customers = _danhMucService.GetAllKhachHang();
            var analytics = _hoaDonService.BuildAnalyticsViewModel();

            var staffs = isAdmin ? _danhMucService.GetAllNhanVien() : new System.Collections.Generic.List<NhanVienModel>();
            bool connected = false;
            string info = string.Empty;
            if (isAdmin)
            {
                (connected, info, _) = _sqlXmlService.GetSyncOverview();
            }

            var vm = new AdminDashboardViewModel
            {
                TongSanPham = products.Count,
                TongDanhMuc = cats.Count,
                TongNhanVien = staffs.Count,
                TongKhachHang = customers.Count,
                TongHoaDon = analytics.DanhSachHoaDon.Count,
                TongDoanhThu = isAdmin ? analytics.TongDoanhThu : 0,
                TongTonKho = products.Sum(p => p.SoLuongTon),
                SqlConnected = connected,
                SqlStatusMessage = info,
                HoaDonMoiNhat = analytics.DanhSachHoaDon.Take(6).ToList(),
                SanPhamSapHet = products.OrderBy(p => p.SoLuongTon).Take(5).ToList()
            };

            return View(vm);
        }
    }
}
