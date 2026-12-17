using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly AuthXmlService _authService;
        private readonly DanhMucXmlService _danhMucService;
        private readonly HoaDonLinqService _hoaDonService;
        private readonly XsltTransformService _xsltService;

        public TaiKhoanController(
            AuthXmlService authService,
            DanhMucXmlService danhMucService,
            HoaDonLinqService hoaDonService,
            XsltTransformService xsltService)
        {
            _authService = authService;
            _danhMucService = danhMucService;
            _hoaDonService = hoaDonService;
            _xsltService = xsltService;
        }

        [HttpGet]
        public IActionResult DangNhap(string returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> DangNhap(string tenDangNhap, string matKhau, string returnUrl = null)
        {
            var account = _authService.Authenticate(tenDangNhap, matKhau);
            if (account == null)
            {
                ViewBag.Error = "Sai tên đăng nhập, mật khẩu hoặc tài khoản đang bị khóa.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            await SignInAccountAsync(account);

            TempData["Success"] = $"Xin chào {account.HoTenHienThi} ({account.VaiTro})!";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            if (account.VaiTro == "Admin" || account.VaiTro == "NhanVien")
            {
                return RedirectToAction("Index", "Admin");
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult DangKy(string returnUrl = null)
        {
            return View(new RegisterViewModel
            {
                ReturnUrl = returnUrl ?? string.Empty
            });
        }

        [HttpPost]
        public async Task<IActionResult> DangKy(RegisterViewModel model)
        {
            model ??= new RegisterViewModel();
            var (ok, message, account) = _authService.RegisterCustomer(model);
            if (!ok || account == null)
            {
                ViewBag.Error = message;
                model.MatKhau = string.Empty;
                model.XacNhanMatKhau = string.Empty;
                return View(model);
            }

            await SignInAccountAsync(account);
            TempData["Success"] = $"Đăng ký thành công! Chào mừng {account.HoTenHienThi} đến với NovaTech Store.";

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return Redirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        private async Task SignInAccountAsync(TaiKhoanModel account)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, account.TenDangNhap),
                new Claim(ClaimTypes.Role, account.VaiTro),
                new Claim("FullName", account.HoTenHienThi),
                new Claim("LinkedCode", account.MaLienKet ?? string.Empty)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties { IsPersistent = true });
        }

        [HttpPost]
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Đã đăng xuất khỏi hệ thống.";
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public IActionResult DonHangCuaToi()
        {
            string linkedCode = (User.FindFirst("LinkedCode")?.Value ?? string.Empty).Trim();
            var kh = string.IsNullOrWhiteSpace(linkedCode)
                ? null
                : _danhMucService.GetAllKhachHang()
                    .FirstOrDefault(k => string.Equals(k.MaKH, linkedCode, StringComparison.OrdinalIgnoreCase));

            var orders = string.IsNullOrWhiteSpace(linkedCode)
                ? new List<HoaDonJoinedViewModel>()
                : _hoaDonService.BuildAnalyticsViewModel(maKH: linkedCode).DanhSachHoaDon;

            var vm = new CustomerOrdersViewModel
            {
                KhachHang = kh,
                DonHangs = orders
            };
            return View(vm);
        }

        [Authorize]
        [HttpGet]
        public IActionResult InHoaDon(string maHD)
        {
            if (string.IsNullOrWhiteSpace(maHD))
                return NotFound();

            var hd = _hoaDonService.BuildAnalyticsViewModel().DanhSachHoaDon
                .FirstOrDefault(h => string.Equals(h.MaHD, maHD.Trim(), StringComparison.OrdinalIgnoreCase));
            if (hd == null)
                return NotFound();

            bool isStaff = User.IsInRole("Admin") || User.IsInRole("NhanVien");
            string linkedCode = (User.FindFirst("LinkedCode")?.Value ?? string.Empty).Trim();
            if (!isStaff && (string.IsNullOrWhiteSpace(linkedCode) || !string.Equals(hd.MaKH, linkedCode, StringComparison.OrdinalIgnoreCase)))
            {
                return Forbid();
            }

            var kh = _danhMucService.GetAllKhachHang()
                .FirstOrDefault(k => string.Equals(k.MaKH, hd.MaKH, StringComparison.OrdinalIgnoreCase));

            var vm = new CustomerInvoicePrintViewModel
            {
                HoaDon = hd,
                KhachHang = kh,
                XsltItemsHtml = _xsltService.RenderSingleOrderItemsHtml(hd.MaHD),
                BackUrl = Url.Action(nameof(DonHangCuaToi)) ?? "/"
            };
            return View(vm);
        }

        [HttpGet]
        public IActionResult TuChoi()
        {
            return View();
        }
    }
}
