using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class TraCuuDonHangController : Controller
    {
        private readonly HoaDonLinqService _hoaDonService;
        private readonly DanhMucXmlService _danhMucService;

        public TraCuuDonHangController(HoaDonLinqService hoaDonService, DanhMucXmlService danhMucService)
        {
            _hoaDonService = hoaDonService;
            _danhMucService = danhMucService;
        }

        [HttpGet]
        [Route("TraCuuDonHang")]
        public IActionResult Index(string maHD = "", string soDT = "")
        {
            var vm = new OrderLookupViewModel
            {
                MaHD = (maHD ?? string.Empty).Trim(),
                SoDT = (soDT ?? string.Empty).Trim(),
                Searched = !string.IsNullOrWhiteSpace(maHD) || !string.IsNullOrWhiteSpace(soDT)
            };

            if (!vm.Searched)
                return View(vm);

            if (string.IsNullOrWhiteSpace(vm.MaHD) || string.IsNullOrWhiteSpace(vm.SoDT))
            {
                vm.ErrorMessage = "Vui lòng nhập đầy đủ cả Mã đơn hàng (vd: HD001) và Số điện thoại đặt hàng để tra cứu bảo mật.";
                return View(vm);
            }

            var joined = _hoaDonService.BuildAnalyticsViewModel().DanhSachHoaDon
                .FirstOrDefault(h => string.Equals(h.MaHD, vm.MaHD, StringComparison.OrdinalIgnoreCase));

            if (joined == null)
            {
                vm.ErrorMessage = $"Không tìm thấy đơn hàng có mã '{vm.MaHD}'.";
                return View(vm);
            }

            var kh = _danhMucService.GetAllKhachHang()
                .FirstOrDefault(c => string.Equals(c.MaKH, joined.MaKH, StringComparison.OrdinalIgnoreCase));

            string normInputPhone = new string(vm.SoDT.Where(char.IsDigit).ToArray());
            string normCustomerPhone = new string((kh?.SoDT ?? string.Empty).Where(char.IsDigit).ToArray());

            if (string.IsNullOrEmpty(normCustomerPhone) || !string.Equals(normInputPhone, normCustomerPhone, StringComparison.Ordinal))
            {
                vm.ErrorMessage = "Số điện thoại đối chiếu không khớp với thông tin đơn hàng.";
                return View(vm);
            }

            vm.Order = joined;
            return View(vm);
        }
    }
}
