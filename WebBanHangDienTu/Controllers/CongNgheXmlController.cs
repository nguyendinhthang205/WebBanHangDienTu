using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class CongNgheXmlController : Controller
    {
        private readonly DomXPathService _domService;

        public CongNgheXmlController(DomXPathService domService)
        {
            _domService = domService;
        }

        [HttpGet]
        public IActionResult Index(string file = "SanPham.xml", string xpath = "")
        {
            bool isStaff = User.Identity.IsAuthenticated && (User.IsInRole("Admin") || User.IsInRole("NhanVien"));
            ViewBag.XmlFiles = _domService.GetAllowedFiles(isStaff);
            ViewBag.IsStaff = isStaff;

            var vm = _domService.Inspect(file, xpath, isStaff);
            if (vm.AccessDenied)
            {
                Response.StatusCode = 403;
            }

            return View(vm);
        }
    }
}
