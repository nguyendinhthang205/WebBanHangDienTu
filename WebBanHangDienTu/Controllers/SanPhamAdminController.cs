using System;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin,NhanVien")]
    public class SanPhamAdminController : Controller
    {
        private readonly SanPhamXmlService _sanPhamService;
        private readonly DanhMucXmlService _danhMucService;

        public SanPhamAdminController(SanPhamXmlService sanPhamService, DanhMucXmlService danhMucService)
        {
            _sanPhamService = sanPhamService;
            _danhMucService = danhMucService;
        }

        [HttpGet]
        public IActionResult Index(string tuKhoa = "", string maDM = "", int? idx = null, string chonMa = "", bool themMoi = false)
        {
            var all = _sanPhamService.GetAll();
            var filtered = all.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(maDM))
            {
                filtered = filtered.Where(s => string.Equals(s.MaDM, maDM.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = VietnameseHelper.RemoveDiacritics(tuKhoa.Trim());
                filtered = filtered.Where(s =>
                    VietnameseHelper.RemoveDiacritics(s.MaSP).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.TenSP).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.HangSX).Contains(kw));
            }

            var list = filtered.ToList();
            int currentIdx = 0;
            SanPhamModel selected;
            bool isEditMode = false;

            if (themMoi || list.Count == 0)
            {
                selected = new SanPhamModel
                {
                    MaSP = _sanPhamService.GenerateNextCode(),
                    MaDM = "DM01",
                    BaoHanhThang = 12,
                    SoLuongTon = 10,
                    HinhAnh = "/images/products/sp01.png"
                };
                isEditMode = false;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(chonMa))
                {
                    int found = list.FindIndex(x => string.Equals(x.MaSP, chonMa.Trim(), StringComparison.OrdinalIgnoreCase));
                    currentIdx = found >= 0 ? found : 0;
                }
                else if (idx.HasValue)
                {
                    currentIdx = Math.Max(0, Math.Min(list.Count - 1, idx.Value));
                }

                selected = list[currentIdx];
                isEditMode = true;
            }

            var vm = new ProductCrudViewModel
            {
                DanhSach = list,
                DanhMucs = _danhMucService.GetAllDanhMuc(),
                DangChon = selected,
                CurrentIndex = currentIdx,
                TuKhoa = tuKhoa ?? string.Empty,
                MaDM = maDM ?? string.Empty,
                IsEditMode = isEditMode
            };

            return View(vm);
        }

        [HttpPost]
        public IActionResult Luu(SanPhamModel model, bool isEditMode)
        {
            // Cho phép bỏ trống GiaGoc (mặc định bằng DonGia khi lưu), nhưng từ chối mọi giá trị số sai định dạng
            if (ModelState.TryGetValue(nameof(SanPhamModel.GiaGoc), out var giaGocEntry) &&
                giaGocEntry.Errors.Count > 0 &&
                string.IsNullOrWhiteSpace(giaGocEntry.AttemptedValue))
            {
                ModelState.Remove(nameof(SanPhamModel.GiaGoc));
                if (model != null) model.GiaGoc = 0;
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Dữ liệu số (Đơn giá, Giá gốc, Tồn kho hoặc Bảo hành) không hợp lệ. Vui lòng nhập số nguyên không âm.";
                if (!isEditMode)
                {
                    return RedirectToAction(nameof(Index), new { themMoi = true });
                }
                return RedirectToAction(nameof(Index), new { chonMa = model?.MaSP });
            }

            var (ok, message) = isEditMode
                ? _sanPhamService.Update(model)
                : _sanPhamService.Add(model);

            TempData[ok ? "Success" : "Error"] = message;
            if (!ok && !isEditMode)
            {
                return RedirectToAction(nameof(Index), new { themMoi = true });
            }
            return RedirectToAction(nameof(Index), new { chonMa = model?.MaSP });
        }

        [HttpPost]
        public IActionResult Xoa(string maSP)
        {
            var (ok, message) = _sanPhamService.Delete(maSP);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult SapXepTheoMa()
        {
            int count = _sanPhamService.SortByCode();
            TempData["Success"] = $"Đã sắp xếp lại {count} phần tử <SanPham> trong SanPham.xml theo mã tăng dần (SortByCode bằng XDocument).";
            return RedirectToAction(nameof(Index));
        }
    }
}
