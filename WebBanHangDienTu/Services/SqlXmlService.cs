using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Trung tâm Cầu nối SQL Server ⇄ XML &amp; XSD:
    /// - Kết xuất FOR XML AUTO &amp; FOR XML AUTO, ELEMENTS
    /// - Kết xuất DataSet.WriteXml() + DataSet.WriteXmlSchema() (.xsd) (ẩn mật khẩu khi xuất ra wwwroot/exports)
    /// - Xuất toàn bộ 7 bảng SQL Server -> App_Data/xml (Database -> XML)
    /// - Kiểm tra hợp lệ XML bằng XmlSchemaSet (Hợp lệ, Cố ý lỗi báo chính xác dòng/cột, Tải tệp lên)
    /// - Upload tệp XML Upsert vào SanPham.xml &amp; SQL Server
    /// - Đồng bộ đầy đủ XML -> SQL Server (Upsert cha→con + Xóa bản ghi đã gỡ con→cha) trong SqlTransaction + SqlParameter.
    /// </summary>
    public class SqlXmlService
    {
        private readonly XmlStore _store;
        private readonly string _connString;

        private static readonly (string Table, string XmlFile, string Element)[] TableMap =
        {
            ("DanhMuc",   "DanhMuc.xml",   "DanhMuc"),
            ("SanPham",   "SanPham.xml",   "SanPham"),
            ("NhanVien",  "NhanVien.xml",  "NhanVien"),
            ("KhachHang", "KhachHang.xml", "KhachHang"),
            ("TaiKhoan",  "TaiKhoan.xml",  "TaiKhoan"),
            ("HoaDon",    "HoaDon.xml",    "HoaDon"),
            ("CTHoaDon",  "CTHoaDon.xml",  "CTHoaDon")
        };

        public SqlXmlService(XmlStore store, IConfiguration config)
        {
            _store = store;
            _connString = config.GetConnectionString("QLBanHangDienTu");
        }

        public (bool connected, string info, List<TableSyncStatus> statuses) GetSyncOverview()
        {
            var statuses = new List<TableSyncStatus>();
            bool connected = false;
            string info = string.Empty;

            var sqlCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using var conn = new SqlConnection(_connString);
                conn.Open();
                connected = true;
                info = $"Đã kết nối SQL Server: {conn.DataSource} / CSDL: {conn.Database} (Phiên bản {conn.ServerVersion})";

                foreach (var (table, _, _) in TableMap)
                {
                    using var cmd = new SqlCommand($"SELECT COUNT(*) FROM dbo.{table}", conn);
                    sqlCounts[table] = Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
            catch (Exception ex)
            {
                connected = false;
                info = $"Chưa kết nối được SQL Server: {ex.Message}";
            }

            lock (_store.SyncRoot)
            {
                foreach (var (table, xmlFile, element) in TableMap)
                {
                    int xmlCount = 0;
                    try
                    {
                        var doc = _store.LoadXDoc(xmlFile);
                        xmlCount = doc.Root?.Elements(element).Count() ?? 0;
                    }
                    catch { xmlCount = 0; }

                    statuses.Add(new TableSyncStatus
                    {
                        TableName = table,
                        XmlFile = xmlFile,
                        SqlRows = sqlCounts.TryGetValue(table, out var c) ? c : -1,
                        XmlNodes = xmlCount
                    });
                }
            }

            return (connected, info, statuses);
        }

        // ==================== 1. FOR XML AUTO & FOR XML AUTO, ELEMENTS ====================

        public (bool ok, string message, string xmlContent, string url) ExportForXml(bool useElements)
        {
            try
            {
                string fileName = useElements ? "sanpham_forxml_elements.xml" : "sanpham_forxml_auto.xml";
                string sql = useElements
                    ? "SELECT MaSP, TenSP, MaDM, HangSX, DonGia, GiaGoc, SoLuongTon, BaoHanhThang FROM dbo.SanPham ORDER BY MaSP FOR XML AUTO, ELEMENTS, ROOT('DanhSachSanPham')"
                    : "SELECT MaSP, TenSP, MaDM, HangSX, DonGia, GiaGoc, SoLuongTon, BaoHanhThang FROM dbo.SanPham ORDER BY MaSP FOR XML AUTO, ROOT('DanhSachSanPham')";

                var sb = new StringBuilder();
                using (var conn = new SqlConnection(_connString))
                {
                    conn.Open();
                    using var cmd = new SqlCommand(sql, conn);
                    using var xr = cmd.ExecuteXmlReader();
                    while (xr.Read())
                    {
                        sb.Append(xr.ReadOuterXml());
                    }
                }

                string rawXml = sb.Length > 0 ? sb.ToString() : "<DanhSachSanPham />";
                string pretty = PrettyFormatXml(rawXml);
                _store.SaveExportText(pretty, fileName);

                string modeLabel = useElements ? "FOR XML AUTO, ELEMENTS" : "FOR XML AUTO";
                return (true, $"Đã kết xuất SQL Server bằng {modeLabel} → wwwroot/exports/{fileName}.", pretty, _store.ExportUrl(fileName));
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi kết xuất FOR XML: {ex.Message}", string.Empty, string.Empty);
            }
        }

        // ==================== 2. DataSet.WriteXml & DataSet.WriteXmlSchema ====================

        public (bool ok, string message, string xmlContent, string xmlUrl, string xsdUrl) ExportDataSetAndSchema()
        {
            try
            {
                var ds = new DataSet("QLBanHangDienTu");
                using (var conn = new SqlConnection(_connString))
                {
                    conn.Open();
                    foreach (var (table, _, _) in TableMap)
                    {
                        // Ẩn mật khẩu văn bản thuần khi kết xuất ra thư mục công khai wwwroot/exports/
                        string selectSql = string.Equals(table, "TaiKhoan", StringComparison.OrdinalIgnoreCase)
                            ? "SELECT TenDangNhap, N'********' AS MatKhau, HoTenHienThi, VaiTro, MaLienKet, TrangThai FROM dbo.TaiKhoan"
                            : $"SELECT * FROM dbo.{table}";

                        using var da = new SqlDataAdapter(selectSql, conn);
                        da.Fill(ds, table);
                    }
                }

                ds.Relations.Add("FK_DanhMuc_SanPham", ds.Tables["DanhMuc"].Columns["MaDM"], ds.Tables["SanPham"].Columns["MaDM"]);
                ds.Relations.Add("FK_KhachHang_HoaDon", ds.Tables["KhachHang"].Columns["MaKH"], ds.Tables["HoaDon"].Columns["MaKH"]);
                ds.Relations.Add("FK_HoaDon_CTHoaDon", ds.Tables["HoaDon"].Columns["MaHD"], ds.Tables["CTHoaDon"].Columns["MaHD"]);

                const string xmlFile = "QLBanHangDienTu_DataSet.xml";
                const string xsdFile = "QLBanHangDienTu_Schema.xsd";

                string dataXmlContent;
                using (var msXml = new MemoryStream())
                {
                    ds.WriteXml(msXml, XmlWriteMode.IgnoreSchema);
                    dataXmlContent = Encoding.UTF8.GetString(msXml.ToArray());
                }

                string xsdContent;
                using (var msXsd = new MemoryStream())
                {
                    ds.WriteXmlSchema(msXsd);
                    xsdContent = Encoding.UTF8.GetString(msXsd.ToArray());
                }

                _store.SaveExportText(dataXmlContent, xmlFile);
                _store.SaveExportText(xsdContent, xsdFile);

                return (true,
                    $"Đã xuất toàn bộ 7 bảng bằng DataSet.WriteXml() → {xmlFile} (đã ẩn cột MatKhau) và lược đồ XSD bằng DataSet.WriteXmlSchema() → {xsdFile}.",
                    xsdContent,
                    _store.ExportUrl(xmlFile),
                    _store.ExportUrl(xsdFile));
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi xuất DataSet/XSD: {ex.Message}", string.Empty, string.Empty, string.Empty);
            }
        }

        // ==================== 3. DATABASE -> XML (XUẤT TOÀN BỘ 7 BẢNG VỀ App_Data/xml) ====================

        public (bool ok, string message) ExportAllSqlTablesToAppDataXml()
        {
            try
            {
                lock (_store.SyncRoot)
                {
                    var existingReviews = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
                    if (File.Exists(_store.DataPath("SanPham.xml")))
                    {
                        var oldSpDoc = _store.LoadXDoc("SanPham.xml");
                        foreach (var sp in oldSpDoc.Root.Elements("SanPham"))
                        {
                            string id = (string)sp.Attribute("MaSP") ?? "";
                            var dg = sp.Element("DanhSachDanhGia");
                            if (!string.IsNullOrEmpty(id) && dg != null)
                            {
                                existingReviews[id] = new XElement(dg);
                            }
                        }
                    }

                    using var conn = new SqlConnection(_connString);
                    conn.Open();

                    // 1. DanhMuc.xml
                    var dmRoot = new XElement("DanhSachDanhMuc");
                    using (var cmd = new SqlCommand("SELECT MaDM, TenDM, ISNULL(MoTa,N''), ISNULL(Icon,N'box') FROM dbo.DanhMuc ORDER BY MaDM", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            dmRoot.Add(new XElement("DanhMuc",
                                new XAttribute("MaDM", rd.GetString(0)),
                                new XElement("TenDM", rd.GetString(1)),
                                new XElement("MoTa", rd.GetString(2)),
                                new XElement("Icon", rd.GetString(3))));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), dmRoot), "DanhMuc.xml");

                    // 2. SanPham.xml
                    var spRoot = new XElement("DanhSachSanPham");
                    using (var cmd = new SqlCommand(@"SELECT MaSP, TenSP, MaDM, HangSX, DonGia, GiaGoc, SoLuongTon, BaoHanhThang,
                                                             ISNULL(ThongSoKyThuat,N''), ISNULL(MoTa,N''), ISNULL(HinhAnh,N''), NoiBat
                                                      FROM dbo.SanPham ORDER BY MaSP", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string maSP = rd.GetString(0);
                            string maDM = rd.GetString(2);
                            var revNode = existingReviews.TryGetValue(maSP, out var r) ? new XElement(r) : new XElement("DanhSachDanhGia");
                            spRoot.Add(new XElement("SanPham",
                                new XAttribute("MaSP", maSP),
                                new XAttribute("MaDM", maDM),
                                new XAttribute("NoiBat", rd.GetBoolean(11) ? "true" : "false"),
                                new XElement("TenSP", rd.GetString(1)),
                                new XElement("HangSX", rd.GetString(3)),
                                new XElement("DonGia", Math.Round(rd.GetDecimal(4), 0).ToString(CultureInfo.InvariantCulture)),
                                new XElement("GiaGoc", Math.Round(rd.GetDecimal(5), 0).ToString(CultureInfo.InvariantCulture)),
                                new XElement("SoLuongTon", rd.GetInt32(6)),
                                new XElement("BaoHanhThang", rd.GetInt32(7)),
                                new XElement("ThongSoKyThuat", rd.GetString(8)),
                                new XElement("MoTa", rd.GetString(9)),
                                new XElement("HinhAnh", VietnameseHelper.SafeImage(rd.GetString(10), maDM)),
                                revNode));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), spRoot), "SanPham.xml");

                    // 3. NhanVien.xml
                    var nvRoot = new XElement("DanhSachNhanVien");
                    using (var cmd = new SqlCommand(@"SELECT MaNV, HoTen, GioiTinh, NgaySinh, SoDT, ISNULL(Email,N''), ChucVu, LuongCoBan, NgayVaoLam
                                                      FROM dbo.NhanVien ORDER BY MaNV", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            nvRoot.Add(new XElement("NhanVien",
                                new XAttribute("MaNV", rd.GetString(0)),
                                new XElement("HoTen", rd.GetString(1)),
                                new XElement("GioiTinh", rd.GetString(2)),
                                new XElement("NgaySinh", rd.IsDBNull(3) ? "1998-01-01" : rd.GetDateTime(3).ToString("yyyy-MM-dd")),
                                new XElement("SoDT", rd.GetString(4)),
                                new XElement("Email", rd.GetString(5)),
                                new XElement("ChucVu", rd.GetString(6)),
                                new XElement("LuongCoBan", Math.Round(rd.GetDecimal(7), 0).ToString(CultureInfo.InvariantCulture)),
                                new XElement("NgayVaoLam", rd.IsDBNull(8) ? DateTime.Today.ToString("yyyy-MM-dd") : rd.GetDateTime(8).ToString("yyyy-MM-dd"))));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), nvRoot), "NhanVien.xml");

                    // 4. KhachHang.xml
                    var khRoot = new XElement("DanhSachKhachHang");
                    using (var cmd = new SqlCommand(@"SELECT MaKH, HoTen, SoDT, ISNULL(Email,N''), ISNULL(DiaChi,N''), HangThanhVien, NgayDangKy
                                                      FROM dbo.KhachHang ORDER BY MaKH", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            khRoot.Add(new XElement("KhachHang",
                                new XAttribute("MaKH", rd.GetString(0)),
                                new XAttribute("HangThanhVien", rd.GetString(5)),
                                new XElement("HoTen", rd.GetString(1)),
                                new XElement("SoDT", rd.GetString(2)),
                                new XElement("Email", rd.GetString(3)),
                                new XElement("DiaChi", rd.GetString(4)),
                                new XElement("NgayDangKy", rd.IsDBNull(6) ? DateTime.Today.ToString("yyyy-MM-dd") : rd.GetDateTime(6).ToString("yyyy-MM-dd"))));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), khRoot), "KhachHang.xml");

                    // 5. TaiKhoan.xml
                    var tkRoot = new XElement("DanhSachTaiKhoan");
                    using (var cmd = new SqlCommand(@"SELECT TenDangNhap, MatKhau, HoTenHienThi, VaiTro, ISNULL(MaLienKet,''), TrangThai
                                                      FROM dbo.TaiKhoan ORDER BY TenDangNhap", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            tkRoot.Add(new XElement("TaiKhoan",
                                new XAttribute("TenDangNhap", rd.GetString(0)),
                                new XAttribute("VaiTro", rd.GetString(3)),
                                new XAttribute("TrangThai", rd.GetBoolean(5) ? "true" : "false"),
                                new XElement("MatKhau", rd.GetString(1)),
                                new XElement("HoTenHienThi", rd.GetString(2)),
                                new XElement("MaLienKet", rd.GetString(4))));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), tkRoot), "TaiKhoan.xml");

                    // 6. HoaDon.xml
                    var hdRoot = new XElement("DanhSachHoaDon");
                    using (var cmd = new SqlCommand(@"SELECT MaHD, NgayLap, MaKH, ISNULL(MaNV,''), PhuongThucTT, TrangThai, TongTien, ISNULL(DiaChiGiao,N''), ISNULL(GhiChu,N'')
                                                      FROM dbo.HoaDon ORDER BY MaHD", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            hdRoot.Add(new XElement("HoaDon",
                                new XAttribute("MaHD", rd.GetString(0)),
                                new XAttribute("MaKH", rd.GetString(2)),
                                new XAttribute("MaNV", rd.GetString(3)),
                                new XAttribute("TrangThai", rd.GetString(5)),
                                new XElement("NgayLap", rd.GetDateTime(1).ToString("yyyy-MM-dd")),
                                new XElement("PhuongThucTT", rd.GetString(4)),
                                new XElement("TongTien", Math.Round(rd.GetDecimal(6), 0).ToString(CultureInfo.InvariantCulture)),
                                new XElement("DiaChiGiao", rd.GetString(7)),
                                new XElement("GhiChu", rd.GetString(8))));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), hdRoot), "HoaDon.xml");

                    // 7. CTHoaDon.xml
                    var ctRoot = new XElement("DanhSachCTHoaDon");
                    using (var cmd = new SqlCommand(@"SELECT MaHD, MaSP, SoLuong, DonGiaBan, ThanhTien
                                                      FROM dbo.CTHoaDon ORDER BY MaHD, MaSP", conn))
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            ctRoot.Add(new XElement("CTHoaDon",
                                new XAttribute("MaHD", rd.GetString(0)),
                                new XAttribute("MaSP", rd.GetString(1)),
                                new XElement("SoLuong", rd.GetInt32(2)),
                                new XElement("DonGiaBan", Math.Round(rd.GetDecimal(3), 0).ToString(CultureInfo.InvariantCulture)),
                                new XElement("ThanhTien", Math.Round(rd.GetDecimal(4), 0).ToString(CultureInfo.InvariantCulture))));
                        }
                    }
                    _store.SaveXDoc(new XDocument(new XDeclaration("1.0", "utf-8", null), ctRoot), "CTHoaDon.xml");
                }

                return (true, "Đã kết xuất đồng bộ toàn bộ 7 bảng từ SQL Server (QLBanHangDienTu) ra kho App_Data/xml/*.xml.");
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi xuất SQL Server → XML: {ex.Message}");
            }
        }

        // ==================== 4. XSD VALIDATION (XmlSchemaSet) ====================

        public XsdValidationResult ValidateDataFile(string xmlFile, string schemaFile)
        {
            string raw = _store.ReadDataText(xmlFile);
            return ValidateRawXml(raw, schemaFile, xmlFile, $"Kiểm định {xmlFile} theo lược đồ {schemaFile}");
        }

        public XsdValidationResult ValidateIntentionalInvalidSample()
        {
            string brokenXml =
@"<?xml version=""1.0"" encoding=""utf-8""?>
<DanhSachSanPham>
  <SanPham MaSP=""SAI-MA"" MaDM=""DM01"" NoiBat=""true"">
    <TenSP>Laptop Kiểm thử Lỗi XSD</TenSP>
    <DonGia>-500000</DonGia>
    <GiaGoc>15000000</GiaGoc>
    <SoLuongTon>khong-phai-so</SoLuongTon>
    <BaoHanhThang>12</BaoHanhThang>
  </SanPham>
</DanhSachSanPham>";

            return ValidateRawXml(
                brokenXml,
                "SanPham.xsd",
                "(Mẫu XML cố tình vi phạm XSD)",
                "Kiểm thử trường hợp CỐ Ý LỖI với XmlSchemaSet (Báo chính xác dòng/cột)");
        }

        public XsdValidationResult ValidateRawXml(string xmlContent, string schemaFile, string xmlSourceName, string title)
        {
            var result = new XsdValidationResult
            {
                Title = title,
                XmlSourceName = xmlSourceName,
                XsdSchemaName = schemaFile,
                SampleXmlWithLines = AddLineNumbers(xmlContent)
            };

            try
            {
                string schemaPath = _store.SchemaPath(schemaFile);
                var schemas = new XmlSchemaSet { XmlResolver = null };
                using (var sr = XmlReader.Create(schemaPath, XmlStore.SafeReaderSettings()))
                {
                    schemas.Add("", sr);
                }

                var settings = new XmlReaderSettings
                {
                    ValidationType = ValidationType.Schema,
                    Schemas = schemas,
                    DtdProcessing = DtdProcessing.Prohibit,
                    XmlResolver = null
                };
                settings.ValidationFlags |= XmlSchemaValidationFlags.ReportValidationWarnings;

                settings.ValidationEventHandler += (sender, args) =>
                {
                    result.Errors.Add(new XsdValidationErrorItem
                    {
                        Severity = args.Severity.ToString(),
                        LineNumber = args.Exception?.LineNumber ?? 0,
                        LinePosition = args.Exception?.LinePosition ?? 0,
                        Message = args.Message
                    });
                };

                using var textReader = new StringReader(xmlContent ?? string.Empty);
                using var validator = XmlReader.Create(textReader, settings);
                while (validator.Read()) { }

                result.IsValid = result.Errors.Count == 0;
            }
            catch (XmlException xex)
            {
                result.IsValid = false;
                result.Errors.Add(new XsdValidationErrorItem
                {
                    Severity = "XmlSyntaxError",
                    LineNumber = xex.LineNumber,
                    LinePosition = xex.LinePosition,
                    Message = xex.Message
                });
            }
            catch (Exception ex)
            {
                result.IsValid = false;
                result.Errors.Add(new XsdValidationErrorItem
                {
                    Severity = "Error",
                    LineNumber = 0,
                    LinePosition = 0,
                    Message = ex.Message
                });
            }

            return result;
        }

        // ==================== 5. UPLOAD XML UPSERT (SANPHAM) ====================

        public (bool ok, string message, XsdValidationResult validation) UploadAndUpsertSanPhamXml(
            string xmlContent,
            string sourceName,
            bool alsoSyncSql)
        {
            // Bước 1: Kiểm tra hợp lệ bắt buộc theo SanPham.xsd (chặn XXE & sai cấu trúc)
            var validation = ValidateRawXml(xmlContent, "SanPham.xsd", sourceName, $"Kiểm định tệp tải lên '{sourceName}' theo SanPham.xsd");
            if (!validation.IsValid)
            {
                return (false, $"Tệp XML '{sourceName}' không hợp lệ theo lược đồ SanPham.xsd ({validation.Errors.Count} lỗi). Đã từ chối nhập dữ liệu.", validation);
            }

            int inserted = 0, updated = 0;

            try
            {
                XDocument importDoc;
                using (var sr = new StringReader(xmlContent))
                using (var xr = XmlReader.Create(sr, XmlStore.SafeReaderSettings()))
                {
                    importDoc = XDocument.Load(xr);
                }

                var incoming = importDoc.Root.Elements("SanPham").Select(SanPhamXmlService.Map).ToList();
                if (incoming.Count == 0)
                {
                    return (false, "Tệp XML hợp lệ nhưng không chứa phần tử <SanPham> nào.", validation);
                }

                // Kiểm tra độ dài trường khớp ràng buộc cột SQL Server trước khi ghi
                foreach (var sp in incoming)
                {
                    string fieldErr = SanPhamXmlService.ValidateFields(sp);
                    if (fieldErr != null)
                    {
                        return (false, $"Sản phẩm {sp.MaSP}: {fieldErr}", validation);
                    }
                }

                // Bước 2: Kiểm tra danh mục + Upsert vào App_Data/xml/SanPham.xml nguyên tử trong lock
                lock (_store.SyncRoot)
                {
                    var validCats = new HashSet<string>(
                        _store.LoadXDoc("DanhMuc.xml").Root.Elements("DanhMuc").Select(d => (string)d.Attribute("MaDM") ?? ""),
                        StringComparer.OrdinalIgnoreCase);

                    foreach (var sp in incoming)
                    {
                        if (!validCats.Contains(sp.MaDM))
                        {
                            return (false, $"Sản phẩm {sp.MaSP} tham chiếu mã danh mục '{sp.MaDM}' chưa tồn tại trong DanhMuc.xml.", validation);
                        }
                    }

                    var currentDoc = _store.LoadXDoc("SanPham.xml");
                    foreach (var sp in incoming)
                    {
                        var exist = currentDoc.Root.Elements("SanPham")
                            .FirstOrDefault(x => string.Equals((string)x.Attribute("MaSP"), sp.MaSP, StringComparison.OrdinalIgnoreCase));
                        if (exist != null)
                        {
                            var oldReviews = exist.Element("DanhSachDanhGia");
                            var replacement = SanPhamXmlService.BuildElement(sp, sp.MaSP, sp.DanhGias);
                            if (sp.DanhGias.Count == 0 && oldReviews != null && oldReviews.Elements("DanhGia").Any())
                            {
                                replacement.Element("DanhSachDanhGia")?.ReplaceWith(new XElement(oldReviews));
                            }
                            exist.ReplaceWith(replacement);
                            updated++;
                        }
                        else
                        {
                            currentDoc.Root.Add(SanPhamXmlService.BuildElement(sp, sp.MaSP, sp.DanhGias));
                            inserted++;
                        }
                    }
                    _store.SaveXDoc(currentDoc, "SanPham.xml");
                }

                // Bước 3: Upsert vào SQL Server trong SqlTransaction nếu được chọn
                string sqlNote = string.Empty;
                if (alsoSyncSql)
                {
                    using var conn = new SqlConnection(_connString);
                    conn.Open();
                    using var tx = conn.BeginTransaction();
                    try
                    {
                        foreach (var sp in incoming)
                        {
                            UpsertSanPhamSql(conn, tx, sp);
                        }
                        tx.Commit();
                        sqlNote = " và đã Upsert đồng thời vào SQL Server (SqlTransaction).";
                    }
                    catch (Exception sqlex)
                    {
                        tx.Rollback();
                        sqlNote = $" (Lưu ý: đã lưu vào XML nhưng chưa ghi được SQL Server: {sqlex.Message})";
                    }
                }

                return (true, $"Upload XML thành công từ '{sourceName}': Thêm mới {inserted} SP, Cập nhật {updated} SP{sqlNote}", validation);
            }
            catch (Exception ex)
            {
                return (false, $"Lỗi xử lý Upload XML: {ex.Message}", validation);
            }
        }

        // ==================== 6. XML -> SQL SERVER FULL SYNC (Upsert + Prune Deleted trong SqlTransaction) ====================

        public (bool ok, string message, string summaryLog) SyncAllXmlToSqlServer()
        {
            var log = new StringBuilder();
            try
            {
                XDocument dmDoc, spDoc, nvDoc, khDoc, tkDoc, hdDoc, ctDoc;

                // Chụp đồng bộ cả 7 tệp XML và lưu snapshot App_Data/sync trong cùng 1 lock nhất quán
                lock (_store.SyncRoot)
                {
                    _store.CopyDataFilesToSync(TableMap.Select(t => t.XmlFile));
                    dmDoc = _store.LoadXDoc("DanhMuc.xml");
                    spDoc = _store.LoadXDoc("SanPham.xml");
                    nvDoc = _store.LoadXDoc("NhanVien.xml");
                    khDoc = _store.LoadXDoc("KhachHang.xml");
                    tkDoc = _store.LoadXDoc("TaiKhoan.xml");
                    hdDoc = _store.LoadXDoc("HoaDon.xml");
                    ctDoc = _store.LoadXDoc("CTHoaDon.xml");
                }

                using var conn = new SqlConnection(_connString);
                conn.Open();
                using var tx = conn.BeginTransaction();
                try
                {
                    int nDm = 0, nSp = 0, nNv = 0, nKh = 0, nTk = 0, nHd = 0, nCt = 0;

                    var dmKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var spKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var nvKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var khKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var tkKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var hdKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var ctKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    // ===== PHA 1: UPSERT THEO THỨ TỰ CHA -> CON =====

                    // 1. DanhMuc
                    foreach (var x in dmDoc.Root.Elements("DanhMuc"))
                    {
                        string maDM = ((string)x.Attribute("MaDM") ?? "").Trim();
                        dmKeys.Add(maDM);
                        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.DanhMuc WHERE MaDM = @MaDM)
    UPDATE dbo.DanhMuc SET TenDM=@TenDM, MoTa=@MoTa, Icon=@Icon WHERE MaDM=@MaDM
ELSE
    INSERT INTO dbo.DanhMuc (MaDM, TenDM, MoTa, Icon) VALUES (@MaDM, @TenDM, @MoTa, @Icon)";
                        using var cmd = new SqlCommand(sql, conn, tx);
                        cmd.Parameters.AddWithValue("@MaDM", maDM);
                        cmd.Parameters.AddWithValue("@TenDM", (string)x.Element("TenDM") ?? "");
                        cmd.Parameters.AddWithValue("@MoTa", (string)x.Element("MoTa") ?? "");
                        cmd.Parameters.AddWithValue("@Icon", (string)x.Element("Icon") ?? "box");
                        cmd.ExecuteNonQuery();
                        nDm++;
                    }
                    log.AppendLine($"[1/7] DanhMuc.xml → dbo.DanhMuc: {nDm} bản ghi đã Upsert.");

                    // 2. SanPham
                    foreach (var x in spDoc.Root.Elements("SanPham"))
                    {
                        var sp = SanPhamXmlService.Map(x);
                        spKeys.Add(sp.MaSP);
                        UpsertSanPhamSql(conn, tx, sp);
                        nSp++;
                    }
                    log.AppendLine($"[2/7] SanPham.xml → dbo.SanPham: {nSp} bản ghi đã Upsert.");

                    // 3. NhanVien
                    foreach (var x in nvDoc.Root.Elements("NhanVien"))
                    {
                        string maNV = ((string)x.Attribute("MaNV") ?? "").Trim();
                        nvKeys.Add(maNV);
                        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.NhanVien WHERE MaNV = @MaNV)
    UPDATE dbo.NhanVien SET HoTen=@HoTen, GioiTinh=@GioiTinh, NgaySinh=@NgaySinh, SoDT=@SoDT, Email=@Email, ChucVu=@ChucVu, LuongCoBan=@LuongCoBan, NgayVaoLam=@NgayVaoLam WHERE MaNV=@MaNV
ELSE
    INSERT INTO dbo.NhanVien (MaNV, HoTen, GioiTinh, NgaySinh, SoDT, Email, ChucVu, LuongCoBan, NgayVaoLam)
    VALUES (@MaNV, @HoTen, @GioiTinh, @NgaySinh, @SoDT, @Email, @ChucVu, @LuongCoBan, @NgayVaoLam)";
                        using var cmd = new SqlCommand(sql, conn, tx);
                        cmd.Parameters.AddWithValue("@MaNV", maNV);
                        cmd.Parameters.AddWithValue("@HoTen", (string)x.Element("HoTen") ?? "");
                        cmd.Parameters.AddWithValue("@GioiTinh", (string)x.Element("GioiTinh") ?? "Nam");
                        cmd.Parameters.AddWithValue("@NgaySinh", ParseSqlDate((string)x.Element("NgaySinh")));
                        cmd.Parameters.AddWithValue("@SoDT", (string)x.Element("SoDT") ?? "");
                        cmd.Parameters.AddWithValue("@Email", (string)x.Element("Email") ?? "");
                        cmd.Parameters.AddWithValue("@ChucVu", (string)x.Element("ChucVu") ?? "");
                        cmd.Parameters.AddWithValue("@LuongCoBan", ParseDec((string)x.Element("LuongCoBan")));
                        cmd.Parameters.AddWithValue("@NgayVaoLam", ParseSqlDate((string)x.Element("NgayVaoLam")));
                        cmd.ExecuteNonQuery();
                        nNv++;
                    }
                    log.AppendLine($"[3/7] NhanVien.xml → dbo.NhanVien: {nNv} bản ghi đã Upsert.");

                    // 4. KhachHang
                    foreach (var x in khDoc.Root.Elements("KhachHang"))
                    {
                        string maKH = ((string)x.Attribute("MaKH") ?? "").Trim();
                        khKeys.Add(maKH);
                        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.KhachHang WHERE MaKH = @MaKH)
    UPDATE dbo.KhachHang SET HoTen=@HoTen, SoDT=@SoDT, Email=@Email, DiaChi=@DiaChi, HangThanhVien=@HangThanhVien, NgayDangKy=@NgayDangKy WHERE MaKH=@MaKH
ELSE
    INSERT INTO dbo.KhachHang (MaKH, HoTen, SoDT, Email, DiaChi, HangThanhVien, NgayDangKy)
    VALUES (@MaKH, @HoTen, @SoDT, @Email, @DiaChi, @HangThanhVien, @NgayDangKy)";
                        using var cmd = new SqlCommand(sql, conn, tx);
                        cmd.Parameters.AddWithValue("@MaKH", maKH);
                        cmd.Parameters.AddWithValue("@HoTen", (string)x.Element("HoTen") ?? "");
                        cmd.Parameters.AddWithValue("@SoDT", (string)x.Element("SoDT") ?? "");
                        cmd.Parameters.AddWithValue("@Email", (string)x.Element("Email") ?? "");
                        cmd.Parameters.AddWithValue("@DiaChi", (string)x.Element("DiaChi") ?? "");
                        cmd.Parameters.AddWithValue("@HangThanhVien", (string)x.Attribute("HangThanhVien") ?? "Thường");
                        cmd.Parameters.AddWithValue("@NgayDangKy", ParseSqlDate((string)x.Element("NgayDangKy")));
                        cmd.ExecuteNonQuery();
                        nKh++;
                    }
                    log.AppendLine($"[4/7] KhachHang.xml → dbo.KhachHang: {nKh} bản ghi đã Upsert.");

                    // 5. TaiKhoan
                    foreach (var x in tkDoc.Root.Elements("TaiKhoan"))
                    {
                        string user = ((string)x.Attribute("TenDangNhap") ?? "").Trim();
                        tkKeys.Add(user);
                        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE TenDangNhap = @TenDangNhap)
    UPDATE dbo.TaiKhoan SET MatKhau=@MatKhau, HoTenHienThi=@HoTenHienThi, VaiTro=@VaiTro, MaLienKet=@MaLienKet, TrangThai=@TrangThai WHERE TenDangNhap=@TenDangNhap
