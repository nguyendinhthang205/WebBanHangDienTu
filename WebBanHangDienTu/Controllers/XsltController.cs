using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin,NhanVien")]
    public class XsltController : Controller
    {
        private static bool IsAdminOnlyTemplate(string templateKey)
        {
            string key = (templateKey ?? "sanpham").Trim().ToLowerInvariant();
            return key == "nhanvien" || key == "baocaodoanhthu";
        }
        private readonly XsltTransformService _xsltService;
        private readonly DanhMucXmlService _danhMucService;
        private readonly HoaDonLinqService _hoaDonService;

        public XsltController(
            XsltTransformService xsltService,
            DanhMucXmlService danhMucService,
            HoaDonLinqService hoaDonService)
        {
            _xsltService = xsltService;
            _danhMucService = danhMucService;
            _hoaDonService = hoaDonService;
        }

        [HttpGet]
        public IActionResult Index(
            string template = "sanpham",
            string tuKhoa = "",
            string maDM = "",
            decimal giaMax = 0,
            string trangThai = "",
            string maHD = "",
            string gioiTinh = "",
            string nguon = "xml")
        {
            if (IsAdminOnlyTemplate(template) && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            string safeNguon = string.Equals((nguon ?? "xml").Trim(), "sql", System.StringComparison.OrdinalIgnoreCase) ? "sql" : "xml";
            var (html, _, _) = _xsltService.RenderTemplate(
                template, tuKhoa, maDM, giaMax, trangThai, maHD, gioiTinh, saveExport: false, nguon: safeNguon);

            string exportHtmlUrl = TempData["XsltExportedHtmlUrl"] as string ?? string.Empty;
            string exportXmlUrl = TempData["XsltExportedXmlUrl"] as string ?? string.Empty;

            var vm = new XsltBrowserViewModel
            {
                TemplateKey = (template ?? "sanpham").ToLowerInvariant(),
                TuKhoa = tuKhoa ?? string.Empty,
                MaDM = maDM ?? string.Empty,
                GiaMax = giaMax,
                TrangThai = trangThai ?? string.Empty,
                MaHD = maHD ?? string.Empty,
                GioiTinh = gioiTinh ?? string.Empty,
                Nguon = safeNguon,
                RenderedHtml = html,
                ExportedHtmlUrl = exportHtmlUrl,
                ExportedXmlUrl = exportXmlUrl,
                DanhMucs = _danhMucService.GetAllDanhMuc(),
                HoaDons = _hoaDonService.GetRawHoaDons()
            };

            return View(vm);
        }

        [HttpGet]
        public IActionResult Raw(
            string template = "sanpham",
            string tuKhoa = "",
            string maDM = "",
            decimal giaMax = 0,
            string trangThai = "",
            string maHD = "",
            string gioiTinh = "",
            string nguon = "xml")
        {
            if (IsAdminOnlyTemplate(template) && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            string safeNguon = string.Equals((nguon ?? "xml").Trim(), "sql", System.StringComparison.OrdinalIgnoreCase) ? "sql" : "xml";
            var (html, _, _) = _xsltService.RenderTemplate(
                template, tuKhoa, maDM, giaMax, trangThai, maHD, gioiTinh, saveExport: false, nguon: safeNguon);
            return Content(html, "text/html", Encoding.UTF8);
        }

        [HttpPost]
        public IActionResult XuatHtml(
            string template = "sanpham",
            string tuKhoa = "",
            string maDM = "",
            decimal giaMax = 0,
            string trangThai = "",
            string maHD = "",
            string gioiTinh = "",
            string nguon = "xml")
        {
            if (IsAdminOnlyTemplate(template) && !User.IsInRole("Admin"))
            {
                return Forbid();
            }
            string safeNguon = string.Equals((nguon ?? "xml").Trim(), "sql", System.StringComparison.OrdinalIgnoreCase) ? "sql" : "xml";
            var (_, exportHtmlUrl, exportXmlUrl) = _xsltService.RenderTemplate(
                template, tuKhoa, maDM, giaMax, trangThai, maHD, gioiTinh, saveExport: true, nguon: safeNguon);

            TempData["XsltExportedHtmlUrl"] = exportHtmlUrl;
            TempData["XsltExportedXmlUrl"] = exportXmlUrl;
            TempData["Success"] = $"Đã lưu bản in HTML thành công → {exportHtmlUrl}";
            return RedirectToAction(nameof(Index), new { template, tuKhoa, maDM, giaMax, trangThai, maHD, gioiTinh, nguon = safeNguon });
        }
    }
}
