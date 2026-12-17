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
        private readonly XmlStore _store;

        public AdminController(
            SanPhamXmlService sanPhamService,
            DanhMucXmlService danhMucService,
            HoaDonLinqService hoaDonService,
            SqlXmlService sqlXmlService,
            XmlStore store)
        {
            _sanPhamService = sanPhamService;
            _danhMucService = danhMucService;
            _hoaDonService = hoaDonService;
            _sqlXmlService = sqlXmlService;
            _store = store;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var products = _sanPhamService.GetAll();
            var cats = _danhMucService.GetAllDanhMuc();
            var staffs = _danhMucService.GetAllNhanVien();
            var customers = _danhMucService.GetAllKhachHang();
            var analytics = _hoaDonService.BuildAnalyticsViewModel();
            var (connected, info, _) = _sqlXmlService.GetSyncOverview();

            var vm = new AdminDashboardViewModel
            {
                TongSanPham = products.Count,
                TongDanhMuc = cats.Count,
                TongNhanVien = staffs.Count,
                TongKhachHang = customers.Count,
                TongHoaDon = analytics.DanhSachHoaDon.Count,
                TongDoanhThu = analytics.TongDoanhThu,
                TongTonKho = products.Sum(p => p.SoLuongTon),
                SqlConnected = connected,
                SqlStatusMessage = info,
                HoaDonMoiNhat = analytics.DanhSachHoaDon.Take(6).ToList(),
                SanPhamSapHet = products.OrderBy(p => p.SoLuongTon).Take(5).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult ResetSeed()
        {
            int restored = _store.ResetFromSeed();
            TempData["Success"] = $"Đã khôi phục thành công {restored} tệp XML gốc từ thư mục Seed/ vào App_Data/xml/.";
            return RedirectToAction(nameof(Index));
        }
    }
}
