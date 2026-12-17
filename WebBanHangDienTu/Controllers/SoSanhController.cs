using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class SoSanhController : Controller
    {
        private readonly SanPhamXmlService _sanPhamService;

        public SoSanhController(SanPhamXmlService sanPhamService)
        {
            _sanPhamService = sanPhamService;
        }

        [HttpGet]
        [Route("SoSanh")]
        public IActionResult Index(string ids = "")
        {
            var all = _sanPhamService.GetAll();
            var codeList = (ids ?? string.Empty)
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim().ToUpperInvariant())
                .Distinct()
                .Take(4)
                .ToList();

            var selected = new List<SanPhamModel>();
            foreach (var code in codeList)
            {
                var found = all.FirstOrDefault(s => string.Equals(s.MaSP, code, StringComparison.OrdinalIgnoreCase));
                if (found != null) selected.Add(found);
            }

            if (selected.Count == 0 && all.Count >= 2)
            {
                selected = all.Where(s => s.NoiBat).Take(3).ToList();
            }

            var vm = new CompareViewModel
            {
                SelectedProducts = selected,
                AllProducts = all,
                SpecRows = StorefrontMerchandisingService.BuildCompareMatrix(selected)
            };

            return View(vm);
        }
    }
}