ELSE
    INSERT INTO dbo.TaiKhoan (TenDangNhap, MatKhau, HoTenHienThi, VaiTro, MaLienKet, TrangThai)
    VALUES (@TenDangNhap, @MatKhau, @HoTenHienThi, @VaiTro, @MaLienKet, @TrangThai)";
                        using var cmd = new SqlCommand(sql, conn, tx);
                        cmd.Parameters.AddWithValue("@TenDangNhap", user);
                        cmd.Parameters.AddWithValue("@MatKhau", (string)x.Element("MatKhau") ?? "");
                        cmd.Parameters.AddWithValue("@HoTenHienThi", (string)x.Element("HoTenHienThi") ?? "");
                        cmd.Parameters.AddWithValue("@VaiTro", (string)x.Attribute("VaiTro") ?? "NhanVien");
                        string mlk = (string)x.Element("MaLienKet") ?? "";
                        cmd.Parameters.AddWithValue("@MaLienKet", string.IsNullOrWhiteSpace(mlk) ? (object)DBNull.Value : mlk);
                        cmd.Parameters.AddWithValue("@TrangThai", !string.Equals((string)x.Attribute("TrangThai"), "false", StringComparison.OrdinalIgnoreCase));
                        cmd.ExecuteNonQuery();
                        nTk++;
                    }
                    log.AppendLine($"[5/7] TaiKhoan.xml → dbo.TaiKhoan: {nTk} bản ghi đã Upsert.");

                    // 6. HoaDon
                    foreach (var x in hdDoc.Root.Elements("HoaDon"))
                    {
                        string maHD = ((string)x.Attribute("MaHD") ?? "").Trim();
                        hdKeys.Add(maHD);
                        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.HoaDon WHERE MaHD = @MaHD)
    UPDATE dbo.HoaDon SET NgayLap=@NgayLap, MaKH=@MaKH, MaNV=@MaNV, PhuongThucTT=@PhuongThucTT, TrangThai=@TrangThai, TongTien=@TongTien, DiaChiGiao=@DiaChiGiao, GhiChu=@GhiChu WHERE MaHD=@MaHD
