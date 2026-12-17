using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Xsl;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Thực thi biến đổi XML -> HTML bằng XslCompiledTransform với tham số &lt;xsl:param&gt; (XsltArgumentList)
    /// cho toàn bộ 5 mẫu XSLT (SanPham, HoaDon, CTHoaDon, NhanVien, BaoCaoDoanhThu 1-N).
    /// Đọc dữ liệu XML qua khóa đồng bộ của XmlStore để tránh tranh chấp đọc/ghi đồng thời,
    /// và mặc định tổng hợp Báo cáo 1-N từ kho XML hiện hành để luôn khớp 100% với trạng thái Website.
    /// </summary>
    public class XsltTransformService
    {
        private readonly XmlStore _store;
        private readonly string _connString;

        public XsltTransformService(XmlStore store, IConfiguration config)
        {
            _store = store;
            _connString = config.GetConnectionString("QLBanHangDienTu");
        }

        public (string html, string exportedHtmlUrl, string exportedXmlUrl) RenderTemplate(
            string templateKey,
            string tuKhoa = null,
            string maDM = null,
            decimal giaMax = 0,
            string trangThai = null,
            string maHD = null,
            string gioiTinh = null,
            bool saveExport = false,
            string nguon = "xml")
        {
            string key = (templateKey ?? "sanpham").Trim().ToLowerInvariant();
            string xmlContent;
            string xsltPath;
            string exportHtmlName;
            string exportXmlUrl = string.Empty;

            var args = new XsltArgumentList();

            switch (key)
            {
                case "hoadon":
                    xmlContent = _store.ReadDataText("HoaDon.xml");
                    xsltPath = _store.TemplatePath("HoaDon.xslt");
                    exportHtmlName = "BaoCao_HoaDon_XSLT.html";
                    args.AddParam("tuKhoa", "", (tuKhoa ?? string.Empty).Trim());
                    args.AddParam("trangThai", "", (trangThai ?? string.Empty).Trim());
                    break;

                case "cthoadon":
                    xmlContent = _store.ReadDataText("CTHoaDon.xml");
                    xsltPath = _store.TemplatePath("CTHoaDon.xslt");
                    exportHtmlName = "BaoCao_CTHoaDon_XSLT.html";
                    args.AddParam("maHD", "", (maHD ?? string.Empty).Trim());
                    break;

                case "nhanvien":
                    xmlContent = _store.ReadDataText("NhanVien.xml");
                    xsltPath = _store.TemplatePath("NhanVien.xslt");
                    exportHtmlName = "BaoCao_NhanVien_XSLT.html";
                    args.AddParam("tuKhoa", "", (tuKhoa ?? string.Empty).Trim());
                    args.AddParam("gioiTinh", "", (gioiTinh ?? string.Empty).Trim());
                    break;

                case "baocaodoanhthu":
                    const string reportXmlFile = "BaoCaoDoanhThu.xml";
                    var reportDoc = BuildMasterDetailReportXml(nguon);
                    if (saveExport)
                    {
                        _store.SaveExportXDoc(reportDoc, reportXmlFile);
                        exportXmlUrl = _store.ExportUrl(reportXmlFile);
                    }
                    xmlContent = SerializeXDoc(reportDoc);
                    xsltPath = _store.TemplatePath("BaoCaoDoanhThu.xslt");
                    exportHtmlName = "BaoCaoDoanhThu.html";
                    break;

                default: // sanpham
                    xmlContent = _store.ReadDataText("SanPham.xml");
                    xsltPath = _store.TemplatePath("SanPham.xslt");
                    exportHtmlName = "BaoCao_SanPham_XSLT.html";
                    args.AddParam("tuKhoa", "", (tuKhoa ?? string.Empty).Trim());
                    args.AddParam("maDM", "", (maDM ?? string.Empty).Trim());
                    args.AddParam("giaMax", "", giaMax < 0 ? 0 : giaMax);
                    break;
            }

            string rendered = TransformXmlContent(xmlContent, xsltPath, args);
            string exportHtmlUrl = string.Empty;

            if (saveExport)
            {
                _store.SaveExportText(rendered, exportHtmlName);
                exportHtmlUrl = _store.ExportUrl(exportHtmlName);
            }

            return (rendered, exportHtmlUrl, exportXmlUrl);
        }

        /// <summary>
        /// Biến đổi XSLT (CTHoaDon.xslt) cho DUY NHẤT một mã hóa đơn đã xác thực quyền sở hữu.
        /// </summary>
        public string RenderSingleOrderItemsHtml(string maHD)
        {
            string target = (maHD ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(target)) return string.Empty;

            XDocument ctDoc;
            lock (_store.SyncRoot)
            {
                ctDoc = _store.LoadXDoc("CTHoaDon.xml");
            }

            var scopedDoc = new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("DanhSachCTHoaDon",
                    ctDoc.Root?.Elements("CTHoaDon")
                        .Where(x => string.Equals((string)x.Attribute("MaHD"), target, StringComparison.OrdinalIgnoreCase))));

            string xsltPath = _store.TemplatePath("CTHoaDon.xslt");
            var args = new XsltArgumentList();
            args.AddParam("maHD", "", target);
            return TransformXmlContent(SerializeXDoc(scopedDoc), xsltPath, args);
        }

        private static string TransformXmlContent(string xmlContent, string xsltPath, XsltArgumentList args)
        {
            var xslt = new XslCompiledTransform();
            using (var xsltReader = XmlReader.Create(xsltPath, XmlStore.SafeReaderSettings()))
            {
                xslt.Load(xsltReader, new XsltSettings(false, false), null);
            }

            var sb = new StringBuilder();
            using (var sr = new StringReader(xmlContent))
            using (var xmlReader = XmlReader.Create(sr, XmlStore.SafeReaderSettings()))
            using (var sw = new StringWriter(sb))
            {
                xslt.Transform(xmlReader, args, sw);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Sinh tài liệu XML quan hệ 1–N (DanhMuc -> SanPham + DoanhThuDaBan).
        /// Mặc định đọc từ kho XML hiện hành (đồng bộ 100% với Website &amp; Báo cáo XElement);
        /// hỗ trợ tùy chọn nguon="sql" để truy vấn trực tiếp SQL Server khi cần đối chiếu.
        /// </summary>
        private XDocument BuildMasterDetailReportXml(string nguon)
        {
            if (string.Equals((nguon ?? "xml").Trim(), "sql", StringComparison.OrdinalIgnoreCase))
            {
                return TryBuildReportFromSql() ?? BuildReportFromXml();
            }
            return BuildReportFromXml();
        }

        private XDocument TryBuildReportFromSql()
        {
            if (string.IsNullOrWhiteSpace(_connString)) return null;

            try
            {
                var cats = new List<(string MaDM, string TenDM)>();
                var products = new List<(string MaDM, string MaSP, string TenSP, string HangSX, decimal DonGia, int Ton, int DaBan, decimal DoanhThu)>();

                using var conn = new SqlConnection(_connString);
                conn.Open();

                using (var cmd = new SqlCommand("SELECT MaDM, TenDM FROM dbo.DanhMuc ORDER BY MaDM", conn))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        cats.Add((rd.GetString(0), rd.GetString(1)));
                    }
                }

                const string sql = @"
SELECT sp.MaDM, sp.MaSP, sp.TenSP, sp.HangSX, sp.DonGia, sp.SoLuongTon,
       ISNULL(SUM(CASE WHEN hd.TrangThai <> N'Đã hủy' THEN ct.SoLuong ELSE 0 END), 0) AS SoLuongDaBan,
       ISNULL(SUM(CASE WHEN hd.TrangThai <> N'Đã hủy' THEN ct.ThanhTien ELSE 0 END), 0) AS DoanhThuDaBan
FROM dbo.SanPham sp
LEFT JOIN dbo.CTHoaDon ct ON sp.MaSP = ct.MaSP
LEFT JOIN dbo.HoaDon hd ON ct.MaHD = hd.MaHD
GROUP BY sp.MaDM, sp.MaSP, sp.TenSP, sp.HangSX, sp.DonGia, sp.SoLuongTon
ORDER BY sp.MaDM, DoanhThuDaBan DESC, sp.MaSP";

                using (var cmd = new SqlCommand(sql, conn))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        products.Add((
                            rd.GetString(0),
                            rd.GetString(1),
                            rd.GetString(2),
                            rd.GetString(3),
                            rd.GetDecimal(4),
                            rd.GetInt32(5),
                            rd.GetInt32(6),
                            rd.GetDecimal(7)));
                    }
                }

                return new XDocument(
                    new XDeclaration("1.0", "utf-8", null),
                    new XElement("BaoCaoHeThong",
                        new XAttribute("NgayXuat", DateTime.Now.ToString("dd/MM/yyyy HH:mm")),
                        new XAttribute("NguonDuLieu", "SQL Server (QLBanHangDienTu)"),
                        cats.Select(c => new XElement("DanhMuc",
                            new XAttribute("MaDM", c.MaDM),
                            new XAttribute("TenDM", c.TenDM),
                            products.Where(p => string.Equals(p.MaDM, c.MaDM, StringComparison.OrdinalIgnoreCase))
                                .Select(p => new XElement("SanPham",
                                    new XAttribute("MaSP", p.MaSP),
                                    new XElement("TenSP", p.TenSP),
                                    new XElement("HangSX", p.HangSX),
                                    new XElement("DonGia", Math.Round(p.DonGia, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)),
                                    new XElement("SoLuongTon", p.Ton),
                                    new XElement("SoLuongDaBan", p.DaBan),
                                    new XElement("DoanhThuDaBan", Math.Round(p.DoanhThu, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture))))))));
            }
            catch
            {
                return null;
            }
        }

        private XDocument BuildReportFromXml()
        {
            XDocument dmDoc, spDoc, hdDoc, ctDoc;
            lock (_store.SyncRoot)
            {
                dmDoc = _store.LoadXDoc("DanhMuc.xml");
                spDoc = _store.LoadXDoc("SanPham.xml");
                hdDoc = _store.LoadXDoc("HoaDon.xml");
                ctDoc = _store.LoadXDoc("CTHoaDon.xml");
            }

            var activeHds = new HashSet<string>(
                hdDoc.Root.Elements("HoaDon")
                    .Where(h => !string.Equals((string)h.Attribute("TrangThai"), "Đã hủy", StringComparison.OrdinalIgnoreCase))
                    .Select(h => (string)h.Attribute("MaHD") ?? ""),
                StringComparer.OrdinalIgnoreCase);

            var salesBySp = ctDoc.Root.Elements("CTHoaDon")
                .Where(c => activeHds.Contains((string)c.Attribute("MaHD") ?? ""))
                .GroupBy(c => ((string)c.Attribute("MaSP") ?? "").ToUpperInvariant())
                .ToDictionary(
                    g => g.Key,
                    g => (
                        Qty: g.Sum(x => int.TryParse((string)x.Element("SoLuong"), out var q) ? q : 0),
                        Rev: g.Sum(x => decimal.TryParse((string)x.Element("ThanhTien"), NumberStyles.Any, CultureInfo.InvariantCulture, out var r) ? r : 0)
                    ),
                    StringComparer.OrdinalIgnoreCase);

            var orderedCats = dmDoc.Root.Elements("DanhMuc")
                .OrderBy(dm => (string)dm.Attribute("MaDM") ?? "", StringComparer.OrdinalIgnoreCase);

            return new XDocument(
                new XDeclaration("1.0", "utf-8", null),
                new XElement("BaoCaoHeThong",
                    new XAttribute("NgayXuat", DateTime.Now.ToString("dd/MM/yyyy HH:mm")),
                    new XAttribute("NguonDuLieu", "Hệ thống Cửa hàng NovaTech"),
                    orderedCats.Select(dm =>
                    {
                        string maDM = (string)dm.Attribute("MaDM") ?? "";
                        var catProducts = spDoc.Root.Elements("SanPham")
                            .Where(sp => string.Equals((string)sp.Attribute("MaDM"), maDM, StringComparison.OrdinalIgnoreCase))
                            .Select(sp =>
                            {
                                string maSP = (string)sp.Attribute("MaSP") ?? "";
                                salesBySp.TryGetValue(maSP, out var stat);
                                return new { Element = sp, MaSP = maSP, stat.Qty, stat.Rev };
                            })
                            .OrderByDescending(x => x.Rev)
                            .ThenBy(x => x.MaSP, StringComparer.OrdinalIgnoreCase);

                        return new XElement("DanhMuc",
                            new XAttribute("MaDM", maDM),
                            new XAttribute("TenDM", (string)dm.Element("TenDM") ?? ""),
                            catProducts.Select(p => new XElement("SanPham",
                                new XAttribute("MaSP", p.MaSP),
                                new XElement("TenSP", (string)p.Element.Element("TenSP") ?? ""),
                                new XElement("HangSX", (string)p.Element.Element("HangSX") ?? ""),
                                new XElement("DonGia", (string)p.Element.Element("DonGia") ?? "0"),
                                new XElement("SoLuongTon", (string)p.Element.Element("SoLuongTon") ?? "0"),
                                new XElement("SoLuongDaBan", p.Qty),
                                new XElement("DoanhThuDaBan", Math.Round(p.Rev, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)))));
                    })));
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
