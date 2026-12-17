using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin,NhanVien")]
    public class HoaDonController : Controller
    {
        private readonly HoaDonLinqService _hoaDonService;

        public HoaDonController(HoaDonLinqService hoaDonService)
        {
            _hoaDonService = hoaDonService;
        }

        [HttpGet]
        public IActionResult Index(string trangThai = "", string maKH = "", string tuKhoa = "", string exportedUrl = "")
        {
            var vm = _hoaDonService.BuildAnalyticsViewModel(trangThai, maKH, tuKhoa);
            vm.ExportedHtmlUrl = exportedUrl ?? string.Empty;
            return View(vm);
        }

        [HttpPost]
        public IActionResult TaoMoi(string maKH, string maNV, string phuongThucTT, string diaChiGiao, string ghiChu, string[] maSPs, int[] soLuongs)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Số lượng sản phẩm trong hóa đơn phải là số nguyên dương hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            if (maSPs == null || soLuongs == null || maSPs.Length == 0 || maSPs.Length != soLuongs.Length)
            {
                TempData["Error"] = "Danh sách sản phẩm và số lượng của hóa đơn không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            var items = new List<(string maSP, int soLuong)>();
            for (int i = 0; i < maSPs.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(maSPs[i]))
                {
                    TempData["Error"] = $"Dòng sản phẩm thứ {i + 1} bị trống mã sản phẩm.";
                    return RedirectToAction(nameof(Index));
                }
                if (soLuongs[i] <= 0)
                {
                    TempData["Error"] = $"Số lượng của sản phẩm '{maSPs[i].Trim()}' phải lớn hơn 0.";
                    return RedirectToAction(nameof(Index));
                }
                items.Add((maSPs[i], soLuongs[i]));
            }

            var (ok, message, _, _) = _hoaDonService.CreateOrder(maKH, maNV, phuongThucTT, diaChiGiao, ghiChu, items, "Hoàn thành");
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult CapNhatTrangThai(string maHD, string trangThai)
        {
            var (ok, message) = _hoaDonService.UpdateStatus(maHD, trangThai);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Xoa(string maHD)
        {
            var (ok, message) = _hoaDonService.DeleteOrder(maHD);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult XuatBaoCaoHtml()
        {
            var (fileName, url) = _hoaDonService.ExportXElementHtmlReport();
            TempData["Success"] = $"Đã xuất báo cáo doanh thu → {fileName}.";
            return RedirectToAction(nameof(Index), new { exportedUrl = url });
        }
    }
}
