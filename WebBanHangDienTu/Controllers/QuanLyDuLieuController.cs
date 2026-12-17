using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin,NhanVien")]
    public class QuanLyDuLieuController : Controller
    {
        private readonly DanhMucXmlService _danhMucService;
        private readonly AuthXmlService _authService;

        public QuanLyDuLieuController(DanhMucXmlService danhMucService, AuthXmlService authService)
        {
            _danhMucService = danhMucService;
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Index(string tab = "danhmuc")
        {
            string normalizedTab = string.IsNullOrWhiteSpace(tab) ? "danhmuc" : tab.Trim().ToLowerInvariant();
            if ((normalizedTab == "taikhoan" || normalizedTab == "nhanvien") && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (normalizedTab != "danhmuc" && normalizedTab != "nhanvien" && normalizedTab != "khachhang" && normalizedTab != "taikhoan")
            {
                normalizedTab = "danhmuc";
            }

            bool isAdmin = User.IsInRole("Admin");
            var vm = new MasterDataViewModel
            {
                ActiveTab = normalizedTab,
                DanhMucs = _danhMucService.GetAllDanhMuc(),
                NhanViens = isAdmin ? _danhMucService.GetAllNhanVien() : new System.Collections.Generic.List<NhanVienModel>(),
                KhachHangs = _danhMucService.GetAllKhachHang(),
                TaiKhoans = isAdmin ? _authService.GetAll() : new System.Collections.Generic.List<TaiKhoanModel>()
            };
            return View(vm);
        }

        // --- Danh mục ---
        [HttpPost]
        public IActionResult LuuDanhMuc(DanhMucModel model, bool isUpdate)
        {
            var (ok, message) = _danhMucService.SaveDanhMuc(model, isUpdate);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "danhmuc" });
        }

        [HttpPost]
        public IActionResult XoaDanhMuc(string maDM)
        {
            var (ok, message) = _danhMucService.DeleteDanhMuc(maDM);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "danhmuc" });
        }

        // --- Nhân viên (Admin only) ---
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult LuuNhanVien(NhanVienModel model, bool isUpdate)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Dữ liệu nhân viên không hợp lệ (kiểm tra lại Lương cơ bản và các trường số).";
                return RedirectToAction(nameof(Index), new { tab = "nhanvien" });
            }

            var (ok, message) = _danhMucService.SaveNhanVien(model, isUpdate);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "nhanvien" });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult XoaNhanVien(string maNV)
        {
            var (ok, message) = _danhMucService.DeleteNhanVien(maNV);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "nhanvien" });
        }

        // --- Khách hàng ---
        [HttpPost]
        public IActionResult LuuKhachHang(KhachHangModel model, bool isUpdate)
        {
            var (ok, message) = _danhMucService.SaveKhachHang(model, isUpdate);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "khachhang" });
        }

        [HttpPost]
        public IActionResult XoaKhachHang(string maKH)
        {
            var (ok, message) = _danhMucService.DeleteKhachHang(maKH);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "khachhang" });
        }

        // --- Tài khoản (Admin only) ---
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult LuuTaiKhoan(TaiKhoanModel model, bool isUpdate)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Dữ liệu tài khoản không hợp lệ.";
                return RedirectToAction(nameof(Index), new { tab = "taikhoan" });
            }

            var (ok, message) = _authService.SaveAccount(model, isUpdate);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "taikhoan" });
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult XoaTaiKhoan(string tenDangNhap)
        {
            var (ok, message) = _authService.DeleteAccount(tenDangNhap);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index), new { tab = "taikhoan" });
        }
    }
}
