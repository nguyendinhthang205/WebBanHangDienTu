using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.XPath;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Duyệt đệ quy cây DOM bằng XmlDocument và thực thi truy vấn XPath tổng quát bằng XPathNavigator.Evaluate
    /// (hỗ trợ cả NodeSet lẫn giá trị vô hướng Scalar như count(), sum(), string(), number()).
    /// Áp dụng phân quyền truy cập tệp XML: chỉ mở danh mục công khai cho khách chưa đăng nhập,
    /// mở dữ liệu nghiệp vụ nội bộ cho Admin/NhanVien và chặn tuyệt đối tệp xác thực TaiKhoan.xml.
    /// </summary>
    public class DomXPathService
    {
        private static readonly HashSet<string> PublicFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SanPham.xml",
            "DanhMuc.xml",
            "TinTucRSS.xml",
            "SanPham_ImportMau.xml"
        };

        private static readonly HashSet<string> StaffFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "HoaDon.xml",
            "CTHoaDon.xml",
            "NhanVien.xml",
            "KhachHang.xml"
        };

        private static readonly HashSet<string> BlockedSensitiveFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TaiKhoan.xml"
        };

        private readonly XmlStore _store;

        public DomXPathService(XmlStore store)
        {
            _store = store;
        }

        public List<string> GetAllowedFiles(bool isStaff)
        {
            var available = _store.ListDataXmlFiles();
            return available
                .Where(f => !BlockedSensitiveFiles.Contains(f) && (PublicFiles.Contains(f) || (isStaff && StaffFiles.Contains(f))))
                .ToList();
        }

        public DomInspectViewModel Inspect(string fileName, string xpath, bool isStaff = false)
        {
            string requested = string.IsNullOrWhiteSpace(fileName) ? "SanPham.xml" : Path.GetFileName(fileName.Trim());
            var allowed = GetAllowedFiles(isStaff);

            if (BlockedSensitiveFiles.Contains(requested))
            {
                return new DomInspectViewModel
                {
                    FileName = "SanPham.xml",
                    XPathExpression = string.Empty,
                    AccessDenied = true,
                    Error = $"Truy cập bị từ chối: Tệp '{requested}' chứa thông tin xác thực bảo mật (mật khẩu tài khoản) nên không được phép truy vấn tại trình kiểm tra DOM/XPath."
                };
            }

            if (StaffFiles.Contains(requested) && !isStaff)
            {
                return new DomInspectViewModel
                {
                    FileName = "SanPham.xml",
                    XPathExpression = string.Empty,
                    AccessDenied = true,
                    Error = $"Truy cập bị từ chối: Tệp '{requested}' là dữ liệu nghiệp vụ nội bộ. Vui lòng đăng nhập tài khoản Quản trị hoặc Nhân viên để kiểm tra DOM & XPath."
                };
            }

            string matchedFile = allowed.FirstOrDefault(f => string.Equals(f, requested, StringComparison.OrdinalIgnoreCase));
            if (matchedFile == null)
            {
                return new DomInspectViewModel
                {
                    FileName = "SanPham.xml",
                    XPathExpression = string.Empty,
                    AccessDenied = true,
                    Error = $"Tệp XML '{requested}' không tồn tại hoặc không nằm trong danh sách được phép kiểm tra."
                };
            }

            string expr = string.IsNullOrWhiteSpace(xpath)
                ? DefaultXPathForFile(matchedFile)
                : xpath.Trim();

            var vm = new DomInspectViewModel
            {
                FileName = matchedFile,
                XPathExpression = expr
            };

            try
            {
                var doc = _store.LoadXmlDoc(matchedFile);
                if (doc.DocumentElement == null)
                {
                    vm.Error = "Tệp XML không có phần tử gốc.";
                    return vm;
                }

                // Phòng thủ chiều sâu: ẩn mọi nút MatKhau nếu từng tồn tại trong tài liệu
                var secretNodes = doc.SelectNodes("//MatKhau");
                if (secretNodes != null)
                {
                    foreach (XmlNode secret in secretNodes)
                    {
                        secret.InnerText = "********";
                    }
                }

                vm.RootName = doc.DocumentElement.Name;
                int elCount = 0, attrCount = 0, maxDepth = 0;
                WalkDom(doc.DocumentElement, 0, ref elCount, ref attrCount, ref maxDepth, vm.DomTreeLines, 260);
                vm.ElementCount = elCount;
                vm.AttributeCount = attrCount;
                vm.MaxDepth = maxDepth;

                // Thực thi XPath qua XPathNavigator.Evaluate (hỗ trợ cả NodeSet lẫn Scalar!)
                XPathNavigator nav = doc.CreateNavigator();
                object evalResult = nav.Evaluate(expr);

                if (evalResult is XPathNodeIterator iterator)
                {
                    vm.XPathResultKind = "NodeSet";
                    int limit = 60;
                    while (iterator.MoveNext() && vm.XPathMatches.Count < limit)
                    {
                        var current = iterator.Current;
                        if (current.NodeType == XPathNodeType.Element)
                        {
                            vm.XPathMatches.Add(FormatOuterXml(current.OuterXml));
                        }
                        else if (current.NodeType == XPathNodeType.Attribute)
                        {
                            vm.XPathMatches.Add($"@{current.Name} = \"{current.Value}\"");
                        }
                        else
                        {
                            vm.XPathMatches.Add(current.Value);
                        }
                    }
                }
                else
                {
                    vm.XPathResultKind = "Scalar";
                    vm.XPathScalarResult = evalResult switch
                    {
                        double d => double.IsNaN(d) ? "NaN" : d.ToString("N2", CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.'),
                        bool b => b ? "true" : "false",
                        null => "(null)",
                        _ => evalResult.ToString()
                    };
                    vm.XPathMatches.Add($"[Scalar Result] {expr}  ==>  {vm.XPathScalarResult}");
                }
            }
            catch (XPathException ex)
            {
                vm.Error = $"Biểu thức XPath không hợp lệ: {ex.Message}";
            }
            catch (Exception ex)
            {
                vm.Error = $"Lỗi phân tích XML/DOM: {ex.Message}";
            }

            return vm;
        }

        private static void WalkDom(XmlNode node, int depth, ref int elCount, ref int attrCount, ref int maxDepth, List<string> lines, int maxLines)
        {
            if (node.NodeType != XmlNodeType.Element) return;

            elCount++;
            if (depth + 1 > maxDepth) maxDepth = depth + 1;

            int localAttrCount = node.Attributes?.Count ?? 0;
            attrCount += localAttrCount;

            if (lines.Count < maxLines)
            {
                var sb = new StringBuilder();
                sb.Append(new string(' ', depth * 2));
                sb.Append(depth == 0 ? "📦 " : "├─ ");
                sb.Append('<').Append(node.Name);

                if (node.Attributes != null)
                {
                    foreach (XmlAttribute attr in node.Attributes)
                    {
                        sb.Append(' ').Append(attr.Name).Append("=\"").Append(attr.Value).Append('"');
                    }
                }
                sb.Append('>');

                bool hasChildElements = false;
                foreach (XmlNode child in node.ChildNodes)
                {
                    if (child.NodeType == XmlNodeType.Element)
                    {
                        hasChildElements = true;
                        break;
                    }
                }

                if (!hasChildElements && !string.IsNullOrWhiteSpace(node.InnerText))
                {
                    string preview = node.InnerText.Trim();
                    if (preview.Length > 75) preview = preview.Substring(0, 72) + "...";
                    sb.Append(" = ").Append(preview);
                }

                lines.Add(sb.ToString());
            }
            else if (lines.Count == maxLines)
            {
                lines.Add("... (đã rút gọn hiển thị để đảm bảo tốc độ trình duyệt)");
            }

            foreach (XmlNode child in node.ChildNodes)
            {
                if (child.NodeType == XmlNodeType.Element)
                {
                    WalkDom(child, depth + 1, ref elCount, ref attrCount, ref maxDepth, lines, maxLines);
                }
            }
        }

        private static string FormatOuterXml(string outerXml)
        {
            try
            {
                var doc = new XmlDocument { XmlResolver = null };
                using var sr = new StringReader(outerXml);
                using var xr = XmlReader.Create(sr, XmlStore.SafeReaderSettings());
                doc.Load(xr);

                var sb = new StringBuilder();
                using (var xw = XmlWriter.Create(sb, new XmlWriterSettings
                {
                    Indent = true,
                    OmitXmlDeclaration = true
                }))
                {
                    doc.Save(xw);
                }
                return sb.ToString();
            }
            catch
            {
                return outerXml;
            }
        }

        private static string DefaultXPathForFile(string fileName) => fileName switch
        {
            "SanPham.xml" => "//SanPham[@NoiBat='true']",
            "DanhMuc.xml" => "//DanhMuc",
            "HoaDon.xml" => "//HoaDon[@TrangThai='Hoàn thành']",
            "CTHoaDon.xml" => "//CTHoaDon[SoLuong >= 2]",
            "NhanVien.xml" => "//NhanVien[LuongCoBan >= 13000000]",
            "KhachHang.xml" => "//KhachHang[@HangThanhVien='VIP']",
            "TinTucRSS.xml" => "//TinTuc[@Loai='KhuyenMai']",
            _ => "/*"
        };
    }
}
