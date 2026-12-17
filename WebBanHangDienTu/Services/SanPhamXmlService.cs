using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Quản lý Sản phẩm điện tử trên SanPham.xml sử dụng kết hợp XDocument (CRUD, SortByCode, Điều hướng Trước/Sau)
    /// và XmlDocument DOM (Thêm đánh giá khách hàng dạng nút con).
    /// Luôn giữ đúng thứ tự phần tử &lt;xs:sequence&gt; của Schemas/SanPham.xsd và ràng buộc độ dài cột SQL Server.
    /// </summary>
    public class SanPhamXmlService
    {
        private const string FileName = "SanPham.xml";
        private static readonly Regex MaSpRegex = new Regex(@"^SP[0-9]{2,5}$", RegexOptions.Compiled);
        private static readonly Regex MaDmRegex = new Regex(@"^DM[0-9]{2,4}$", RegexOptions.Compiled);

        private readonly XmlStore _store;
        private readonly DanhMucXmlService _danhMucService;

        public SanPhamXmlService(XmlStore store, DanhMucXmlService danhMucService)
        {
            _store = store;
            _danhMucService = danhMucService;
        }

        public List<SanPhamModel> GetAll()
        {
            lock (_store.SyncRoot)
            {
                var catMap = _danhMucService.GetAllDanhMuc()
                    .ToDictionary(c => c.MaDM, c => c.TenDM, StringComparer.OrdinalIgnoreCase);
                var doc = _store.LoadXDoc(FileName);
                var list = new List<SanPhamModel>();

                foreach (var x in doc.Root?.Elements("SanPham") ?? Enumerable.Empty<XElement>())
                {
                    var item = Map(x);
                    if (catMap.TryGetValue(item.MaDM, out var tenDm))
                    {
                        item.TenDM = tenDm;
                    }
                    list.Add(item);
                }

                return list;
            }
        }

        public SanPhamModel GetById(string maSP)
        {
            if (string.IsNullOrWhiteSpace(maSP)) return null;
            return GetAll().FirstOrDefault(s => string.Equals(s.MaSP, maSP.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public string GenerateNextCode()
        {
            var all = GetAll();
            int max = 0;
            foreach (var sp in all)
            {
                var m = Regex.Match(sp.MaSP ?? string.Empty, @"(\d+)$");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int num) && num > max)
                {
                    max = num;
                }
            }
            return $"SP{(max + 1):D2}";
        }

        public static string ValidateFields(SanPhamModel m)
        {
            if (m == null) return "Dữ liệu sản phẩm trống.";
            if (string.IsNullOrWhiteSpace(m.MaSP)) return "Mã sản phẩm không được để trống.";

            string maSP = XmlStore.SanitizeXmlText(m.MaSP.Trim().ToUpperInvariant());
            if (!MaSpRegex.IsMatch(maSP))
                return "Mã sản phẩm phải đúng định dạng XSD: SP theo sau là 2–5 chữ số (ví dụ: SP17).";

            if (string.IsNullOrWhiteSpace(m.MaDM)) return "Danh mục không được để trống.";
            string maDM = XmlStore.SanitizeXmlText(m.MaDM.Trim().ToUpperInvariant());
            if (!MaDmRegex.IsMatch(maDM))
                return "Mã danh mục phải đúng định dạng XSD: DM theo sau là 2–4 chữ số (ví dụ: DM01).";

            if (string.IsNullOrWhiteSpace(m.TenSP)) return "Tên sản phẩm không được để trống.";
            if (XmlStore.SanitizeXmlText(m.TenSP.Trim()).Length > 150)
                return "Tên sản phẩm không được vượt quá 150 ký tự.";

            if (string.IsNullOrWhiteSpace(m.HangSX)) return "Hãng sản xuất không được để trống.";
            if (XmlStore.SanitizeXmlText(m.HangSX.Trim()).Length > 80)
                return "Hãng sản xuất không được vượt quá 80 ký tự.";

            if (m.DonGia < 0 || m.GiaGoc < 0) return "Đơn giá không được âm.";
            if (m.DonGia > 999_999_999_999_999m || m.GiaGoc > 999_999_999_999_999m)
                return "Đơn giá vượt quá giới hạn cho phép.";

            if (m.SoLuongTon < 0) return "Số lượng tồn kho không được âm.";
            if (m.BaoHanhThang < 0) return "Thời gian bảo hành không được âm.";

            if (XmlStore.SanitizeXmlText((m.ThongSoKyThuat ?? string.Empty).Trim()).Length > 500)
                return "Thông số kỹ thuật không được vượt quá 500 ký tự.";

            if (XmlStore.SanitizeXmlText((m.MoTa ?? string.Empty).Trim()).Length > 1000)
                return "Mô tả sản phẩm không được vượt quá 1000 ký tự.";

            string safeImg = VietnameseHelper.SafeImage(m.HinhAnh, maDM);
            if (safeImg.Length > 255)
                return "Đường dẫn hình ảnh không được vượt quá 255 ký tự.";

            return null;
        }

        public (bool ok, string message) Add(SanPhamModel model)
        {
            string err = ValidateFields(model);
            if (err != null) return (false, err);

            string maSP = XmlStore.SanitizeXmlText(model.MaSP.Trim().ToUpperInvariant());
            string maDM = XmlStore.SanitizeXmlText(model.MaDM.Trim().ToUpperInvariant());

            lock (_store.SyncRoot)
            {
                bool validCat = _danhMucService.GetAllDanhMuc()
                    .Any(c => string.Equals(c.MaDM, maDM, StringComparison.OrdinalIgnoreCase));
                if (!validCat) return (false, $"Mã danh mục '{maDM}' không tồn tại trong DanhMuc.xml.");

                var doc = _store.LoadXDoc(FileName);
                bool exists = doc.Root.Elements("SanPham")
                    .Any(x => string.Equals((string)x.Attribute("MaSP"), maSP, StringComparison.OrdinalIgnoreCase));
                if (exists) return (false, $"Mã sản phẩm '{maSP}' đã tồn tại.");

                var elem = BuildElement(model, maSP, new List<DanhGiaModel>());
                doc.Root.Add(elem);
                _store.SaveXDoc(doc, FileName);
                return (true, $"Đã thêm sản phẩm mới {maSP} — {model.TenSP.Trim()} vào SanPham.xml.");
            }
        }

        public (bool ok, string message) Update(SanPhamModel model)
        {
            string err = ValidateFields(model);
            if (err != null) return (false, err);

            string maSP = XmlStore.SanitizeXmlText(model.MaSP.Trim().ToUpperInvariant());
            string maDM = XmlStore.SanitizeXmlText(model.MaDM.Trim().ToUpperInvariant());

            lock (_store.SyncRoot)
            {
                bool validCat = _danhMucService.GetAllDanhMuc()
                    .Any(c => string.Equals(c.MaDM, maDM, StringComparison.OrdinalIgnoreCase));
                if (!validCat) return (false, $"Mã danh mục '{maDM}' không tồn tại trong DanhMuc.xml.");

                var doc = _store.LoadXDoc(FileName);
                var existing = doc.Root.Elements("SanPham")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaSP"), maSP, StringComparison.OrdinalIgnoreCase));
                if (existing == null) return (false, $"Không tìm thấy sản phẩm '{maSP}' để cập nhật.");

                // Dựng lại toàn bộ phần tử theo đúng thứ tự <xs:sequence> của Schemas/SanPham.xsd, bảo toàn đánh giá cũ
                var preservedReviews = Map(existing).DanhGias;
                existing.ReplaceWith(BuildElement(model, maSP, preservedReviews));

                _store.SaveXDoc(doc, FileName);
                return (true, $"Đã cập nhật sản phẩm {maSP} — {model.TenSP.Trim()} bằng XDocument.");
            }
        }

        public (bool ok, string message) Delete(string maSP)
        {
            if (string.IsNullOrWhiteSpace(maSP)) return (false, "Mã sản phẩm không hợp lệ.");

            string code = maSP.Trim();
            lock (_store.SyncRoot)
            {
                var ctDoc = _store.LoadXDoc("CTHoaDon.xml");
                bool referenced = ctDoc.Root?.Elements("CTHoaDon")
                    .Any(c => string.Equals((string)c.Attribute("MaSP"), code, StringComparison.OrdinalIgnoreCase)) ?? false;
                if (referenced)
                    return (false, $"Không thể xóa sản phẩm '{code}' vì đã phát sinh trong hóa đơn bán hàng (CTHoaDon.xml).");

                var doc = _store.LoadXDoc(FileName);
                var existing = doc.Root.Elements("SanPham")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaSP"), code, StringComparison.OrdinalIgnoreCase));
                if (existing == null) return (false, $"Không tìm thấy sản phẩm '{code}'.");

                existing.Remove();
                _store.SaveXDoc(doc, FileName);
                return (true, $"Đã xóa sản phẩm '{code}' khỏi SanPham.xml.");
            }
        }

        /// <summary>
        /// Sắp xếp lại toàn bộ phần tử &lt;SanPham&gt; trong SanPham.xml theo mã tăng dần (SortByCode — kỹ thuật XDocument).
        /// </summary>
        public int SortByCode()
        {
            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc(FileName);
                var sorted = doc.Root.Elements("SanPham")
                    .OrderBy(e => ExtractNumber((string)e.Attribute("MaSP")))
                    .ThenBy(e => (string)e.Attribute("MaSP"), StringComparer.OrdinalIgnoreCase)
                    .ToList();

                doc.Root.ReplaceNodes(sorted);
                _store.SaveXDoc(doc, FileName);
                return sorted.Count;
            }
        }

        /// <summary>
        /// Thêm đánh giá sao của khách hàng bằng XmlDocument DOM (CreateElement, SetAttribute, AppendChild).
        /// </summary>
        public (bool ok, string message) AddReviewDom(string maSP, string nguoiDanhGia, int sao, string noiDung)
        {
            if (string.IsNullOrWhiteSpace(maSP)) return (false, "Thiếu mã sản phẩm.");
            if (string.IsNullOrWhiteSpace(nguoiDanhGia) || string.IsNullOrWhiteSpace(noiDung))
                return (false, "Vui lòng nhập đầy đủ tên người đánh giá và nội dung nhận xét.");

            string author = XmlStore.SanitizeXmlText(nguoiDanhGia.Trim());
            string content = XmlStore.SanitizeXmlText(noiDung.Trim());
            if (author.Length == 0 || content.Length == 0)
                return (false, "Tên người đánh giá và nội dung nhận xét không hợp lệ.");
            if (author.Length > 100) return (false, "Tên người đánh giá không được vượt quá 100 ký tự.");
            if (content.Length > 1000) return (false, "Nội dung đánh giá không được vượt quá 1000 ký tự.");

            sao = Math.Max(1, Math.Min(5, sao));

            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXmlDoc(FileName);
                XmlNode spNode = null;
                foreach (XmlNode node in doc.SelectNodes("/DanhSachSanPham/SanPham"))
                {
                    if (string.Equals(node.Attributes?["MaSP"]?.Value, maSP.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        spNode = node;
                        break;
                    }
                }

                if (spNode == null) return (false, $"Không tìm thấy sản phẩm '{maSP}'.");

                XmlNode listNode = spNode.SelectSingleNode("DanhSachDanhGia");
                if (listNode == null)
                {
                    listNode = doc.CreateElement("DanhSachDanhGia");
                    spNode.AppendChild(listNode);
                }

                XmlElement dgEl = doc.CreateElement("DanhGia");
                dgEl.SetAttribute("Sao", sao.ToString(CultureInfo.InvariantCulture));
                dgEl.SetAttribute("Ngay", DateTime.Today.ToString("yyyy-MM-dd"));

                XmlElement authorEl = doc.CreateElement("NguoiDanhGia");
                authorEl.InnerText = author;
                dgEl.AppendChild(authorEl);

                XmlElement contentEl = doc.CreateElement("NoiDung");
                contentEl.InnerText = content;
                dgEl.AppendChild(contentEl);

                listNode.AppendChild(dgEl);
                _store.SaveXmlDoc(doc, FileName);

                return (true, $"Cảm ơn {author}! Đánh giá {sao}★ đã được lưu vào SanPham.xml bằng XmlDocument DOM.");
            }
        }

        public bool AdjustStock(string maSP, int delta)
        {
            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc(FileName);
                var sp = doc.Root.Elements("SanPham")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaSP"), maSP, StringComparison.OrdinalIgnoreCase));
                if (sp == null) return false;

                int current = int.TryParse((string)sp.Element("SoLuongTon"), out var t) ? t : 0;
                long updated = (long)current + delta;
                if (updated < 0 || updated > int.MaxValue) return false;

                sp.SetElementValue("SoLuongTon", updated.ToString(CultureInfo.InvariantCulture));
                _store.SaveXDoc(doc, FileName);
                return true;
            }
        }

        public static XElement BuildElement(SanPhamModel model, string maSP, IEnumerable<DanhGiaModel> reviews)
        {
            decimal donGia = Math.Round(model.DonGia, 0, MidpointRounding.AwayFromZero);
            decimal giaGocRaw = Math.Round(model.GiaGoc, 0, MidpointRounding.AwayFromZero);
            decimal giaGoc = giaGocRaw < donGia ? donGia : giaGocRaw;
            string safeMaDM = XmlStore.SanitizeXmlText(model.MaDM.Trim().ToUpperInvariant());
            var reviewNodes = (reviews ?? Enumerable.Empty<DanhGiaModel>()).Select(dg =>
            {
                string ngay = DateTime.TryParseExact((dg.Ngay ?? string.Empty).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                    ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                string author = XmlStore.SanitizeXmlText((dg.NguoiDanhGia ?? "Khách hàng").Trim());
                string content = XmlStore.SanitizeXmlText((dg.NoiDung ?? string.Empty).Trim());
                if (string.IsNullOrEmpty(author)) author = "Khách hàng";
                if (string.IsNullOrEmpty(content)) content = "-";

                return new XElement("DanhGia",
                    new XAttribute("Sao", Math.Max(1, Math.Min(5, dg.Sao))),
                    new XAttribute("Ngay", ngay),
                    new XElement("NguoiDanhGia", author),
                    new XElement("NoiDung", content));
            });

            return new XElement("SanPham",
                new XAttribute("MaSP", XmlStore.SanitizeXmlText(maSP.Trim().ToUpperInvariant())),
                new XAttribute("MaDM", safeMaDM),
                new XAttribute("NoiBat", model.NoiBat ? "true" : "false"),
                new XElement("TenSP", XmlStore.SanitizeXmlText(model.TenSP.Trim())),
                new XElement("HangSX", XmlStore.SanitizeXmlText(model.HangSX.Trim())),
                new XElement("DonGia", donGia.ToString(CultureInfo.InvariantCulture)),
                new XElement("GiaGoc", giaGoc.ToString(CultureInfo.InvariantCulture)),
                new XElement("SoLuongTon", model.SoLuongTon.ToString(CultureInfo.InvariantCulture)),
                new XElement("BaoHanhThang", model.BaoHanhThang.ToString(CultureInfo.InvariantCulture)),
                new XElement("ThongSoKyThuat", XmlStore.SanitizeXmlText((model.ThongSoKyThuat ?? string.Empty).Trim())),
                new XElement("MoTa", XmlStore.SanitizeXmlText((model.MoTa ?? string.Empty).Trim())),
                new XElement("HinhAnh", XmlStore.SanitizeXmlText(VietnameseHelper.SafeImage(model.HinhAnh, safeMaDM))),
                new XElement("DanhSachDanhGia", reviewNodes));
        }

        public static SanPhamModel Map(XElement x)
        {
            string maDM = (string)x.Attribute("MaDM") ?? string.Empty;
            var model = new SanPhamModel
            {
                MaSP = (string)x.Attribute("MaSP") ?? string.Empty,
                MaDM = maDM,
                NoiBat = string.Equals((string)x.Attribute("NoiBat"), "true", StringComparison.OrdinalIgnoreCase),
                TenSP = (string)x.Element("TenSP") ?? string.Empty,
                HangSX = (string)x.Element("HangSX") ?? string.Empty,
                DonGia = decimal.TryParse((string)x.Element("DonGia"), NumberStyles.Any, CultureInfo.InvariantCulture, out var dg) ? dg : 0,
                GiaGoc = decimal.TryParse((string)x.Element("GiaGoc"), NumberStyles.Any, CultureInfo.InvariantCulture, out var gg) ? gg : 0,
                SoLuongTon = int.TryParse((string)x.Element("SoLuongTon"), out var ton) ? ton : 0,
                BaoHanhThang = int.TryParse((string)x.Element("BaoHanhThang"), out var bh) ? bh : 12,
                ThongSoKyThuat = (string)x.Element("ThongSoKyThuat") ?? string.Empty,
                MoTa = (string)x.Element("MoTa") ?? string.Empty,
                HinhAnh = VietnameseHelper.SafeImage((string)x.Element("HinhAnh"), maDM),
                DanhGias = new List<DanhGiaModel>()
            };

            var dgList = x.Element("DanhSachDanhGia")?.Elements("DanhGia");
            if (dgList != null)
            {
                foreach (var d in dgList)
                {
                    model.DanhGias.Add(new DanhGiaModel
                    {
                        Sao = int.TryParse((string)d.Attribute("Sao"), out var s) ? s : 5,
                        Ngay = (string)d.Attribute("Ngay") ?? string.Empty,
                        NguoiDanhGia = (string)d.Element("NguoiDanhGia") ?? string.Empty,
                        NoiDung = (string)d.Element("NoiDung") ?? string.Empty
                    });
                }
            }

            return model;
        }

        private static int ExtractNumber(string code)
        {
            var m = Regex.Match(code ?? string.Empty, @"(\d+)$");
            return m.Success && int.TryParse(m.Groups[1].Value, out int n) ? n : int.MaxValue;
        }
    }
}
