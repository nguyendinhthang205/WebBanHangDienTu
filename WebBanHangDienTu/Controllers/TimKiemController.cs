using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class TimKiemController : Controller
    {
        private readonly LiveSearchService _liveSearch;

        public TimKiemController(LiveSearchService liveSearch)
        {
            _liveSearch = liveSearch;
        }

        [HttpGet]
        public IActionResult Index(string q = "")
        {
            var initial = _liveSearch.Search(q);
            return View(initial);
        }

        [HttpGet]
        public IActionResult Api(string q = "")
        {
            var result = _liveSearch.Search(q);
            return Json(result);
        }
    }
}
