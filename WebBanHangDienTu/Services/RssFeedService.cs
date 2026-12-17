using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Cung cấp nguồn cấp tin chuẩn RSS 2.0 (/rss.xml) kết hợp Tin tức công nghệ &amp; Sản phẩm nổi bật,
    /// cùng các điểm cuối XML Web API (/api/xml/sanpham, /api/xml/danhmuc, /api/xml/hoadon).
    /// </summary>
    public class RssFeedService
    {
        private readonly XmlStore _store;
        private readonly SanPhamXmlService _sanPhamService;
        private readonly DanhMucXmlService _danhMucService;
        private readonly HoaDonLinqService _hoaDonService;

        public RssFeedService(
            XmlStore store,
            SanPhamXmlService sanPhamService,
            DanhMucXmlService danhMucService,
            HoaDonLinqService hoaDonService)
        {
            _store = store;
            _sanPhamService = sanPhamService;
            _danhMucService = danhMucService;
            _hoaDonService = hoaDonService;
        }

        public List<TinTucRssModel> GetAllTinTuc()
        {
            var doc = _store.LoadXDoc("TinTucRSS.xml");
            return doc.Root?.Elements("TinTuc")
                .Select(x => new TinTucRssModel
                {
                    MaTin = (string)x.Attribute("MaTin") ?? string.Empty,
                    Loai = (string)x.Attribute("Loai") ?? string.Empty,
                    TieuDe = (string)x.Element("TieuDe") ?? string.Empty,
                    MoTa = (string)x.Element("MoTa") ?? string.Empty,
                    DuongDan = VietnameseHelper.SafeUrl((string)x.Element("DuongDan"), "/RssApi"),
                    NgayDang = (string)x.Element("NgayDang") ?? string.Empty,
                    TacGia = (string)x.Element("TacGia") ?? "NovaTech Store"
                })
                .OrderByDescending(t => t.NgayDang)
                .ToList() ?? new List<TinTucRssModel>();
        }

        public string BuildErrorXml(int statusCode, string message)
        {
            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("Error",
                    new XAttribute("Code", statusCode),
                    XmlStore.SanitizeXmlText(message ?? string.Empty)));

            return SerializeXDoc(doc);
        }

        public string BuildRss20Xml(string baseUrl)
        {
            string cleanBase = XmlStore.SanitizeXmlText((baseUrl ?? "http://localhost:5288").TrimEnd('/'));
            List<TinTucRssModel> tinTucs;
            List<SanPhamModel> hotProducts;

            lock (_store.SyncRoot)
            {
                tinTucs = GetAllTinTuc();
                hotProducts = _sanPhamService.GetAll().Where(s => s.NoiBat).Take(6).ToList();
            }

            var items = new List<XElement>();

            foreach (var t in tinTucs)
            {
                string link = t.DuongDan.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                              t.DuongDan.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                    ? t.DuongDan
                    : cleanBase + (t.DuongDan.StartsWith("/") ? t.DuongDan : "/" + t.DuongDan);

                string pubDate = DateTimeOffset.TryParse(t.NgayDang, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto)
                    ? dto.ToString("R", CultureInfo.InvariantCulture)
                    : DateTimeOffset.Now.ToString("R", CultureInfo.InvariantCulture);

                items.Add(new XElement("item",
                    new XElement("title", XmlStore.SanitizeXmlText(t.TieuDe)),
                    new XElement("link", XmlStore.SanitizeXmlText(link)),
                    new XElement("guid", new XAttribute("isPermaLink", "false"), XmlStore.SanitizeXmlText($"novatech-news-{t.MaTin}")),
                    new XElement("category", XmlStore.SanitizeXmlText(t.Loai)),
                    new XElement("author", XmlStore.SanitizeXmlText(t.TacGia)),
                    new XElement("pubDate", pubDate),
                    new XElement("description", XmlStore.SanitizeXmlText(t.MoTa))));
            }

            foreach (var sp in hotProducts)
            {
                string link = $"{cleanBase}/Home/ChiTiet/{sp.MaSP}";
                items.Add(new XElement("item",
                    new XElement("title", XmlStore.SanitizeXmlText($"[Sản phẩm nổi bật] {sp.TenSP} — {VietnameseHelper.FormatMoney(sp.DonGia)}")),
                    new XElement("link", XmlStore.SanitizeXmlText(link)),
                    new XElement("guid", new XAttribute("isPermaLink", "false"), XmlStore.SanitizeXmlText($"novatech-product-{sp.MaSP}")),
                    new XElement("category", XmlStore.SanitizeXmlText(sp.TenDM)),
                    new XElement("pubDate", DateTimeOffset.Now.ToString("R", CultureInfo.InvariantCulture)),
                    new XElement("description", XmlStore.SanitizeXmlText($"{sp.HangSX} | {sp.ThongSoKyThuat}. Bảo hành {sp.BaoHanhThang} tháng. Tồn kho: {sp.SoLuongTon}."))));
            }

            var rss = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("rss",
                    new XAttribute("version", "2.0"),
                    new XElement("channel",
                        new XElement("title", "NovaTech Store — Tin Công Nghệ & Sản Phẩm Điện Tử"),
                        new XElement("link", cleanBase),
                        new XElement("description", "Nguồn cấp tin RSS 2.0 chính thức của NovaTech Store — Website Bán Hàng Điện Tử Chính Hãng."),
                        new XElement("language", "vi-VN"),
                        new XElement("lastBuildDate", DateTimeOffset.Now.ToString("R", CultureInfo.InvariantCulture)),
                        new XElement("generator", "NovaTech ASP.NET Core MVC RSS Service"),
                        items)));

            return SerializeXDoc(rss);
        }

        public string BuildProductsXmlApi(string maDM = null, string tuKhoa = null)
        {
            var products = _sanPhamService.GetAll().AsEnumerable();
            if (!string.IsNullOrWhiteSpace(maDM))
            {
                products = products.Where(s => string.Equals(s.MaDM, maDM.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = VietnameseHelper.RemoveDiacritics(tuKhoa.Trim());
                products = products.Where(s =>
                    VietnameseHelper.RemoveDiacritics(s.TenSP).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.HangSX).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(s.MaSP).Contains(kw));
            }

            var list = products.ToList();
            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("ApiResponse",
                    new XAttribute("Service", "NovaTech.WebApi"),
                    new XAttribute("Resource", "SanPham"),
                    new XAttribute("Count", list.Count),
                    new XAttribute("Timestamp", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")),
                    new XElement("DanhSachSanPham",
                        list.Select(sp => new XElement("SanPham",
                            new XAttribute("MaSP", XmlStore.SanitizeXmlText(sp.MaSP)),
                            new XAttribute("MaDM", XmlStore.SanitizeXmlText(sp.MaDM)),
                            new XAttribute("NoiBat", sp.NoiBat ? "true" : "false"),
                            new XElement("TenSP", XmlStore.SanitizeXmlText(sp.TenSP)),
                            new XElement("TenDM", XmlStore.SanitizeXmlText(sp.TenDM)),
                            new XElement("HangSX", XmlStore.SanitizeXmlText(sp.HangSX)),
                            new XElement("DonGia", Math.Round(sp.DonGia, 0).ToString(CultureInfo.InvariantCulture)),
                            new XElement("GiaGoc", Math.Round(sp.GiaGoc, 0).ToString(CultureInfo.InvariantCulture)),
                            new XElement("SoLuongTon", sp.SoLuongTon),
                            new XElement("BaoHanhThang", sp.BaoHanhThang),
                            new XElement("ThongSoKyThuat", XmlStore.SanitizeXmlText(sp.ThongSoKyThuat)),
                            new XElement("DiemDanhGia", sp.DiemTrungBinh))))));

            return SerializeXDoc(doc);
        }

        public string BuildSingleProductXmlApi(string maSP)
        {
            var sp = _sanPhamService.GetById(maSP);
            if (sp == null) return null;

            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("ApiResponse",
                    new XAttribute("Service", "NovaTech.WebApi"),
                    new XAttribute("Resource", "SanPhamDetail"),
                    new XAttribute("Timestamp", DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss")),
                    SanPhamXmlService.BuildElement(sp, sp.MaSP, sp.DanhGias)));

            return SerializeXDoc(doc);
        }

        public string BuildCategoriesXmlApi()
        {
            var cats = _danhMucService.GetAllDanhMuc();
            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("ApiResponse",
                    new XAttribute("Service", "NovaTech.WebApi"),
                    new XAttribute("Resource", "DanhMuc"),
                    new XAttribute("Count", cats.Count),
                    new XElement("DanhSachDanhMuc",
                        cats.Select(c => new XElement("DanhMuc",
                            new XAttribute("MaDM", XmlStore.SanitizeXmlText(c.MaDM)),
                            new XElement("TenDM", XmlStore.SanitizeXmlText(c.TenDM)),
                            new XElement("MoTa", XmlStore.SanitizeXmlText(c.MoTa)))))));

            return SerializeXDoc(doc);
        }

        public string BuildOrdersXmlApi()
        {
            var analytics = _hoaDonService.BuildAnalyticsViewModel();
            var doc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("ApiResponse",
                    new XAttribute("Service", "NovaTech.WebApi"),
                    new XAttribute("Resource", "HoaDon"),
                    new XAttribute("Count", analytics.DanhSachHoaDon.Count),
                    new XElement("DanhSachHoaDon",
                        analytics.DanhSachHoaDon.Select(h => new XElement("HoaDon",
                            new XAttribute("MaHD", XmlStore.SanitizeXmlText(h.MaHD)),
                            new XAttribute("TrangThai", XmlStore.SanitizeXmlText(h.TrangThai)),
                            new XElement("NgayLap", XmlStore.SanitizeXmlText(h.NgayLap)),
                            new XElement("KhachHang", XmlStore.SanitizeXmlText(h.TenKH)),
                            new XElement("NhanVien", XmlStore.SanitizeXmlText(h.TenNV)),
                            new XElement("PhuongThucTT", XmlStore.SanitizeXmlText(h.PhuongThucTT)),
                            new XElement("TongTien", Math.Round(h.TongTien, 0).ToString(CultureInfo.InvariantCulture)),
                            new XElement("ChiTiet",
                                h.ChiTiets.Select(c => new XElement("MatHang",
                                    new XAttribute("MaSP", XmlStore.SanitizeXmlText(c.MaSP)),
                                    new XElement("TenSP", XmlStore.SanitizeXmlText(c.TenSP)),
                                    new XElement("SoLuong", c.SoLuong),
                                    new XElement("DonGiaBan", Math.Round(c.DonGiaBan, 0).ToString(CultureInfo.InvariantCulture)),
                                    new XElement("ThanhTien", Math.Round(c.ThanhTien, 0).ToString(CultureInfo.InvariantCulture))))))))));

            return SerializeXDoc(doc);
        }

        private static string SerializeXDoc(XDocument doc)
        {
            using var ms = new MemoryStream();
            using (var writer = XmlWriter.Create(ms, new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(false),
                Indent = true
            }))
            {
                doc.Save(writer);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }
    }
}
