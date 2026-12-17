using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebBanHangDienTu.Models;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu.Controllers
{
    public class GioHangController : Controller
    {
        public const string SessionCartKey = "NOVATECH_CART";
        private readonly SanPhamXmlService _sanPhamService;
        private readonly DanhMucXmlService _danhMucService;
        private readonly HoaDonLinqService _hoaDonService;

        public GioHangController(
            SanPhamXmlService sanPhamService,
            DanhMucXmlService danhMucService,
            HoaDonLinqService hoaDonService)
        {
            _sanPhamService = sanPhamService;
            _danhMucService = danhMucService;
            _hoaDonService = hoaDonService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View(BuildCartViewModel());
        }

        [HttpPost]
        public IActionResult Them(string maSP, int soLuong = 1, string returnUrl = null, bool muaNgay = false)
        {
            if (!ModelState.IsValid || soLuong <= 0)
            {
                TempData["Error"] = "Số lượng sản phẩm thêm vào giỏ phải là số nguyên lớn hơn 0.";
                return RedirectToSafe(returnUrl);
            }

            var sp = _sanPhamService.GetById(maSP);
            if (sp == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index", "Home");
            }
            if (sp.SoLuongTon <= 0)
            {
                TempData["Error"] = $"Sản phẩm '{sp.TenSP}' hiện đã hết hàng.";
                return RedirectToSafe(returnUrl);
            }

            var cart = LoadCart();
            var existing = cart.FirstOrDefault(c => string.Equals(c.MaSP, sp.MaSP, StringComparison.OrdinalIgnoreCase));
            bool capped = false;

            if (existing != null)
            {
                long desired = (long)existing.SoLuong + soLuong;
                if (desired > sp.SoLuongTon)
                {
                    existing.SoLuong = sp.SoLuongTon;
                    capped = true;
                }
                else
                {
                    existing.SoLuong = (int)desired;
                }
                existing.DonGia = sp.DonGia;
                existing.TonKho = sp.SoLuongTon;
            }
            else
            {
                int finalQty = soLuong;
                if (finalQty > sp.SoLuongTon)
                {
                    finalQty = sp.SoLuongTon;
                    capped = true;
                }
                cart.Add(new CartItemModel
                {
                    MaSP = sp.MaSP,
                    TenSP = sp.TenSP,
                    HinhAnh = sp.HinhAnh,
                    DonGia = sp.DonGia,
                    SoLuong = finalQty,
                    TonKho = sp.SoLuongTon
                });
            }

            SaveCart(cart);
            if (muaNgay)
            {
                return RedirectToAction(nameof(ThanhToan));
            }
            TempData["Success"] = capped
                ? $"Đã thêm '{sp.TenSP}' vào giỏ hàng (tự động giới hạn tối đa theo tồn kho hiện còn {sp.SoLuongTon} SP)."
                : $"Đã thêm '{sp.TenSP}' vào giỏ hàng.";
            return RedirectToSafe(returnUrl);
        }

        [HttpPost]
        public IActionResult ThemCombo(string[] maSPs, string returnUrl = null)
        {
            if (maSPs == null || maSPs.Length == 0)
            {
                TempData["Error"] = "Vui lòng chọn ít nhất 1 sản phẩm để thêm vào giỏ.";
                return RedirectToSafe(returnUrl);
            }

            var cart = LoadCart();
            int added = 0;
            foreach (var code in maSPs.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var sp = _sanPhamService.GetById(code);
                if (sp == null || sp.SoLuongTon <= 0) continue;

                var existing = cart.FirstOrDefault(c => string.Equals(c.MaSP, sp.MaSP, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    if (existing.SoLuong < sp.SoLuongTon) existing.SoLuong++;
                    existing.DonGia = sp.DonGia;
                    existing.TonKho = sp.SoLuongTon;
                }
                else
                {
                    cart.Add(new CartItemModel
                    {
                        MaSP = sp.MaSP,
                        TenSP = sp.TenSP,
                        HinhAnh = sp.HinhAnh,
                        DonGia = sp.DonGia,
                        SoLuong = 1,
                        TonKho = sp.SoLuongTon
                    });
                }
                added++;
            }

            SaveCart(cart);
            TempData[added > 0 ? "Success" : "Error"] = added > 0
                ? $"Đã thêm combo {added} sản phẩm vào giỏ hàng!"
                : "Không thêm được sản phẩm nào do tạm hết hàng.";
            return RedirectToSafe(returnUrl);
        }

        [HttpPost]
        public IActionResult CapNhat(string maSP, int soLuong)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Số lượng cập nhật phải là số nguyên hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            if (soLuong < 0)
            {
                TempData["Error"] = "Số lượng cập nhật không được là số âm.";
                return RedirectToAction(nameof(Index));
            }

            var cart = LoadCart();
            var item = cart.FirstOrDefault(c => string.Equals(c.MaSP, maSP, StringComparison.OrdinalIgnoreCase));
            if (item == null)
            {
                TempData["Error"] = "Không tìm thấy sản phẩm trong giỏ hàng.";
                return RedirectToAction(nameof(Index));
            }

            if (soLuong == 0)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["Success"] = $"Đã xóa '{item.TenSP}' khỏi giỏ hàng.";
                return RedirectToAction(nameof(Index));
            }

            var sp = _sanPhamService.GetById(maSP);
            if (sp == null || sp.SoLuongTon <= 0)
            {
                cart.Remove(item);
                SaveCart(cart);
                TempData["Error"] = $"Sản phẩm '{item.TenSP}' hiện đã hết hàng hoặc ngừng kinh doanh và đã được gỡ khỏi giỏ.";
                return RedirectToAction(nameof(Index));
            }

            item.DonGia = sp.DonGia;
            item.TonKho = sp.SoLuongTon;
            if (soLuong > sp.SoLuongTon)
            {
                item.SoLuong = sp.SoLuongTon;
                TempData["Error"] = $"Sản phẩm '{sp.TenSP}' chỉ còn {sp.SoLuongTon} chiếc trong kho; số lượng đã được điều chỉnh tương ứng.";
            }
            else
            {
                item.SoLuong = soLuong;
                TempData["Success"] = $"Đã cập nhật số lượng '{sp.TenSP}' thành {soLuong}.";
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Xoa(string maSP)
        {
            var cart = LoadCart();
            cart.RemoveAll(c => string.Equals(c.MaSP, maSP, StringComparison.OrdinalIgnoreCase));
            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult ThanhToan()
        {
            var vm = BuildCartViewModel();
            if (vm.Items.Count == 0)
            {
                if (TempData.Peek("Error") == null)
                {
                    TempData["Error"] = "Giỏ hàng đang trống. Vui lòng chọn sản phẩm trước khi thanh toán.";
                }
                return RedirectToAction(nameof(Index));
            }

            if (User.Identity.IsAuthenticated)
            {
                string linkedCode = (User.FindFirst("LinkedCode")?.Value ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(linkedCode))
                {
                    var kh = _danhMucService.GetAllKhachHang()
                        .FirstOrDefault(k => string.Equals(k.MaKH, linkedCode, StringComparison.OrdinalIgnoreCase));
                    if (kh != null)
                    {
                        vm.Prefill = new CheckoutRequest
                        {
                            HoTen = kh.HoTen,
                            SoDT = kh.SoDT,
                            Email = kh.Email,
                            DiaChiGiao = kh.DiaChi
                        };
                    }
                }
            }

            return View(vm);
        }

        [HttpPost]
        public IActionResult DatHang(CheckoutRequest req)
        {
            var cart = LoadCart();
            if (cart.Count == 0)
            {
                TempData["Error"] = "Giỏ hàng trống.";
                return RedirectToAction(nameof(Index));
            }

            if (cart.Any(c => string.IsNullOrWhiteSpace(c.MaSP) || c.SoLuong <= 0))
            {
                TempData["Error"] = "Giỏ hàng chứa mặt hàng có số lượng không hợp lệ. Vui lòng kiểm tra lại.";
                return RedirectToAction(nameof(Index));
            }

            if (string.IsNullOrWhiteSpace(req?.HoTen) || string.IsNullOrWhiteSpace(req.SoDT) || string.IsNullOrWhiteSpace(req.DiaChiGiao))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ Họ tên, Số điện thoại và Địa chỉ giao hàng.";
                return RedirectToAction(nameof(ThanhToan));
            }

            var orderLines = cart.Select(c => (c.MaSP, c.SoLuong)).ToList();

            string preferredMaKH = User.Identity.IsAuthenticated && User.IsInRole("KhachHang")
                ? User.FindFirst("LinkedCode")?.Value
                : null;

            // Kiểm tra thông tin + tồn kho nguyên tử trước khi tạo KhachHang mới (tránh bản ghi mồ côi khi lỗi tồn kho)
            var (ok, message, hoaDon, _, _) = _hoaDonService.CreateOnlineOrder(req, orderLines, preferredMaKH);

            if (!ok)
            {
                TempData["Error"] = message;
                return RedirectToAction(nameof(ThanhToan));
            }

            SaveCart(new List<CartItemModel>());
            TempData["Success"] = message;
            return RedirectToAction(nameof(ThanhCong), new { id = hoaDon.MaHD });
        }

        [HttpGet]
        public IActionResult ThanhCong(string id)
        {
            var analytics = _hoaDonService.BuildAnalyticsViewModel();
            var hd = analytics.DanhSachHoaDon.FirstOrDefault(h => string.Equals(h.MaHD, id, StringComparison.OrdinalIgnoreCase));
            if (hd == null)
            {
                TempData["Error"] = $"Không tìm thấy đơn hàng '{id}'.";
                return RedirectToAction("Index", "Home");
            }

            var kh = _danhMucService.GetAllKhachHang().FirstOrDefault(k => string.Equals(k.MaKH, hd.MaKH, StringComparison.OrdinalIgnoreCase));
            var vm = new OrderSuccessViewModel
            {
                HoaDon = new HoaDonModel
                {
                    MaHD = hd.MaHD,
                    NgayLap = hd.NgayLap,
                    MaKH = hd.MaKH,
                    MaNV = hd.MaNV,
                    PhuongThucTT = hd.PhuongThucTT,
                    TrangThai = hd.TrangThai,
                    TongTien = hd.TongTien,
                    DiaChiGiao = hd.DiaChiGiao,
                    GhiChu = hd.GhiChu
                },
                KhachHang = kh,
                ChiTiets = hd.ChiTiets
            };
            return View(vm);
        }

        private List<CartItemModel> LoadCart()
        {
            string json = HttpContext.Session.GetString(SessionCartKey);
            if (string.IsNullOrWhiteSpace(json)) return new List<CartItemModel>();
            try
            {
                return JsonSerializer.Deserialize<List<CartItemModel>>(json) ?? new List<CartItemModel>();
            }
            catch
            {
                return new List<CartItemModel>();
            }
        }

        private void SaveCart(List<CartItemModel> cart)
        {
            HttpContext.Session.SetString(SessionCartKey, JsonSerializer.Serialize(cart));
        }

        private CartViewModel BuildCartViewModel()
        {
            var cart = LoadCart();
            var allSp = _sanPhamService.GetAll().ToDictionary(s => s.MaSP, StringComparer.OrdinalIgnoreCase);

            var valid = new List<CartItemModel>();
            bool changed = false;

            foreach (var item in cart)
            {
                if (item.SoLuong <= 0 || !allSp.TryGetValue(item.MaSP, out var sp) || sp.SoLuongTon <= 0)
                {
                    changed = true;
                    continue;
                }

                item.TenSP = sp.TenSP;
                item.HinhAnh = sp.HinhAnh;
                item.DonGia = sp.DonGia;
                item.TonKho = sp.SoLuongTon;
                if (item.SoLuong > sp.SoLuongTon)
                {
                    item.SoLuong = sp.SoLuongTon;
                    changed = true;
                }
                valid.Add(item);
            }

            if (changed)
            {
                SaveCart(valid);
            }

            return new CartViewModel
            {
                Items = valid,
                TongSoLuong = valid.Sum(x => x.SoLuong),
                TongTien = valid.Sum(x => x.ThanhTien)
            };
        }

        private IActionResult RedirectToSafe(string returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
