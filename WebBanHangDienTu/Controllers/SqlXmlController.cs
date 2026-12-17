using System.IO;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin,NhanVien")]
    public class SqlXmlController : Controller
    {
        private readonly SqlXmlService _sqlXml;
        private readonly XmlStore _store;

        public SqlXmlController(SqlXmlService sqlXml, XmlStore store)
        {
            _sqlXml = sqlXml;
            _store = store;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(BuildBaseVm());
        }

        [HttpPost]
        public IActionResult ExportForXmlAuto()
        {
            var (ok, msg, xml, url) = _sqlXml.ExportForXml(useElements: false);
            var vm = BuildBaseVm();
            vm.ActiveOutputTitle = "Kết xuất SQL Server: FOR XML AUTO (Dạng thuộc tính)";
            vm.ActiveOutputContent = xml;
            vm.ActiveOutputUrl = url;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult ExportForXmlElements()
        {
            var (ok, msg, xml, url) = _sqlXml.ExportForXml(useElements: true);
            var vm = BuildBaseVm();
            vm.ActiveOutputTitle = "Kết xuất SQL Server: FOR XML AUTO, ELEMENTS (Dạng phần tử con)";
            vm.ActiveOutputContent = xml;
            vm.ActiveOutputUrl = url;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult ExportDataSet()
        {
            var (ok, msg, xsd, xmlUrl, xsdUrl) = _sqlXml.ExportDataSetAndSchema();
            var vm = BuildBaseVm();
            vm.ActiveOutputTitle = "Kết xuất DataSet.WriteXml() + DataSet.WriteXmlSchema() (Lược đồ XSD)";
            vm.ActiveOutputContent = xsd;
            vm.ActiveOutputUrl = xmlUrl;
            vm.ActiveSecondaryUrl = xsdUrl;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult ExportDbToXml()
        {
            var (ok, msg) = _sqlXml.ExportAllSqlTablesToAppDataXml();
            var vm = BuildBaseVm();
            vm.ActiveOutputTitle = "Kết xuất toàn bộ 7 bảng SQL Server → App_Data/xml/*.xml";
            vm.ActiveOutputContent = msg;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult ValidateValid(string target = "SanPham")
        {
            string xmlFile, xsdFile;
            switch ((target ?? "SanPham").ToLowerInvariant())
            {
                case "hoadon":
                    xmlFile = "HoaDon.xml"; xsdFile = "HoaDon.xsd"; break;
                case "nhanvien":
                    xmlFile = "NhanVien.xml"; xsdFile = "NhanVien.xsd"; break;
                default:
                    xmlFile = "SanPham.xml"; xsdFile = "SanPham.xsd"; break;
            }

            var res = _sqlXml.ValidateDataFile(xmlFile, xsdFile);
            var vm = BuildBaseVm();
            vm.ValidationResult = res;
            ViewBag.AlertOk = res.IsValid;
            ViewBag.AlertMessage = res.IsValid
                ? $"✓ Tệp {xmlFile} HOÀN TOÀN HỢP LỆ theo lược đồ {xsdFile} (0 lỗi XSD)."
                : $"✗ Tệp {xmlFile} có {res.Errors.Count} lỗi khi kiểm định theo {xsdFile}.";
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult ValidateInvalid()
        {
            var res = _sqlXml.ValidateIntentionalInvalidSample();
            var vm = BuildBaseVm();
            vm.ValidationResult = res;
            ViewBag.AlertOk = false;
            ViewBag.AlertMessage = $"Đã phát hiện chính xác {res.Errors.Count} lỗi lược đồ XSD (kèm số dòng & cột) trong mẫu XML cố ý sai!";
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult UploadXml(IFormFile xmlFile, bool useBuiltInSample = false, bool alsoSyncSql = false)
        {
            string content;
            string sourceName;

            if (useBuiltInSample)
            {
                sourceName = "SanPham_ImportMau.xml";
                content = _store.ReadDataText("SanPham_ImportMau.xml");
            }
            else if (xmlFile != null && xmlFile.Length > 0)
            {
                if (xmlFile.Length > 2 * 1024 * 1024)
                {
                    var vmErr = BuildBaseVm();
                    ViewBag.AlertOk = false;
                    ViewBag.AlertMessage = "Tệp XML tải lên vượt quá giới hạn 2 MB.";
                    return View("Index", vmErr);
                }

                sourceName = Path.GetFileName(xmlFile.FileName);
                using var sr = new StreamReader(xmlFile.OpenReadStream(), Encoding.UTF8);
                content = sr.ReadToEnd();
            }
            else
            {
                var vmEmpty = BuildBaseVm();
                ViewBag.AlertOk = false;
                ViewBag.AlertMessage = "Vui lòng chọn tệp .xml để tải lên hoặc nhấn nút dùng tệp mẫu SanPham_ImportMau.xml.";
                return View("Index", vmEmpty);
            }

            var (ok, msg, validation) = _sqlXml.UploadAndUpsertSanPhamXml(content, sourceName, alsoSyncSql);
            var vm = BuildBaseVm();
            vm.ValidationResult = validation;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult SyncXmlToSql()
        {
            var (ok, msg, log) = _sqlXml.SyncAllXmlToSqlServer();
            var vm = BuildBaseVm();
            vm.ActiveOutputTitle = "Nhật ký Đồng bộ XML → SQL Server (SqlTransaction + SqlParameter)";
            vm.ActiveOutputContent = log;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        private SqlXmlViewModel BuildBaseVm()
        {
            var (connected, info, statuses) = _sqlXml.GetSyncOverview();
            return new SqlXmlViewModel
            {
                SqlConnected = connected,
                SqlConnectionInfo = info,
                TableStatuses = statuses,
                AvailableExports = _store.ListExportFiles()
            };
        }
    }
}
