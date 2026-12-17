using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class HomeController : Controller
    {
        private readonly SanPhamXmlService _sanPhamService;
        private readonly DanhMucXmlService _danhMucService;
        private readonly RssFeedService _rssService;
        private readonly StorefrontMerchandisingService _merchandising;

        public HomeController(
            SanPhamXmlService sanPhamService,
            DanhMucXmlService danhMucService,
            RssFeedService rssService,
            StorefrontMerchandisingService merchandising)
        {
            _sanPhamService = sanPhamService;
            _danhMucService = danhMucService;
            _rssService = rssService;
            _merchandising = merchandising;
        }

        [HttpGet]
        public IActionResult Index(string maDM, string hangSX, string tuKhoa, string khoangGia, string sapXep = "noibat")
        {
            var allProducts = _sanPhamService.GetAll();
            var filtered = allProducts.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(maDM))
            {
                filtered = filtered.Where(s => string.Equals(s.MaDM, maDM.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(hangSX))
            {
                filtered = filtered.Where(s => string.Equals(s.HangSX, hangSX.Trim(), StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = VietnameseHelper.RemoveDiacritics(tuKhoa.Trim());
                filtered = filtered.Where(s =>
                    VietnameseHelper.RemoveDiacritics(s.TenSP).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.HangSX).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.MaSP).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.ThongSoKyThuat).Contains(kw));
            }

            filtered = (khoangGia ?? string.Empty).ToLowerInvariant() switch
            {
                "duoi5" => filtered.Where(s => s.DonGia < 5_000_000m),
                "5den15" => filtered.Where(s => s.DonGia >= 5_000_000m && s.DonGia <= 15_000_000m),
                "15den30" => filtered.Where(s => s.DonGia > 15_000_000m && s.DonGia <= 30_000_000m),
                "tren30" => filtered.Where(s => s.DonGia > 30_000_000m),
                _ => filtered
            };

            filtered = (sapXep ?? "noibat").ToLowerInvariant() switch
            {
                "gia-tang" => filtered.OrderBy(s => s.DonGia),
                "gia-giam" => filtered.OrderByDescending(s => s.DonGia),
                "ten-az" => filtered.OrderBy(s => s.TenSP),
                _ => filtered.OrderByDescending(s => s.NoiBat).ThenBy(s => s.MaSP)
            };

            var danhMucs = _danhMucService.GetAllDanhMuc();
            bool hasFilter = !string.IsNullOrWhiteSpace(maDM) ||
                             !string.IsNullOrWhiteSpace(hangSX) ||
                             !string.IsNullOrWhiteSpace(tuKhoa) ||
                             !string.IsNullOrWhiteSpace(khoangGia) ||
                             !string.Equals(sapXep ?? "noibat", "noibat", StringComparison.OrdinalIgnoreCase);

            var vm = new StorefrontViewModel
            {
                DanhMucs = danhMucs,
                SanPhams = filtered.ToList(),
                TinTucs = _rssService.GetAllTinTuc().Take(4).ToList(),
                MaDM = maDM ?? string.Empty,
                HangSX = hangSX ?? string.Empty,
                TuKhoa = tuKhoa ?? string.Empty,
                KhoangGia = khoangGia ?? string.Empty,
                SapXep = sapXep ?? "noibat",
                TongSanPhamHeThong = allProducts.Count,
                ShowGroupedStorefront = !hasFilter,
                QuickCategories = _merchandising.BuildQuickCategories(),
                FlashDeals = _merchandising.BuildFlashDeals(allProducts),
                CategorySections = _merchandising.BuildCategorySections(allProducts, danhMucs),
                CardMetas = _merchandising.BuildCardMetas(allProducts),
                NewsThumbnails = _merchandising.GetNewsThumbnails()
            };

            return View(vm);
        }

        [HttpGet]
        public IActionResult ChiTiet(string id, int? sao = null)
        {
            var sp = _sanPhamService.GetById(id);
            if (sp == null)
            {
                TempData["Error"] = $"Không tìm thấy sản phẩm mã '{id}'.";
                return RedirectToAction(nameof(Index));
            }

            var allProducts = _sanPhamService.GetAll();
            var dm = _danhMucService.GetAllDanhMuc()
                .FirstOrDefault(c => string.Equals(c.MaDM, sp.MaDM, StringComparison.OrdinalIgnoreCase));

            var related = allProducts
                .Where(x => string.Equals(x.MaDM, sp.MaDM, StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(x.MaSP, sp.MaSP, StringComparison.OrdinalIgnoreCase))
                .Take(4)
                .ToList();

            var starCounts = new Dictionary<int, int> { [5] = 0, [4] = 0, [3] = 0, [2] = 0, [1] = 0 };
            foreach (var dg in sp.DanhGias)
            {
                int s = Math.Max(1, Math.Min(5, dg.Sao));
                starCounts[s]++;
            }

            var vm = new ProductDetailViewModel
            {
                SanPham = sp,
                DanhMuc = dm,
                SanPhamLienQuan = related,
                Merchandising = _merchandising.BuildProductProfile(sp, allProducts),
                StarCounts = starCounts,
                FilterStar = (sao.HasValue && sao.Value >= 1 && sao.Value <= 5) ? sao : (int?)null
            };

            return View(vm);
        }

        [HttpPost]
        public IActionResult ThemHoiDap(string maSP, string nguoiHoi, string cauHoi)
        {
            if (string.IsNullOrWhiteSpace(maSP) || string.IsNullOrWhiteSpace(nguoiHoi) || string.IsNullOrWhiteSpace(cauHoi))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ họ tên và nội dung câu hỏi.";
                return RedirectToAction(nameof(ChiTiet), new { id = maSP });
            }

            _merchandising.AddQuestion(maSP, nguoiHoi, cauHoi);
            TempData["Success"] = "Đã gửi câu hỏi thành công! NovaTech Care đã tiếp nhận và phản hồi.";
            return RedirectToAction(nameof(ChiTiet), new { id = maSP });
        }

        [HttpPost]
        public IActionResult ThemDanhGia(string maSP, string nguoiDanhGia, int sao, string noiDung)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Số sao đánh giá phải là số nguyên từ 1 đến 5.";
                return RedirectToAction(nameof(ChiTiet), new { id = maSP });
            }

            var (ok, message) = _sanPhamService.AddReviewDom(maSP, nguoiDanhGia, sao, noiDung);
            TempData[ok ? "Success" : "Error"] = message;
            return RedirectToAction(nameof(ChiTiet), new { id = maSP });
        }

        [HttpGet("/TinTuc")]
        public IActionResult TinTuc(string loai = "")
        {
            string cat = (loai ?? string.Empty).Trim();
            var allNews = _rssService.GetAllTinTuc();
            if (!string.IsNullOrWhiteSpace(cat))
            {
                allNews = allNews
                    .Where(n => string.Equals(n.Loai, cat, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var vm = new NewsListViewModel
            {
                ActiveCategory = cat,
                TinTucs = allNews,
                Thumbnails = _merchandising.GetNewsThumbnails()
            };
            return View(vm);
        }

        [HttpGet]
        public IActionResult Error()
        {
            return Content("Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.");
        }
    }
}
