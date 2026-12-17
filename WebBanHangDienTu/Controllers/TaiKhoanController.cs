using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class TaiKhoanController : Controller
    {
        private readonly AuthXmlService _authService;

        public TaiKhoanController(AuthXmlService authService)
        {
            _authService = authService;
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

        [HttpPost]
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Đã đăng xuất khỏi hệ thống.";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult TuChoi()
        {
            return View();
        }
    }
}
