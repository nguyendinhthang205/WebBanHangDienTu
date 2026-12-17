using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    public class AuthXmlService
    {
        private const string FileName = "TaiKhoan.xml";
        private static readonly Regex UsernameRegex = new Regex(@"^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled);
        private static readonly HashSet<string> AllowedRoles = new HashSet<string>(StringComparer.Ordinal)
        {
            "Admin", "NhanVien", "KhachHang"
        };

        private readonly XmlStore _store;

        public AuthXmlService(XmlStore store)
        {
            _store = store;
        }

        public List<TaiKhoanModel> GetAll()
        {
            var doc = _store.LoadXDoc(FileName);
            return doc.Root?.Elements("TaiKhoan")
                .Select(Map)
                .OrderBy(t => t.TenDangNhap, StringComparer.OrdinalIgnoreCase)
                .ToList() ?? new List<TaiKhoanModel>();
        }

        public TaiKhoanModel Authenticate(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return null;

            string user = username.Trim();
            var doc = _store.LoadXDoc(FileName);
            var el = doc.Root?.Elements("TaiKhoan")
                .FirstOrDefault(x =>
                    string.Equals((string)x.Attribute("TenDangNhap"), user, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((string)x.Element("MatKhau"), password, StringComparison.Ordinal) &&
                    string.Equals((string)x.Attribute("TrangThai") ?? "true", "true", StringComparison.OrdinalIgnoreCase));

            return el == null ? null : Map(el);
        }

        /// <summary>
        /// Kiểm tra phiên đăng nhập Cookie còn hợp lệ theo trạng thái trực tiếp của TaiKhoan.xml
        /// (chặn ngay lập tức nếu tài khoản bị khóa, bị xóa hoặc bị thay đổi vai trò).
        /// </summary>
        public bool IsPrincipalValid(string username, string role)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(role))
                return false;

            string user = username.Trim();
            var doc = _store.LoadXDoc(FileName);
            var el = doc.Root?.Elements("TaiKhoan")
                .FirstOrDefault(x => string.Equals((string)x.Attribute("TenDangNhap"), user, StringComparison.OrdinalIgnoreCase));

            if (el == null) return false;

            bool isActive = !string.Equals((string)el.Attribute("TrangThai"), "false", StringComparison.OrdinalIgnoreCase);
            string currentRole = ((string)el.Attribute("VaiTro") ?? string.Empty).Trim();
            return isActive && string.Equals(currentRole, role.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public (bool ok, string message) SaveAccount(TaiKhoanModel model, bool isUpdate)
        {
            if (model == null)
                return (false, "Dữ liệu tài khoản trống.");

            if (string.IsNullOrWhiteSpace(model.TenDangNhap) || string.IsNullOrWhiteSpace(model.HoTenHienThi))
                return (false, "Tên đăng nhập và họ tên hiển thị không được để trống.");

            string key = XmlStore.SanitizeXmlText(model.TenDangNhap.Trim());
            if (!UsernameRegex.IsMatch(key))
                return (false, "Tên đăng nhập chỉ gồm chữ không dấu, số, dấu chấm/gạch ngang/gạch dưới (3–50 ký tự).");

            string hoTen = XmlStore.SanitizeXmlText(model.HoTenHienThi.Trim());
            if (hoTen.Length > 100)
                return (false, "Họ tên hiển thị không được vượt quá 100 ký tự.");

            string role = string.IsNullOrWhiteSpace(model.VaiTro) ? "NhanVien" : model.VaiTro.Trim();
            if (!AllowedRoles.Contains(role))
                return (false, "Vai trò không hợp lệ (chỉ chấp nhận Admin, NhanVien hoặc KhachHang).");

            string maLienKet = XmlStore.SanitizeXmlText((model.MaLienKet ?? string.Empty).Trim());
            if (maLienKet.Length > 10)
                return (false, "Mã liên kết không được vượt quá 10 ký tự.");

            string matKhauMoi = XmlStore.SanitizeXmlText((model.MatKhau ?? string.Empty).Trim());
            if (matKhauMoi.Length > 100)
                return (false, "Mật khẩu không được vượt quá 100 ký tự.");

            if (isUpdate && string.Equals(key, "admin", StringComparison.OrdinalIgnoreCase))
            {
                if (!model.TrangThai)
                    return (false, "Không thể khóa tài khoản quản trị mặc định 'admin'.");
                if (!string.Equals(role, "Admin", StringComparison.Ordinal))
                    return (false, "Không thể hạ quyền tài khoản quản trị mặc định 'admin'.");
            }

            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc(FileName);
                var existing = doc.Root.Elements("TaiKhoan")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("TenDangNhap"), key, StringComparison.OrdinalIgnoreCase));

                if (!isUpdate)
                {
                    if (existing != null) return (false, $"Tài khoản '{key}' đã tồn tại trong TaiKhoan.xml.");
                    if (string.IsNullOrWhiteSpace(matKhauMoi)) return (false, "Mật khẩu không được để trống.");

                    doc.Root.Add(BuildAccountElement(key, role, model.TrangThai, matKhauMoi, hoTen, maLienKet));
                    _store.SaveXDoc(doc, FileName);
                    return (true, $"Đã thêm tài khoản '{key}' ({role}) vào TaiKhoan.xml.");
                }

                if (existing == null) return (false, $"Không tìm thấy tài khoản '{key}'.");

                string effectivePass = string.IsNullOrWhiteSpace(matKhauMoi)
                    ? ((string)existing.Element("MatKhau") ?? string.Empty)
                    : matKhauMoi;

                string canonicalKey = (string)existing.Attribute("TenDangNhap") ?? key;
                existing.ReplaceWith(BuildAccountElement(canonicalKey, role, model.TrangThai, effectivePass, hoTen, maLienKet));
                _store.SaveXDoc(doc, FileName);

                string stateLabel = model.TrangThai ? "Hoạt động" : "Đã khóa";
                return (true, $"Đã cập nhật tài khoản '{canonicalKey}' ({role} — {stateLabel}).");
            }
        }

        public (bool ok, string message) DeleteAccount(string username)
        {
            if (string.IsNullOrWhiteSpace(username))
                return (false, "Tên đăng nhập không hợp lệ.");

            string key = username.Trim();
            if (string.Equals(key, "admin", StringComparison.OrdinalIgnoreCase))
                return (false, "Không thể xóa tài khoản quản trị mặc định 'admin'.");

            lock (_store.SyncRoot)
            {
                var doc = _store.LoadXDoc(FileName);
                var existing = doc.Root.Elements("TaiKhoan")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("TenDangNhap"), key, StringComparison.OrdinalIgnoreCase));
                if (existing == null) return (false, $"Không tìm thấy tài khoản '{key}'.");

                existing.Remove();
                _store.SaveXDoc(doc, FileName);
                return (true, $"Đã xóa tài khoản '{key}' khỏi TaiKhoan.xml.");
            }
        }

        private static XElement BuildAccountElement(string key, string role, bool trangThai, string matKhau, string hoTen, string maLienKet) =>
            new XElement("TaiKhoan",
                new XAttribute("TenDangNhap", key),
                new XAttribute("VaiTro", role),
                new XAttribute("TrangThai", trangThai ? "true" : "false"),
                new XElement("MatKhau", matKhau),
                new XElement("HoTenHienThi", hoTen),
                new XElement("MaLienKet", maLienKet));

        private static TaiKhoanModel Map(XElement x) => new TaiKhoanModel
        {
            TenDangNhap = (string)x.Attribute("TenDangNhap") ?? string.Empty,
            VaiTro = (string)x.Attribute("VaiTro") ?? "NhanVien",
            TrangThai = !string.Equals((string)x.Attribute("TrangThai"), "false", StringComparison.OrdinalIgnoreCase),
            MatKhau = (string)x.Element("MatKhau") ?? string.Empty,
            HoTenHienThi = (string)x.Element("HoTenHienThi") ?? string.Empty,
            MaLienKet = (string)x.Element("MaLienKet") ?? string.Empty
        };
    }
}
