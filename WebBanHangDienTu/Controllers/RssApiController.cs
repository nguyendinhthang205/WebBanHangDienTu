using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class RssApiController : Controller
    {
        private readonly RssFeedService _rssService;

        public RssApiController(RssFeedService rssService)
        {
            _rssService = rssService;
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("/RssApi")]
        public IActionResult Index()
        {
            string baseUrl = $"{Request.Scheme}://{Request.Host}";
            var vm = new RssApiExplorerViewModel
            {
                TinTucs = _rssService.GetAllTinTuc(),
                RssPreviewXml = _rssService.BuildRss20Xml(baseUrl),
                ApiSanPhamPreviewXml = _rssService.BuildProductsXmlApi()
            };
            return View(vm);
        }

        [HttpGet("/rss.xml")]
        public IActionResult RssFeed()
        {
            string baseUrl = $"{Request.Scheme}://{Request.Host}";
            string xml = _rssService.BuildRss20Xml(baseUrl);
            return Content(xml, "application/rss+xml", Encoding.UTF8);
        }

        [HttpGet("/api/xml/sanpham")]
        public IActionResult ApiSanPham(string maDM = null, string tuKhoa = null)
        {
            string xml = _rssService.BuildProductsXmlApi(maDM, tuKhoa);
            return Content(xml, "application/xml", Encoding.UTF8);
        }

        [HttpGet("/api/xml/sanpham/{id}")]
        public IActionResult ApiSanPhamDetail(string id)
        {
            string xml = _rssService.BuildSingleProductXmlApi(id);
            if (xml == null)
            {
                string errXml = _rssService.BuildErrorXml(404, $"Không tìm thấy sản phẩm mã '{id ?? string.Empty}'.");
                return new ContentResult
                {
                    StatusCode = 404,
                    Content = errXml,
                    ContentType = "application/xml; charset=utf-8"
                };
            }
            return Content(xml, "application/xml", Encoding.UTF8);
        }

        [HttpGet("/api/xml/danhmuc")]
        public IActionResult ApiDanhMuc()
        {
            string xml = _rssService.BuildCategoriesXmlApi();
            return Content(xml, "application/xml", Encoding.UTF8);
        }

        [Authorize(Roles = "Admin,NhanVien")]
        [HttpGet("/api/xml/hoadon")]
        public IActionResult ApiHoaDon()
        {
            string xml = _rssService.BuildOrdersXmlApi();
            return Content(xml, "application/xml", Encoding.UTF8);
        }
    }
}
