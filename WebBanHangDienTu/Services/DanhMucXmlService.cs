using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Quản lý CRUD cho DanhMuc.xml, NhanVien.xml, KhachHang.xml bằng XDocument (LINQ to XML).
    /// Tuân thủ chặt chẽ thứ tự thẻ &lt;xs:sequence&gt; của XSD (NhanVien.xsd) và ràng buộc độ dài/kiểu cột SQL Server.
    /// </summary>
    public class DanhMucXmlService
    {
        private static readonly Regex MaDmRegex = new Regex(@"^DM[0-9]{2,4}$", RegexOptions.Compiled);
        private static readonly Regex MaNvRegex = new Regex(@"^NV[0-9]{2,5}$", RegexOptions.Compiled);
        private static readonly Regex MaKhRegex = new Regex(@"^KH[0-9]{2,5}$", RegexOptions.Compiled);
        private static readonly Regex PhoneRegex = new Regex(@"^0[0-9]{8,11}$", RegexOptions.Compiled);

        private static readonly HashSet<string> AllowedGenders = new HashSet<string>(StringComparer.Ordinal)
        {
            "Nam", "Nữ", "Khác"
        };

        private static readonly HashSet<string> AllowedTiers = new HashSet<string>(StringComparer.Ordinal)
        {
            "VIP", "Thân thiết", "Thường"
        };

        private readonly XmlStore _store;

        public DanhMucXmlService(XmlStore store)
        {
            _store = store;
        }

        // ==================== DANH MỤC ====================

        public List<DanhMucModel> GetAllDanhMuc()
        {
            var doc = _store.LoadXDoc("DanhMuc.xml");
            return doc.Root?.Elements("DanhMuc")
                .Select(x => new DanhMucModel
                {
                    MaDM = (string)x.Attribute("MaDM") ?? string.Empty,
                    TenDM = (string)x.Element("TenDM") ?? string.Empty,
                    MoTa = (string)x.Element("MoTa") ?? string.Empty,
                    Icon = (string)x.Element("Icon") ?? "box"
                })
                .OrderBy(c => c.MaDM, StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<DanhMucModel>();
        }

        public (bool ok, string message) SaveDanhMuc(DanhMucModel m, bool isUpdate)
        {
            if (m == null) return (false, "Dữ liệu danh mục trống.");
            if (string.IsNullOrWhiteSpace(m.MaDM) || string.IsNullOrWhiteSpace(m.TenDM))
                return (false, "Mã danh mục và tên danh mục không được để trống.");

            string code = XmlStore.SanitizeXmlText(m.MaDM.Trim().ToUpperInvariant());
            if (!MaDmRegex.IsMatch(code))
                return (false, "Mã danh mục phải theo định dạng DM01, DM02... (DM + 2–4 chữ số).");

            string tenDM = XmlStore.SanitizeXmlText(m.TenDM.Trim());
            if (tenDM.Length > 100)
                return (false, "Tên danh mục không được vượt quá 100 ký tự.");

            string moTa = XmlStore.SanitizeXmlText((m.MoTa ?? string.Empty).Trim());
            if (moTa.Length > 300)
                return (false, "Mô tả danh mục không được vượt quá 300 ký tự.");

            string icon = XmlStore.SanitizeXmlText(string.IsNullOrWhiteSpace(m.Icon) ? "box" : m.Icon.Trim());
            if (icon.Length > 50)
                return (false, "Tên biểu tượng (Icon) không được vượt quá 50 ký tự.");

            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc("DanhMuc.xml");
                var existing = doc.Root.Elements("DanhMuc")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaDM"), code, StringComparison.OrdinalIgnoreCase));

                var elem = new XElement("DanhMuc",
                    new XAttribute("MaDM", code),
                    new XElement("TenDM", tenDM),
                    new XElement("MoTa", moTa),
                    new XElement("Icon", icon));

                if (!isUpdate)
                {
                    if (existing != null) return (false, $"Danh mục '{code}' đã tồn tại.");
                    doc.Root.Add(elem);
                    _store.SaveXDoc(doc, "DanhMuc.xml");
                    return (true, $"Đã thêm danh mục {code} — {tenDM}.");
                }

                if (existing == null) return (false, $"Không tìm thấy danh mục '{code}'.");
                existing.ReplaceWith(elem);
                _store.SaveXDoc(doc, "DanhMuc.xml");
                return (true, $"Đã cập nhật danh mục {code}.");
            }
        }

        public (bool ok, string message) DeleteDanhMuc(string maDM)
        {
            if (string.IsNullOrWhiteSpace(maDM))
                return (false, "Mã danh mục không hợp lệ.");

            string code = maDM.Trim();
            lock (_store.SyncRoot)
            {
                var spDoc = _store.LoadXDoc("SanPham.xml");
                if (spDoc.Root.Elements("SanPham").Any(x => string.Equals((string)x.Attribute("MaDM"), code, StringComparison.OrdinalIgnoreCase)))
                    return (false, $"Không thể xóa danh mục '{code}' vì đang có sản phẩm thuộc danh mục này.");

                var doc = _store.LoadXDoc("DanhMuc.xml");
                var existing = doc.Root.Elements("DanhMuc")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaDM"), code, StringComparison.OrdinalIgnoreCase));
                if (existing == null) return (false, $"Không tìm thấy danh mục '{code}'.");

                existing.Remove();
                _store.SaveXDoc(doc, "DanhMuc.xml");
                return (true, $"Đã xóa danh mục '{code}'.");
            }
        }

        // ==================== NHÂN VIÊN ====================

        public List<NhanVienModel> GetAllNhanVien()
        {
            var doc = _store.LoadXDoc("NhanVien.xml");
            return doc.Root?.Elements("NhanVien")
                .Select(x => new NhanVienModel
                {
                    MaNV = (string)x.Attribute("MaNV") ?? string.Empty,
                    HoTen = (string)x.Element("HoTen") ?? string.Empty,
                    GioiTinh = (string)x.Element("GioiTinh") ?? "Nam",
                    NgaySinh = (string)x.Element("NgaySinh") ?? string.Empty,
                    SoDT = (string)x.Element("SoDT") ?? string.Empty,
                    Email = (string)x.Element("Email") ?? string.Empty,
                    ChucVu = (string)x.Element("ChucVu") ?? string.Empty,
                    LuongCoBan = decimal.TryParse((string)x.Element("LuongCoBan"), NumberStyles.Any, CultureInfo.InvariantCulture, out var l) ? l : 0,
                    NgayVaoLam = (string)x.Element("NgayVaoLam") ?? string.Empty
                })
                .OrderBy(n => n.MaNV, StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<NhanVienModel>();
        }

        public (bool ok, string message) SaveNhanVien(NhanVienModel m, bool isUpdate)
        {
            if (m == null) return (false, "Dữ liệu nhân viên trống.");
            if (string.IsNullOrWhiteSpace(m.MaNV) || string.IsNullOrWhiteSpace(m.HoTen) || string.IsNullOrWhiteSpace(m.SoDT))
                return (false, "Mã NV, Họ tên và Số điện thoại không được để trống.");

            string code = XmlStore.SanitizeXmlText(m.MaNV.Trim().ToUpperInvariant());
            if (!MaNvRegex.IsMatch(code))
                return (false, "Mã nhân viên phải đúng định dạng XSD: NV01, NV02... (NV + 2–5 chữ số).");

            string hoTen = XmlStore.SanitizeXmlText(m.HoTen.Trim());
            if (hoTen.Length > 100)
                return (false, "Họ tên nhân viên không được vượt quá 100 ký tự.");

            string gt = string.IsNullOrWhiteSpace(m.GioiTinh) ? "Nam" : m.GioiTinh.Trim();
            if (!AllowedGenders.Contains(gt))
                return (false, "Giới tính phải là 'Nam', 'Nữ' hoặc 'Khác' theo lược đồ NhanVien.xsd.");

            string soDT = XmlStore.SanitizeXmlText(m.SoDT.Trim());
            if (!PhoneRegex.IsMatch(soDT))
                return (false, "Số điện thoại phải đúng định dạng XSD: bắt đầu bằng số 0 và gồm 9–12 chữ số (ví dụ: 0905112233).");

            string email = XmlStore.SanitizeXmlText((m.Email ?? string.Empty).Trim());
            if (email.Length > 100)
                return (false, "Email nhân viên không được vượt quá 100 ký tự.");

            string chucVu = XmlStore.SanitizeXmlText(string.IsNullOrWhiteSpace(m.ChucVu) ? "Nhân viên bán hàng" : m.ChucVu.Trim());
            if (chucVu.Length > 60)
                return (false, "Chức vụ không được vượt quá 60 ký tự.");

            if (m.LuongCoBan < 0 || m.LuongCoBan > 999_999_999_999_999m)
                return (false, "Lương cơ bản phải là số không âm hợp lệ.");

            if (!TryNormalizeIsoDate(m.NgaySinh, "1998-01-01", out string ngaySinh))
                return (false, "Ngày sinh phải đúng định dạng chuẩn XSD yyyy-MM-dd (ví dụ: 1998-09-22).");

            if (!TryNormalizeIsoDate(m.NgayVaoLam, DateTime.Today.ToString("yyyy-MM-dd"), out string ngayVaoLam))
                return (false, "Ngày vào làm phải đúng định dạng chuẩn XSD yyyy-MM-dd (ví dụ: 2026-03-01).");

            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc("NhanVien.xml");
                var existing = doc.Root.Elements("NhanVien")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaNV"), code, StringComparison.OrdinalIgnoreCase));

                // Luôn dựng phần tử theo đúng thứ tự <xs:sequence> của Schemas/NhanVien.xsd
                var elem = new XElement("NhanVien",
                    new XAttribute("MaNV", code),
                    new XElement("HoTen", hoTen),
                    new XElement("GioiTinh", gt),
                    new XElement("NgaySinh", ngaySinh),
                    new XElement("SoDT", soDT),
                    new XElement("Email", email),
                    new XElement("ChucVu", chucVu),
                    new XElement("LuongCoBan", Math.Round(m.LuongCoBan, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)),
                    new XElement("NgayVaoLam", ngayVaoLam));

                if (!isUpdate)
                {
                    if (existing != null) return (false, $"Nhân viên '{code}' đã tồn tại.");
                    doc.Root.Add(elem);
                    _store.SaveXDoc(doc, "NhanVien.xml");
                    return (true, $"Đã thêm nhân viên {code} — {hoTen}.");
                }

                if (existing == null) return (false, $"Không tìm thấy nhân viên '{code}'.");
                existing.ReplaceWith(elem);
                _store.SaveXDoc(doc, "NhanVien.xml");
                return (true, $"Đã cập nhật nhân viên {code}.");
            }
        }

        public (bool ok, string message) DeleteNhanVien(string maNV)
        {
            if (string.IsNullOrWhiteSpace(maNV))
                return (false, "Mã nhân viên không hợp lệ.");

            string code = maNV.Trim();
            lock (_store.SyncRoot)
            {
                var hdDoc = _store.LoadXDoc("HoaDon.xml");
                if (hdDoc.Root.Elements("HoaDon").Any(x => string.Equals((string)x.Attribute("MaNV"), code, StringComparison.OrdinalIgnoreCase)))
                    return (false, $"Không thể xóa nhân viên '{code}' vì đã lập hóa đơn trong HoaDon.xml.");

                var doc = _store.LoadXDoc("NhanVien.xml");
                var existing = doc.Root.Elements("NhanVien")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaNV"), code, StringComparison.OrdinalIgnoreCase));
                if (existing == null) return (false, $"Không tìm thấy nhân viên '{code}'.");

                existing.Remove();
                _store.SaveXDoc(doc, "NhanVien.xml");
                return (true, $"Đã xóa nhân viên '{code}'.");
            }
        }

        // ==================== KHÁCH HÀNG ====================

        public List<KhachHangModel> GetAllKhachHang()
        {
            var doc = _store.LoadXDoc("KhachHang.xml");
            return doc.Root?.Elements("KhachHang")
                .Select(x => new KhachHangModel
                {
                    MaKH = (string)x.Attribute("MaKH") ?? string.Empty,
                    HangThanhVien = (string)x.Attribute("HangThanhVien") ?? "Thường",
                    HoTen = (string)x.Element("HoTen") ?? string.Empty,
                    SoDT = (string)x.Element("SoDT") ?? string.Empty,
                    Email = (string)x.Element("Email") ?? string.Empty,
                    DiaChi = (string)x.Element("DiaChi") ?? string.Empty,
                    NgayDangKy = (string)x.Element("NgayDangKy") ?? string.Empty
                })
                .OrderBy(k => k.MaKH, StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<KhachHangModel>();
        }

        public static string ValidateCustomerFields(string hoTen, string soDT, string email, string diaChi)
        {
            if (string.IsNullOrWhiteSpace(hoTen) || string.IsNullOrWhiteSpace(soDT))
                return "Họ tên và Số điện thoại khách hàng không được để trống.";

            if (XmlStore.SanitizeXmlText(hoTen.Trim()).Length > 100)
                return "Họ tên khách hàng không được vượt quá 100 ký tự.";

            string phone = XmlStore.SanitizeXmlText(soDT.Trim());
            if (!PhoneRegex.IsMatch(phone))
                return "Số điện thoại khách hàng phải bắt đầu bằng số 0 và gồm 9–12 chữ số (ví dụ: 0905112233).";

            if (XmlStore.SanitizeXmlText((email ?? string.Empty).Trim()).Length > 100)
                return "Email khách hàng không được vượt quá 100 ký tự.";

            if (XmlStore.SanitizeXmlText((diaChi ?? string.Empty).Trim()).Length > 250)
                return "Địa chỉ khách hàng không được vượt quá 250 ký tự.";

            return null;
        }

        public (bool ok, string message, KhachHangModel customer) FindOrCreateCustomer(string hoTen, string soDT, string email, string diaChi)
        {
            string fieldErr = ValidateCustomerFields(hoTen, soDT, email, diaChi);
            if (fieldErr != null) return (false, fieldErr, null);

            lock (_store.SyncRoot)
            {
                var list = GetAllKhachHang();
                var found = list.FirstOrDefault(k => string.Equals(k.SoDT?.Trim(), soDT.Trim(), StringComparison.OrdinalIgnoreCase));
                if (found != null) return (true, string.Empty, found);

                int max = 0;
                foreach (var k in list)
                {
                    var match = Regex.Match(k.MaKH ?? string.Empty, @"(\d+)$");
                    if (match.Success && int.TryParse(match.Groups[1].Value, out int n) && n > max) max = n;
                }

                var created = new KhachHangModel
                {
                    MaKH = $"KH{(max + 1):D2}",
                    HoTen = XmlStore.SanitizeXmlText(hoTen.Trim()),
                    SoDT = XmlStore.SanitizeXmlText(soDT.Trim()),
                    Email = XmlStore.SanitizeXmlText((email ?? string.Empty).Trim()),
                    DiaChi = XmlStore.SanitizeXmlText((diaChi ?? string.Empty).Trim()),
                    HangThanhVien = "Thường",
                    NgayDangKy = DateTime.Today.ToString("yyyy-MM-dd")
                };

                var (ok, msg) = SaveKhachHang(created, false);
                return ok ? (true, msg, created) : (false, msg, null);
            }
        }

        public (bool ok, string message) SaveKhachHang(KhachHangModel m, bool isUpdate)
        {
            if (m == null) return (false, "Dữ liệu khách hàng trống.");
            if (string.IsNullOrWhiteSpace(m.MaKH))
                return (false, "Mã khách hàng không được để trống.");

            string code = XmlStore.SanitizeXmlText(m.MaKH.Trim().ToUpperInvariant());
            if (!MaKhRegex.IsMatch(code))
                return (false, "Mã khách hàng phải theo định dạng KH01, KH02... (KH + 2–5 chữ số).");

            string fieldErr = ValidateCustomerFields(m.HoTen, m.SoDT, m.Email, m.DiaChi);
            if (fieldErr != null) return (false, fieldErr);

            string hang = string.IsNullOrWhiteSpace(m.HangThanhVien) ? "Thường" : m.HangThanhVien.Trim();
            if (!AllowedTiers.Contains(hang))
                return (false, "Hạng thành viên chỉ chấp nhận: 'VIP', 'Thân thiết' hoặc 'Thường'.");

            string hoTen = XmlStore.SanitizeXmlText(m.HoTen.Trim());
            string soDT = XmlStore.SanitizeXmlText(m.SoDT.Trim());
            string email = XmlStore.SanitizeXmlText((m.Email ?? string.Empty).Trim());
            string diaChi = XmlStore.SanitizeXmlText((m.DiaChi ?? string.Empty).Trim());

            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc("KhachHang.xml");
                var existing = doc.Root.Elements("KhachHang")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaKH"), code, StringComparison.OrdinalIgnoreCase));

                if (!isUpdate)
                {
                    if (existing != null) return (false, $"Khách hàng '{code}' đã tồn tại.");
                    if (!TryNormalizeIsoDate(m.NgayDangKy, DateTime.Today.ToString("yyyy-MM-dd"), out string ngayDk))
                        return (false, "Ngày đăng ký phải đúng định dạng yyyy-MM-dd.");

                    doc.Root.Add(new XElement("KhachHang",
                        new XAttribute("MaKH", code),
                        new XAttribute("HangThanhVien", hang),
                        new XElement("HoTen", hoTen),
                        new XElement("SoDT", soDT),
                        new XElement("Email", email),
                        new XElement("DiaChi", diaChi),
                        new XElement("NgayDangKy", ngayDk)));
                    _store.SaveXDoc(doc, "KhachHang.xml");
                    return (true, $"Đã thêm khách hàng {code} — {hoTen}.");
                }

                if (existing == null) return (false, $"Không tìm thấy khách hàng '{code}'.");

                string existingDate = (string)existing.Element("NgayDangKy") ?? DateTime.Today.ToString("yyyy-MM-dd");
                string requestedDate = string.IsNullOrWhiteSpace(m.NgayDangKy) ? existingDate : m.NgayDangKy;
                if (!TryNormalizeIsoDate(requestedDate, existingDate, out string updDate))
                    return (false, "Ngày đăng ký phải đúng định dạng yyyy-MM-dd.");

                existing.ReplaceWith(new XElement("KhachHang",
                    new XAttribute("MaKH", code),
                    new XAttribute("HangThanhVien", hang),
                    new XElement("HoTen", hoTen),
                    new XElement("SoDT", soDT),
                    new XElement("Email", email),
                    new XElement("DiaChi", diaChi),
                    new XElement("NgayDangKy", updDate)));
                _store.SaveXDoc(doc, "KhachHang.xml");
                return (true, $"Đã cập nhật khách hàng {code}.");
            }
        }

        public (bool ok, string message) DeleteKhachHang(string maKH)
        {
            if (string.IsNullOrWhiteSpace(maKH))
                return (false, "Mã khách hàng không hợp lệ.");

            string code = maKH.Trim();
            lock (_store.SyncRoot)
            {
                var hdDoc = _store.LoadXDoc("HoaDon.xml");
                if (hdDoc.Root.Elements("HoaDon").Any(x => string.Equals((string)x.Attribute("MaKH"), code, StringComparison.OrdinalIgnoreCase)))
                    return (false, $"Không thể xóa khách hàng '{code}' vì đang có hóa đơn mua hàng trong HoaDon.xml.");

                var doc = _store.LoadXDoc("KhachHang.xml");
                var existing = doc.Root.Elements("KhachHang")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaKH"), code, StringComparison.OrdinalIgnoreCase));
                if (existing == null) return (false, $"Không tìm thấy khách hàng '{code}'.");

                existing.Remove();
                _store.SaveXDoc(doc, "KhachHang.xml");
                return (true, $"Đã xóa khách hàng '{code}'.");
            }
        }

        private static bool TryNormalizeIsoDate(string input, string fallback, out string isoDate)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                isoDate = fallback;
                return true;
            }

            string trimmed = input.Trim();
            if (DateTime.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt) &&
                dt.Year >= 1900 && dt.Year <= 2100)
            {
                isoDate = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                return true;
            }

            isoDate = string.Empty;
            return false;
        }
    }
}