ELSE
    INSERT INTO dbo.HoaDon (MaHD, NgayLap, MaKH, MaNV, PhuongThucTT, TrangThai, TongTien, DiaChiGiao, GhiChu)
    VALUES (@MaHD, @NgayLap, @MaKH, @MaNV, @PhuongThucTT, @TrangThai, @TongTien, @DiaChiGiao, @GhiChu)";
                        using var cmd = new SqlCommand(sql, conn, tx);
                        cmd.Parameters.AddWithValue("@MaHD", maHD);
                        cmd.Parameters.AddWithValue("@NgayLap", ParseSqlDate((string)x.Element("NgayLap"), DateTime.Today));
                        cmd.Parameters.AddWithValue("@MaKH", (string)x.Attribute("MaKH") ?? "");
                        string maNV = (string)x.Attribute("MaNV") ?? "";
                        cmd.Parameters.AddWithValue("@MaNV", string.IsNullOrWhiteSpace(maNV) ? (object)DBNull.Value : maNV);
                        cmd.Parameters.AddWithValue("@PhuongThucTT", (string)x.Element("PhuongThucTT") ?? "Chuyển khoản");
                        cmd.Parameters.AddWithValue("@TrangThai", (string)x.Attribute("TrangThai") ?? "Chờ xác nhận");
                        cmd.Parameters.AddWithValue("@TongTien", ParseDec((string)x.Element("TongTien")));
                        cmd.Parameters.AddWithValue("@DiaChiGiao", (string)x.Element("DiaChiGiao") ?? "");
                        cmd.Parameters.AddWithValue("@GhiChu", (string)x.Element("GhiChu") ?? "");
                        cmd.ExecuteNonQuery();
                        nHd++;
                    }
                    log.AppendLine($"[6/7] HoaDon.xml → dbo.HoaDon: {nHd} bản ghi đã Upsert.");

                    // 7. CTHoaDon
                    foreach (var x in ctDoc.Root.Elements("CTHoaDon"))
                    {
                        string maHD = ((string)x.Attribute("MaHD") ?? "").Trim();
                        string maSP = ((string)x.Attribute("MaSP") ?? "").Trim();
                        ctKeys.Add($"{maHD}|{maSP}");
                        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.CTHoaDon WHERE MaHD = @MaHD AND MaSP = @MaSP)
    UPDATE dbo.CTHoaDon SET SoLuong=@SoLuong, DonGiaBan=@DonGiaBan, ThanhTien=@ThanhTien WHERE MaHD=@MaHD AND MaSP=@MaSP
