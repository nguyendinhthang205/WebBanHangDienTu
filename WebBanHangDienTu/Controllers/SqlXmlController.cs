using System.IO;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    [Authorize(Roles = "Admin")]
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
        public IActionResult ExportDbToXml()
        {
            var (ok, msg) = _sqlXml.ExportAllSqlTablesToAppDataXml();
            var vm = BuildBaseVm();
            vm.ActiveOutputTitle = "Nhật ký Đồng bộ SQL Server → Dữ liệu Cửa hàng";
            vm.ActiveOutputContent = msg;
            ViewBag.AlertOk = ok;
            ViewBag.AlertMessage = msg;
            return View("Index", vm);
        }

        [HttpPost]
        public IActionResult UploadXml(IFormFile xmlFile, bool useBuiltInSample = false, bool alsoSyncSql = false)
        {
            string content;
            string sourceName;

            if (useBuiltInSample)
            {
                sourceName = "Lô hàng mẫu Nhà cung cấp";
                content = _store.ReadDataText("SanPham_ImportMau.xml");
            }
            else if (xmlFile != null && xmlFile.Length > 0)
            {
                if (xmlFile.Length > 2 * 1024 * 1024)
                {
                    var vmErr = BuildBaseVm();
                    ViewBag.AlertOk = false;
                    ViewBag.AlertMessage = "Tệp tải lên vượt quá giới hạn 2 MB.";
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
                ViewBag.AlertMessage = "Vui lòng chọn tệp bảng giá để tải lên hoặc bấm Nhập lô hàng mẫu.";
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
            vm.ActiveOutputTitle = "Nhật ký Đồng bộ Dữ liệu Cửa hàng → SQL Server";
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
                TableStatuses = statuses
            };
        }
    }
}