ELSE
    INSERT INTO dbo.CTHoaDon (MaHD, MaSP, SoLuong, DonGiaBan, ThanhTien)
    VALUES (@MaHD, @MaSP, @SoLuong, @DonGiaBan, @ThanhTien)";
                        using var cmd = new SqlCommand(sql, conn, tx);
                        cmd.Parameters.AddWithValue("@MaHD", maHD);
                        cmd.Parameters.AddWithValue("@MaSP", maSP);
                        cmd.Parameters.AddWithValue("@SoLuong", int.TryParse((string)x.Element("SoLuong"), out var sl) ? sl : 1);
                        cmd.Parameters.AddWithValue("@DonGiaBan", ParseDec((string)x.Element("DonGiaBan")));
                        cmd.Parameters.AddWithValue("@ThanhTien", ParseDec((string)x.Element("ThanhTien")));
                        cmd.ExecuteNonQuery();
                        nCt++;
                    }
                    log.AppendLine($"[7/7] CTHoaDon.xml → dbo.CTHoaDon: {nCt} bản ghi đã Upsert.");

                    // ===== PHA 2: ĐỒNG BỘ XÓA (PRUNE) BẢN GHI ĐÃ BỊ GỠ KHỎI XML THEO THỨ TỰ CON -> CHA =====
                    int dCt = PruneDeletedOrderLines(conn, tx, ctKeys);
                    int dHd = PruneDeletedSingleKey(conn, tx, "HoaDon", "MaHD", hdKeys);
                    int dTk = PruneDeletedSingleKey(conn, tx, "TaiKhoan", "TenDangNhap", tkKeys);
                    int dKh = PruneDeletedSingleKey(conn, tx, "KhachHang", "MaKH", khKeys);
                    int dNv = PruneDeletedSingleKey(conn, tx, "NhanVien", "MaNV", nvKeys);
                    int dSp = PruneDeletedSingleKey(conn, tx, "SanPham", "MaSP", spKeys);
                    int dDm = PruneDeletedSingleKey(conn, tx, "DanhMuc", "MaDM", dmKeys);

                    int totalDeleted = dCt + dHd + dTk + dKh + dNv + dSp + dDm;
                    if (totalDeleted > 0)
                    {
                        log.AppendLine($"[Prune] Đã dọn bản ghi đã xóa khỏi XML (con→cha): CTHĐ={dCt}, HĐ={dHd}, TK={dTk}, KH={dKh}, NV={dNv}, SP={dSp}, DM={dDm}.");
                    }
                    else
                    {
                        log.AppendLine("[Prune] Không có bản ghi dư thừa cần xóa ở SQL Server.");
                    }

                    tx.Commit();
                    log.AppendLine("==> COMMIT SqlTransaction thành công toàn bộ 7 bảng!");
                    string delNote = totalDeleted > 0 ? $" (đã dọn {totalDeleted} bản ghi đã xóa)" : string.Empty;
                    return (true, $"Đồng bộ XML → SQL Server thành công (SqlTransaction): {nDm} DM, {nSp} SP, {nNv} NV, {nKh} KH, {nTk} TK, {nHd} HĐ, {nCt} CTHĐ{delNote}.", log.ToString());
                }
                catch (Exception innerEx)
                {
                    tx.Rollback();
                    log.AppendLine($"==> ROLLBACK SqlTransaction do lỗi: {innerEx.Message}");
                    return (false, $"Đồng bộ thất bại (đã Rollback an toàn): {innerEx.Message}", log.ToString());
                }
            }
            catch (Exception ex)
            {
                return (false, $"Không thể kết nối SQL Server để đồng bộ: {ex.Message}", ex.Message);
            }
        }

        private static int PruneDeletedSingleKey(SqlConnection conn, SqlTransaction tx, string tableName, string keyColumn, HashSet<string> validXmlKeys)
        {
            var existingKeys = new List<string>();
            using (var cmd = new SqlCommand($"SELECT {keyColumn} FROM dbo.{tableName}", conn, tx))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    existingKeys.Add(rd.GetString(0));
                }
            }

            int deleted = 0;
            foreach (var key in existingKeys)
            {
                if (!validXmlKeys.Contains(key))
                {
                    using var delCmd = new SqlCommand($"DELETE FROM dbo.{tableName} WHERE {keyColumn} = @Key", conn, tx);
                    delCmd.Parameters.AddWithValue("@Key", key);
                    deleted += delCmd.ExecuteNonQuery();
                }
            }

            return deleted;
        }

        private static int PruneDeletedOrderLines(SqlConnection conn, SqlTransaction tx, HashSet<string> validCompositeKeys)
        {
            var existingPairs = new List<(string MaHD, string MaSP)>();
            using (var cmd = new SqlCommand("SELECT MaHD, MaSP FROM dbo.CTHoaDon", conn, tx))
            using (var rd = cmd.ExecuteReader())
            {
                while (rd.Read())
                {
                    existingPairs.Add((rd.GetString(0), rd.GetString(1)));
                }
            }

            int deleted = 0;
            foreach (var (maHD, maSP) in existingPairs)
            {
                if (!validCompositeKeys.Contains($"{maHD}|{maSP}"))
                {
                    using var delCmd = new SqlCommand("DELETE FROM dbo.CTHoaDon WHERE MaHD = @MaHD AND MaSP = @MaSP", conn, tx);
                    delCmd.Parameters.AddWithValue("@MaHD", maHD);
                    delCmd.Parameters.AddWithValue("@MaSP", maSP);
                    deleted += delCmd.ExecuteNonQuery();
                }
            }

            return deleted;
        }

        private static void UpsertSanPhamSql(SqlConnection conn, SqlTransaction tx, SanPhamModel sp)
        {
            const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.SanPham WHERE MaSP = @MaSP)
    UPDATE dbo.SanPham
    SET TenSP=@TenSP, MaDM=@MaDM, HangSX=@HangSX, DonGia=@DonGia, GiaGoc=@GiaGoc,
        SoLuongTon=@SoLuongTon, BaoHanhThang=@BaoHanhThang, ThongSoKyThuat=@ThongSoKyThuat,
        MoTa=@MoTa, HinhAnh=@HinhAnh, NoiBat=@NoiBat
    WHERE MaSP=@MaSP
ELSE
    INSERT INTO dbo.SanPham (MaSP, TenSP, MaDM, HangSX, DonGia, GiaGoc, SoLuongTon, BaoHanhThang, ThongSoKyThuat, MoTa, HinhAnh, NoiBat)
    VALUES (@MaSP, @TenSP, @MaDM, @HangSX, @DonGia, @GiaGoc, @SoLuongTon, @BaoHanhThang, @ThongSoKyThuat, @MoTa, @HinhAnh, @NoiBat)";

            decimal donGia = Math.Round(sp.DonGia, 0, MidpointRounding.AwayFromZero);
            decimal giaGocRaw = Math.Round(sp.GiaGoc, 0, MidpointRounding.AwayFromZero);
            decimal giaGoc = giaGocRaw < donGia ? donGia : giaGocRaw;

            using var cmd = new SqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("@MaSP", sp.MaSP);
            cmd.Parameters.AddWithValue("@TenSP", sp.TenSP);
            cmd.Parameters.AddWithValue("@MaDM", sp.MaDM);
            cmd.Parameters.AddWithValue("@HangSX", sp.HangSX);
            cmd.Parameters.AddWithValue("@DonGia", donGia);
            cmd.Parameters.AddWithValue("@GiaGoc", giaGoc);
            cmd.Parameters.AddWithValue("@SoLuongTon", sp.SoLuongTon);
            cmd.Parameters.AddWithValue("@BaoHanhThang", sp.BaoHanhThang);
            cmd.Parameters.AddWithValue("@ThongSoKyThuat", sp.ThongSoKyThuat ?? "");
            cmd.Parameters.AddWithValue("@MoTa", sp.MoTa ?? "");
            cmd.Parameters.AddWithValue("@HinhAnh", sp.HinhAnh ?? "");
            cmd.Parameters.AddWithValue("@NoiBat", sp.NoiBat);
            cmd.ExecuteNonQuery();
        }

        private static string PrettyFormatXml(string rawXml)
        {
            XDocument doc;
            using (var sr = new StringReader(rawXml))
            using (var xr = XmlReader.Create(sr, XmlStore.SafeReaderSettings()))
            {
                doc = XDocument.Load(xr);
            }

            using var ms = new MemoryStream();
            using (var writer = XmlWriter.Create(ms, new XmlWriterSettings
            {
                Indent = true,
                Encoding = new UTF8Encoding(false)
            }))
            {
                doc.Save(writer);
            }
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        private static string AddLineNumbers(string text)
        {
            var lines = (text ?? string.Empty).Replace("\r\n", "\n").Split('\n');
            var sb = new StringBuilder();
            for (int i = 0; i < lines.Length; i++)
            {
                sb.Append($"{(i + 1),3} | {lines[i]}\n");
            }
            return sb.ToString();
        }

        private static decimal ParseDec(string s) =>
            decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0;

        private static object ParseSqlDate(string s, DateTime? fallback = null)
        {
            if (DateTime.TryParseExact((s ?? string.Empty).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dtExact))
                return dtExact.Date;
            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                return dt.Date;
            return fallback.HasValue ? (object)fallback.Value.Date : DBNull.Value;
        }
    }
}
