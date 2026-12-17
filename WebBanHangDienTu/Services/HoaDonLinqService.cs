using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Xử lý Hóa đơn bán hàng &amp; Phân tích LINQ to XML đa tệp:
    /// Join 5 tệp XML (HoaDon, CTHoaDon, SanPham, KhachHang, NhanVien) + DanhMuc;
    /// Truy vấn LINQ (Where, OrderBy, Join, GroupBy, Sum/Avg/Min/Max, Distinct);
    /// Kết xuất báo cáo HTML bằng cây đối tượng XElement.
    /// Đảm bảo bất biến tồn kho khi tạo đơn, hủy đơn, khôi phục đơn đã hủy hoặc xóa đơn.
    /// </summary>
    public class HoaDonLinqService
    {
        private static readonly HashSet<string> AllowedStatuses = new HashSet<string>(StringComparer.Ordinal)
        {
            "Chờ xác nhận", "Đang giao", "Hoàn thành", "Đã hủy"
        };

        private static readonly HashSet<string> AllowedInitialStatuses = new HashSet<string>(StringComparer.Ordinal)
        {
            "Chờ xác nhận", "Đang giao", "Hoàn thành"
        };

        private readonly XmlStore _store;
        private readonly DanhMucXmlService _danhMucService;
        private readonly SanPhamXmlService _sanPhamService;

        public HoaDonLinqService(XmlStore store, DanhMucXmlService danhMucService, SanPhamXmlService sanPhamService)
        {
            _store = store;
            _danhMucService = danhMucService;
            _sanPhamService = sanPhamService;
        }

        public List<HoaDonModel> GetRawHoaDons()
        {
            var doc = _store.LoadXDoc("HoaDon.xml");
            return doc.Root?.Elements("HoaDon")
                .Select(x => new HoaDonModel
                {
                    MaHD = (string)x.Attribute("MaHD") ?? string.Empty,
                    MaKH = (string)x.Attribute("MaKH") ?? string.Empty,
                    MaNV = (string)x.Attribute("MaNV") ?? string.Empty,
                    TrangThai = (string)x.Attribute("TrangThai") ?? "Chờ xác nhận",
                    NgayLap = (string)x.Element("NgayLap") ?? string.Empty,
                    PhuongThucTT = (string)x.Element("PhuongThucTT") ?? string.Empty,
                    TongTien = decimal.TryParse((string)x.Element("TongTien"), NumberStyles.Any, CultureInfo.InvariantCulture, out var t) ? t : 0,
                    DiaChiGiao = (string)x.Element("DiaChiGiao") ?? string.Empty,
                    GhiChu = (string)x.Element("GhiChu") ?? string.Empty
                })
                .OrderByDescending(h => h.NgayLap)
                .ThenByDescending(h => h.MaHD)
                .ToList() ?? new List<HoaDonModel>();
        }

        /// <summary>
        /// Join 5 tệp XML (HoaDon.xml, CTHoaDon.xml, SanPham.xml, KhachHang.xml, NhanVien.xml) + DanhMuc.xml bằng LINQ to XML.
        /// Đọc đồng bộ toàn bộ 6 tệp trong cùng SyncRoot để bảo đảm ảnh chụp nhất quán.
        /// </summary>
        public HoaDonAnalyticsViewModel BuildAnalyticsViewModel(string trangThai = null, string maKH = null, string tuKhoa = null)
        {
            XDocument hdDoc, ctDoc, spDoc, khDoc, nvDoc, dmDoc;
            List<SanPhamModel> spList;
            List<DanhMucModel> dmList;
            List<KhachHangModel> khList;
            List<NhanVienModel> nvList;

            lock (_store.SyncRoot)
            {
                hdDoc = _store.LoadXDoc("HoaDon.xml");
                ctDoc = _store.LoadXDoc("CTHoaDon.xml");
                spDoc = _store.LoadXDoc("SanPham.xml");
                khDoc = _store.LoadXDoc("KhachHang.xml");
                nvDoc = _store.LoadXDoc("NhanVien.xml");
                dmDoc = _store.LoadXDoc("DanhMuc.xml");

                dmList = _danhMucService.GetAllDanhMuc();
                spList = _sanPhamService.GetAll();
                khList = _danhMucService.GetAllKhachHang();
                nvList = _danhMucService.GetAllNhanVien();
            }

            var danhMucs = dmDoc.Root.Elements("DanhMuc")
                .ToDictionary(d => (string)d.Attribute("MaDM") ?? "", d => (string)d.Element("TenDM") ?? "", StringComparer.OrdinalIgnoreCase);

            // 1. Join CTHoaDon + SanPham + DanhMuc (LINQ to XML)
            var joinedLines = (from ct in ctDoc.Root.Elements("CTHoaDon")
                               join sp in spDoc.Root.Elements("SanPham")
                                 on ((string)ct.Attribute("MaSP") ?? "").ToUpperInvariant()
                                 equals ((string)sp.Attribute("MaSP") ?? "").ToUpperInvariant()
                               let maDM = (string)sp.Attribute("MaDM") ?? ""
                               select new HoaDonLineViewModel
                               {
                                   MaHD = (string)ct.Attribute("MaHD") ?? "",
                                   MaSP = (string)ct.Attribute("MaSP") ?? "",
                                   TenSP = (string)sp.Element("TenSP") ?? "",
                                   HangSX = (string)sp.Element("HangSX") ?? "",
                                   TenDM = danhMucs.TryGetValue(maDM, out var tdm) ? tdm : maDM,
                                   SoLuong = int.TryParse((string)ct.Element("SoLuong"), out var sl) ? sl : 0,
                                   DonGiaBan = ParseDec((string)ct.Element("DonGiaBan")),
                                   ThanhTien = ParseDec((string)ct.Element("ThanhTien"))
                               }).ToList();

            var linesByHd = joinedLines
                .GroupBy(l => l.MaHD, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            // 2. Join HoaDon + KhachHang + Left Join NhanVien (5-file multi-XML join)
            var allJoined = (from hd in hdDoc.Root.Elements("HoaDon")
                             join kh in khDoc.Root.Elements("KhachHang")
                               on ((string)hd.Attribute("MaKH") ?? "").ToUpperInvariant()
                               equals ((string)kh.Attribute("MaKH") ?? "").ToUpperInvariant()
                             join nv in nvDoc.Root.Elements("NhanVien")
                               on ((string)hd.Attribute("MaNV") ?? "").ToUpperInvariant()
                               equals ((string)nv.Attribute("MaNV") ?? "").ToUpperInvariant() into nvGroup
                             from nvMatch in nvGroup.DefaultIfEmpty()
                             let maHD = (string)hd.Attribute("MaHD") ?? ""
                             orderby (string)hd.Element("NgayLap") descending, maHD descending
                             select new HoaDonJoinedViewModel
                             {
                                 MaHD = maHD,
                                 NgayLap = (string)hd.Element("NgayLap") ?? "",
                                 MaKH = (string)hd.Attribute("MaKH") ?? "",
                                 TenKH = (string)kh.Element("HoTen") ?? "",
                                 HangKH = (string)kh.Attribute("HangThanhVien") ?? "Thường",
                                 MaNV = (string)hd.Attribute("MaNV") ?? "",
                                 TenNV = nvMatch != null ? (string)nvMatch.Element("HoTen") : "Hệ thống Online",
                                 PhuongThucTT = (string)hd.Element("PhuongThucTT") ?? "",
                                 TrangThai = (string)hd.Attribute("TrangThai") ?? "",
                                 TongTien = ParseDec((string)hd.Element("TongTien")),
                                 DiaChiGiao = (string)hd.Element("DiaChiGiao") ?? "",
                                 GhiChu = (string)hd.Element("GhiChu") ?? "",
                                 ChiTiets = linesByHd.TryGetValue(maHD, out var list) ? list : new List<HoaDonLineViewModel>()
                             }).ToList();

            // 3. Lọc theo Where
            IEnumerable<HoaDonJoinedViewModel> filtered = allJoined;
            if (!string.IsNullOrWhiteSpace(trangThai))
            {
                filtered = filtered.Where(h => string.Equals(h.TrangThai, trangThai.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(maKH))
            {
                filtered = filtered.Where(h => string.Equals(h.MaKH, maKH.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                string kw = VietnameseHelper.RemoveDiacritics(tuKhoa.Trim());
                filtered = filtered.Where(h =>
                    VietnameseHelper.RemoveDiacritics(h.MaHD).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(h.TenKH).Contains(kw) ||
                    VietnameseHelper.RemoveDiacritics(h.TenNV).Contains(kw) ||
                    h.ChiTiets.Any(c => VietnameseHelper.RemoveDiacritics(c.TenSP).Contains(kw)));
            }

            var filteredList = filtered.ToList();

            // 4. Các truy vấn phân tích LINQ to XML (Sum / Avg / Min / Max / GroupBy / Distinct)
            var activeOrders = allJoined.Where(h => !string.Equals(h.TrangThai, "Đã hủy", StringComparison.OrdinalIgnoreCase)).ToList();
            decimal sumRev = activeOrders.Sum(h => h.TongTien);
            decimal avgRev = activeOrders.Count > 0 ? Math.Round(activeOrders.Average(h => h.TongTien), 0) : 0;
            decimal maxRev = activeOrders.Count > 0 ? activeOrders.Max(h => h.TongTien) : 0;
            decimal minRev = activeOrders.Count > 0 ? activeOrders.Min(h => h.TongTien) : 0;

            var distinctBrands = spDoc.Root.Elements("SanPham")
                .Select(s => ((string)s.Element("HangSX") ?? "").Trim())
                .Where(b => !string.IsNullOrEmpty(b))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(b => b)
                .ToList();

            var activeHdSet = new HashSet<string>(activeOrders.Select(h => h.MaHD), StringComparer.OrdinalIgnoreCase);
            var dmRevenue = (from dm in dmList
                             let dmSps = spList.Where(s => string.Equals(s.MaDM, dm.MaDM, StringComparison.OrdinalIgnoreCase)).ToList()
                             let dmSpCodes = new HashSet<string>(dmSps.Select(s => s.MaSP), StringComparer.OrdinalIgnoreCase)
                             let dmSales = joinedLines.Where(l => activeHdSet.Contains(l.MaHD) && dmSpCodes.Contains(l.MaSP)).ToList()
                             select new CategoryRevenueStat
                             {
                                 MaDM = dm.MaDM,
                                 TenDM = dm.TenDM,
                                 SoSanPham = dmSps.Count,
                                 TongSoLuongBan = dmSales.Sum(l => l.SoLuong),
                                 DoanhThu = dmSales.Sum(l => l.ThanhTien)
                             })
                             .OrderByDescending(x => x.DoanhThu)
                             .ToList();

            var topCustomers = activeOrders
                .GroupBy(h => new { h.MaKH, h.TenKH, h.HangKH })
                .Select(g => new CustomerSpendStat
                {
                    MaKH = g.Key.MaKH,
                    TenKH = g.Key.TenKH,
                    HangThanhVien = g.Key.HangKH,
                    SoHoaDon = g.Count(),
                    TongChiTieu = g.Sum(x => x.TongTien)
                })
                .OrderByDescending(x => x.TongChiTieu)
                .ToList();

            return new HoaDonAnalyticsViewModel
            {
                DanhSachHoaDon = filteredList,
                KhachHangs = khList,
                NhanViens = nvList,
                SanPhams = spList,
                FilterTrangThai = trangThai ?? string.Empty,
                FilterMaKH = maKH ?? string.Empty,
                FilterTuKhoa = tuKhoa ?? string.Empty,
                TongDoanhThu = sumRev,
                DonHangTrungBinh = avgRev,
                DonHangCaoNhat = maxRev,
                DonHangThapNhat = minRev,
                CacHangSXDistinct = distinctBrands,
                DoanhThuTheoDanhMuc = dmRevenue,
                TopKhachHang = topCustomers
            };
        }

        /// <summary>
        /// Tạo đơn hàng trực tuyến nguyên tử từ Giỏ hàng:
        /// Kiểm tra thông tin khách hàng và tồn kho toàn bộ mặt hàng TRƯỚC KHI tạo khách hàng mới
        /// nhằm tránh phát sinh bản ghi KhachHang mồ côi nếu đơn hàng thất bại.
        /// </summary>
        public (bool ok, string message, HoaDonModel hoaDon, KhachHangModel khachHang, List<HoaDonLineViewModel> lines) CreateOnlineOrder(
            CheckoutRequest req,
            List<(string maSP, int soLuong)> items,
            string preferredMaKH = null)
        {
            if (req == null)
                return (false, "Thiếu thông tin đặt hàng.", null, null, null);

            if (string.IsNullOrWhiteSpace(req.DiaChiGiao))
                return (false, "Vui lòng nhập đầy đủ Họ tên, Số điện thoại và Địa chỉ giao hàng.", null, null, null);

            string custErr = DanhMucXmlService.ValidateCustomerFields(req.HoTen, req.SoDT, req.Email, req.DiaChiGiao);
            if (custErr != null)
                return (false, custErr, null, null, null);

            string note = string.IsNullOrWhiteSpace(req.GhiChu)
                ? "Đặt hàng trực tuyến qua NovaTech Store"
                : req.GhiChu;

            string orderMetaErr = ValidateOrderMetadata(req.PhuongThucTT, req.DiaChiGiao, note, "Chờ xác nhận");
            if (orderMetaErr != null)
                return (false, orderMetaErr, null, null, null);

            var (itemsOk, itemsErr, groupedItems) = ValidateAndGroupOrderItems(items);
            if (!itemsOk)
                return (false, itemsErr, null, null, null);

            lock (_store.SyncRoot)
            {
                // Kiểm tra tồn kho toàn bộ TRƯỚC KHI tạo khách hàng mới trong KhachHang.xml
                var spDoc = _store.LoadXDoc("SanPham.xml");
                var (stockOk, stockErr, _) = ValidateStock(spDoc, groupedItems);
                if (!stockOk)
                    return (false, stockErr, null, null, null);

                // Tồn kho hợp lệ 100% -> ưu tiên gắn vào hồ sơ khách hàng đang đăng nhập (nếu có), ngược lại tìm/tạo theo SĐT
                KhachHangModel customer = null;
                if (!string.IsNullOrWhiteSpace(preferredMaKH))
                {
                    customer = _danhMucService.GetAllKhachHang()
                        .FirstOrDefault(k => string.Equals(k.MaKH, preferredMaKH.Trim(), StringComparison.OrdinalIgnoreCase));
                }

                if (customer == null)
                {
                    var (custOk, custMsg, createdOrFound) = _danhMucService.FindOrCreateCustomer(req.HoTen, req.SoDT, req.Email, req.DiaChiGiao);
                    if (!custOk || createdOrFound == null)
                        return (false, custMsg, null, null, null);
                    customer = createdOrFound;
                }

                var (ok, message, hoaDon, lines) = CreateOrder(
                    customer.MaKH,
                    string.Empty,
                    req.PhuongThucTT,
                    req.DiaChiGiao,
                    note,
                    items,
                    "Chờ xác nhận");

                return (ok, message, hoaDon, customer, lines);
            }
        }

        /// <summary>
        /// Tạo đơn hàng mới từ Giỏ hàng Storefront hoặc từ Trang Quản trị:
        /// Kiểm tra MaKH, MaNV, trạng thái, độ dài trường &amp; tồn kho -> Tạo HoaDon + CTHoaDon -> Trừ tồn kho trong SanPham.xml (nguyên tử trong lock).
        /// </summary>
        public (bool ok, string message, HoaDonModel hoaDon, List<HoaDonLineViewModel> lines) CreateOrder(
            string maKH,
            string maNV,
            string phuongThucTT,
            string diaChiGiao,
            string ghiChu,
            List<(string maSP, int soLuong)> items,
            string trangThai = "Chờ xác nhận")
        {
            if (string.IsNullOrWhiteSpace(maKH))
                return (false, "Mã khách hàng (MaKH) không được để trống.", null, null);

            string orderMetaErr = ValidateOrderMetadata(phuongThucTT, diaChiGiao, ghiChu, trangThai);
            if (orderMetaErr != null)
                return (false, orderMetaErr, null, null);

            var (itemsOk, itemsErr, groupedItems) = ValidateAndGroupOrderItems(items);
            if (!itemsOk)
                return (false, itemsErr, null, null);

            string cleanMaKH = XmlStore.SanitizeXmlText(maKH.Trim().ToUpperInvariant());
            string cleanMaNV = XmlStore.SanitizeXmlText((maNV ?? string.Empty).Trim().ToUpperInvariant());

            lock (_store.SyncRoot)
            {
                var khDoc = _store.LoadXDoc("KhachHang.xml");
                bool khExists = khDoc.Root.Elements("KhachHang")
                    .Any(x => string.Equals((string)x.Attribute("MaKH"), cleanMaKH, StringComparison.OrdinalIgnoreCase));
                if (!khExists)
                    return (false, $"Khách hàng '{cleanMaKH}' không tồn tại trong KhachHang.xml.", null, null);

                var nvDoc = _store.LoadXDoc("NhanVien.xml");
                var allNvs = nvDoc.Root.Elements("NhanVien")
                    .Select(x => ((string)x.Attribute("MaNV") ?? string.Empty).Trim().ToUpperInvariant())
                    .Where(x => !string.IsNullOrEmpty(x))
                    .ToList();

                string resolvedNv;
                if (!string.IsNullOrEmpty(cleanMaNV))
                {
                    if (!allNvs.Any(n => string.Equals(n, cleanMaNV, StringComparison.OrdinalIgnoreCase)))
                        return (false, $"Nhân viên '{cleanMaNV}' không tồn tại trong NhanVien.xml.", null, null);
                    resolvedNv = cleanMaNV;
                }
                else
                {
                    resolvedNv = allNvs.FirstOrDefault(n => string.Equals(n, "NV02", StringComparison.OrdinalIgnoreCase))
                        ?? allNvs.FirstOrDefault()
                        ?? string.Empty;
                }

                var spDoc = _store.LoadXDoc("SanPham.xml");
                var hdDoc = _store.LoadXDoc("HoaDon.xml");
                var ctDoc = _store.LoadXDoc("CTHoaDon.xml");

                var (stockOk, stockErr, spNodes) = ValidateStock(spDoc, groupedItems);
                if (!stockOk)
                    return (false, stockErr, null, null);

                // Sinh mã HD mới (HD009, HD010...)
                int maxNum = 0;
                foreach (var h in hdDoc.Root.Elements("HoaDon"))
                {
                    var m = Regex.Match((string)h.Attribute("MaHD") ?? "", @"(\d+)$");
                    if (m.Success && int.TryParse(m.Groups[1].Value, out int n) && n > maxNum) maxNum = n;
                }
                string newMaHD = $"HD{(maxNum + 1):D3}";

                decimal total = 0;
                var createdLines = new List<HoaDonLineViewModel>();
                var ctElements = new List<XElement>();

                foreach (var it in groupedItems)
                {
                    var spEl = spNodes[it.MaSP];
                    decimal price = ParseDec((string)spEl.Element("DonGia"));
                    decimal lineTotal = price * it.SoLuong;
                    total += lineTotal;

                    int currentStock = int.TryParse((string)spEl.Element("SoLuongTon"), out var t) ? t : 0;
                    spEl.SetElementValue("SoLuongTon", (currentStock - it.SoLuong).ToString(CultureInfo.InvariantCulture));

                    ctElements.Add(new XElement("CTHoaDon",
                        new XAttribute("MaHD", newMaHD),
                        new XAttribute("MaSP", it.MaSP),
                        new XElement("SoLuong", it.SoLuong.ToString(CultureInfo.InvariantCulture)),
                        new XElement("DonGiaBan", Math.Round(price, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)),
                        new XElement("ThanhTien", Math.Round(lineTotal, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture))));

                    createdLines.Add(new HoaDonLineViewModel
                    {
                        MaHD = newMaHD,
                        MaSP = it.MaSP,
                        TenSP = (string)spEl.Element("TenSP") ?? "",
                        HangSX = (string)spEl.Element("HangSX") ?? "",
                        SoLuong = it.SoLuong,
                        DonGiaBan = price,
                        ThanhTien = lineTotal
                    });
                }

                string ngayLap = DateTime.Today.ToString("yyyy-MM-dd");
                string safePt = XmlStore.SanitizeXmlText(string.IsNullOrWhiteSpace(phuongThucTT) ? "Chuyển khoản" : phuongThucTT.Trim());
                string safeDc = XmlStore.SanitizeXmlText((diaChiGiao ?? string.Empty).Trim());
                string safeGc = XmlStore.SanitizeXmlText((ghiChu ?? string.Empty).Trim());

                var hdModel = new HoaDonModel
                {
                    MaHD = newMaHD,
                    MaKH = cleanMaKH,
                    MaNV = resolvedNv,
                    TrangThai = trangThai.Trim(),
                    NgayLap = ngayLap,
                    PhuongThucTT = safePt,
                    TongTien = total,
                    DiaChiGiao = safeDc,
                    GhiChu = safeGc
                };

                var hdElem = new XElement("HoaDon",
                    new XAttribute("MaHD", hdModel.MaHD),
                    new XAttribute("MaKH", hdModel.MaKH),
                    new XAttribute("MaNV", hdModel.MaNV),
                    new XAttribute("TrangThai", hdModel.TrangThai),
                    new XElement("NgayLap", hdModel.NgayLap),
                    new XElement("PhuongThucTT", hdModel.PhuongThucTT),
                    new XElement("TongTien", Math.Round(hdModel.TongTien, 0, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)),
                    new XElement("DiaChiGiao", hdModel.DiaChiGiao),
                    new XElement("GhiChu", hdModel.GhiChu));

                hdDoc.Root.Add(hdElem);
                foreach (var cEl in ctElements) ctDoc.Root.Add(cEl);

                _store.SaveXDoc(spDoc, "SanPham.xml");
                _store.SaveXDoc(hdDoc, "HoaDon.xml");
                _store.SaveXDoc(ctDoc, "CTHoaDon.xml");

                return (true, $"Đã tạo hóa đơn {newMaHD} (Tổng tiền: {VietnameseHelper.FormatMoney(total)}) và cập nhật tồn kho thành công.", hdModel, createdLines);
            }
        }

        public (bool ok, string message) UpdateStatus(string maHD, string trangThai)
        {
            if (string.IsNullOrWhiteSpace(maHD))
                return (false, "Mã hóa đơn không hợp lệ.");

            string newStatus = (trangThai ?? string.Empty).Trim();
            if (!AllowedStatuses.Contains(newStatus))
                return (false, "Trạng thái hóa đơn không hợp lệ.");

            string code = maHD.Trim();
            lock (_store.SyncRoot)
            {
                var hdDoc = _store.LoadXDoc("HoaDon.xml");
                var el = hdDoc.Root.Elements("HoaDon")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaHD"), code, StringComparison.OrdinalIgnoreCase));
                if (el == null) return (false, $"Không tìm thấy hóa đơn '{code}'.");

                string oldStatus = ((string)el.Attribute("TrangThai") ?? string.Empty).Trim();
                if (string.Equals(oldStatus, newStatus, StringComparison.Ordinal))
                    return (true, $"Hóa đơn {code} hiện đã ở trạng thái '{newStatus}'.");

                bool wasCancelled = string.Equals(oldStatus, "Đã hủy", StringComparison.OrdinalIgnoreCase);
                bool isCancelling = string.Equals(newStatus, "Đã hủy", StringComparison.OrdinalIgnoreCase);

                if (!wasCancelled && isCancelling)
                {
                    // Hoạt động -> Đã hủy: hoàn tồn kho
                    var (stockOk, stockErr) = ApplyOrderStockDelta(code, restore: true);
                    if (!stockOk) return (false, stockErr);
                }
                else if (wasCancelled && !isCancelling)
                {
                    // Đã hủy -> Hoạt động: trừ lại tồn kho (ngăn lạm phát tồn kho ảo & kiểm tra đủ hàng trước khi đổi)
                    var (stockOk, stockErr) = ApplyOrderStockDelta(code, restore: false);
                    if (!stockOk) return (false, stockErr);
                }

                el.SetAttributeValue("TrangThai", newStatus);
                _store.SaveXDoc(hdDoc, "HoaDon.xml");

                string stockNote = (!wasCancelled && isCancelling)
                    ? " (đã hoàn trả tồn kho)"
                    : (wasCancelled && !isCancelling)
                        ? " (đã trừ lại tồn kho tương ứng)"
                        : string.Empty;
                return (true, $"Đã cập nhật trạng thái hóa đơn {code} → {newStatus}{stockNote}.");
            }
        }

        public (bool ok, string message) DeleteOrder(string maHD)
        {
            if (string.IsNullOrWhiteSpace(maHD))
                return (false, "Mã hóa đơn không hợp lệ.");

            string code = maHD.Trim();
            lock (_store.SyncRoot)
            {
                var hdDoc = _store.LoadXDoc("HoaDon.xml");
                var ctDoc = _store.LoadXDoc("CTHoaDon.xml");

                var hd = hdDoc.Root.Elements("HoaDon")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaHD"), code, StringComparison.OrdinalIgnoreCase));
                if (hd == null) return (false, $"Không tìm thấy hóa đơn '{code}'.");

                string oldStatus = ((string)hd.Attribute("TrangThai") ?? string.Empty).Trim();
                bool wasCancelled = string.Equals(oldStatus, "Đã hủy", StringComparison.OrdinalIgnoreCase);
                if (!wasCancelled)
                {
                    ApplyOrderStockDelta(code, restore: true);
                }

                var cts = ctDoc.Root.Elements("CTHoaDon")
                    .Where(x => string.Equals((string)x.Attribute("MaHD"), code, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                foreach (var c in cts) c.Remove();
                hd.Remove();

                _store.SaveXDoc(ctDoc, "CTHoaDon.xml");
                _store.SaveXDoc(hdDoc, "HoaDon.xml");
                return (true, $"Đã xóa hóa đơn {code} cùng {cts.Count} dòng chi tiết.");
            }
        }

        private (bool ok, string message) ApplyOrderStockDelta(string maHD, bool restore)
        {
            var ctDoc = _store.LoadXDoc("CTHoaDon.xml");
            var spDoc = _store.LoadXDoc("SanPham.xml");
            var lines = ctDoc.Root.Elements("CTHoaDon")
                .Where(c => string.Equals((string)c.Attribute("MaHD"), maHD, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var targets = new List<(XElement Sp, int NewStock)>();
            foreach (var c in lines)
            {
                string maSP = (string)c.Attribute("MaSP") ?? string.Empty;
                int qty = int.TryParse((string)c.Element("SoLuong"), out var q) ? q : 0;
                if (qty <= 0) continue;

                var sp = spDoc.Root.Elements("SanPham")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaSP"), maSP, StringComparison.OrdinalIgnoreCase));

                if (sp == null)
                {
                    if (!restore)
                        return (false, $"Không thể kích hoạt lại hóa đơn {maHD}: sản phẩm '{maSP}' không còn tồn tại trong kho.");
                    continue;
                }

                int cur = int.TryParse((string)sp.Element("SoLuongTon"), out var t) ? t : 0;
                long updated = restore ? (long)cur + qty : (long)cur - qty;
                if (!restore && updated < 0)
                {
                    return (false, $"Không thể khôi phục hóa đơn {maHD}: sản phẩm '{(string)sp.Element("TenSP")}' chỉ còn {cur} chiếc trong kho (cần {qty}).");
                }
                if (updated > int.MaxValue)
                {
                    return (false, $"Tồn kho sản phẩm '{maSP}' vượt quá giới hạn cho phép.");
                }

                targets.Add((sp, (int)updated));
            }

            foreach (var (sp, newStock) in targets)
            {
                sp.SetElementValue("SoLuongTon", newStock.ToString(CultureInfo.InvariantCulture));
            }
            _store.SaveXDoc(spDoc, "SanPham.xml");
            return (true, string.Empty);
        }

        private static string ValidateOrderMetadata(string phuongThucTT, string diaChiGiao, string ghiChu, string trangThai)
        {
            string st = (trangThai ?? string.Empty).Trim();
            if (!AllowedInitialStatuses.Contains(st))
                return "Trạng thái khởi tạo hóa đơn không hợp lệ (chỉ chấp nhận Chờ xác nhận, Đang giao hoặc Hoàn thành).";

            string pt = XmlStore.SanitizeXmlText(string.IsNullOrWhiteSpace(phuongThucTT) ? "Chuyển khoản" : phuongThucTT.Trim());
            if (pt.Length > 50)
                return "Phương thức thanh toán không được vượt quá 50 ký tự.";

            if (XmlStore.SanitizeXmlText((diaChiGiao ?? string.Empty).Trim()).Length > 250)
                return "Địa chỉ giao hàng không được vượt quá 250 ký tự.";

            if (XmlStore.SanitizeXmlText((ghiChu ?? string.Empty).Trim()).Length > 300)
                return "Ghi chú hóa đơn không được vượt quá 300 ký tự.";

            return null;
        }

        private static (bool ok, string error, List<(string MaSP, int SoLuong)> grouped) ValidateAndGroupOrderItems(List<(string maSP, int soLuong)> items)
        {
            if (items == null || items.Count == 0)
                return (false, "Đơn hàng phải có ít nhất 1 sản phẩm.", null);

            var totals = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            foreach (var (maSP, soLuong) in items)
            {
                if (string.IsNullOrWhiteSpace(maSP))
                    return (false, "Tồn tại dòng sản phẩm bị trống mã sản phẩm.", null);
                if (soLuong <= 0)
                    return (false, $"Số lượng đặt mua cho sản phẩm '{maSP.Trim()}' phải lớn hơn 0.", null);

                string key = XmlStore.SanitizeXmlText(maSP.Trim().ToUpperInvariant());
                totals.TryGetValue(key, out long prev);
                long sum = prev + soLuong;
                if (sum > int.MaxValue)
                    return (false, $"Tổng số lượng đặt mua cho sản phẩm '{key}' vượt quá giới hạn cho phép.", null);
                totals[key] = sum;
            }

            if (totals.Count == 0)
                return (false, "Đơn hàng phải có ít nhất 1 sản phẩm hợp lệ.", null);

            return (true, null, totals.Select(kv => (kv.Key, (int)kv.Value)).ToList());
        }

        private static (bool ok, string error, Dictionary<string, XElement> spNodes) ValidateStock(
            XDocument spDoc,
            List<(string MaSP, int SoLuong)> groupedItems)
        {
            var spNodes = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in groupedItems)
            {
                var spEl = spDoc.Root.Elements("SanPham")
                    .FirstOrDefault(x => string.Equals((string)x.Attribute("MaSP"), it.MaSP, StringComparison.OrdinalIgnoreCase));
                if (spEl == null)
                    return (false, $"Sản phẩm '{it.MaSP}' không tồn tại.", null);

                int ton = int.TryParse((string)spEl.Element("SoLuongTon"), out var t) ? t : 0;
                if (ton < it.SoLuong)
                    return (false, $"Sản phẩm '{(string)spEl.Element("TenSP")}' chỉ còn {ton} chiếc trong kho (yêu cầu {it.SoLuong}).", null);

                spNodes[it.MaSP] = spEl;
            }

            return (true, null, spNodes);
        }

        /// <summary>
        /// Biến đổi trực tiếp dữ liệu XML sang trang Báo cáo HTML bằng cây đối tượng XElement (LINQ to XML → HTML).
        /// </summary>
        public (string fileName, string url) ExportXElementHtmlReport()
        {
            var analytics = BuildAnalyticsViewModel();
            const string outFile = "BaoCaoDoanhThu.html";

            var html = new XElement("html",
                new XAttribute("lang", "vi"),
                new XElement("head",
                    new XElement("meta", new XAttribute("charset", "utf-8")),
                    new XElement("title", "Báo cáo Doanh thu & Danh mục — NovaTech Store"),
                    new XElement("style",
                        "body{font-family:'Segoe UI',Arial,sans-serif;background:#f7f6f2;color:#111113;padding:24px;margin:0}" +
                        ".box{max-width:1040px;margin:0 auto;background:#fff;border:1px solid #e4e2da;border-radius:12px;padding:24px}" +
                        "h1{margin:0 0 6px;font-size:21px;color:#111113} h2{margin:22px 0 10px;font-size:16px;color:#c2410c}" +
                        "table{width:100%;border-collapse:collapse;font-size:13.5px;margin-top:8px}" +
                        "th{background:#111113;color:#fff;text-align:left;padding:9px 12px} td{padding:9px 12px;border-bottom:1px solid #e4e2da}" +
                        ".num{text-align:right} .kpis{display:flex;gap:14px;flex-wrap:wrap;margin:14px 0}" +
                        ".kpi{flex:1;min-width:180px;background:#fff7ed;border-left:4px solid #ea580c;border-radius:8px;padding:12px 14px}")),
                new XElement("body",
                    new XElement("div", new XAttribute("class", "box"),
                        new XElement("h1", "BÁO CÁO PHÂN TÍCH DOANH THU ĐIỆN TỬ"),
                        new XElement("p", $"Thời gian xuất báo cáo: {DateTime.Now:dd/MM/yyyy HH:mm:ss} — NovaTech Store"),
                        new XElement("div", new XAttribute("class", "kpis"),
                            new XElement("div", new XAttribute("class", "kpi"), new XElement("small", "Tổng doanh thu"), new XElement("div", new XElement("strong", VietnameseHelper.FormatMoney(analytics.TongDoanhThu)))),
                            new XElement("div", new XAttribute("class", "kpi"), new XElement("small", "Giá trị đơn trung bình"), new XElement("div", new XElement("strong", VietnameseHelper.FormatMoney(analytics.DonHangTrungBinh)))),
                            new XElement("div", new XAttribute("class", "kpi"), new XElement("small", "Đơn hàng cao nhất"), new XElement("div", new XElement("strong", VietnameseHelper.FormatMoney(analytics.DonHangCaoNhat)))),
                            new XElement("div", new XAttribute("class", "kpi"), new XElement("small", "Đơn hàng thấp nhất"), new XElement("div", new XElement("strong", VietnameseHelper.FormatMoney(analytics.DonHangThapNhat))))
                        ),
                        new XElement("h2", "1. Tổng hợp doanh thu theo Danh mục"),
                        new XElement("table",
                            new XElement("thead",
                                new XElement("tr",
                                    new XElement("th", "Mã DM"),
                                    new XElement("th", "Tên danh mục"),
                                    new XElement("th", new XAttribute("class", "num"), "Số sản phẩm"),
                                    new XElement("th", new XAttribute("class", "num"), "SL đã bán"),
                                    new XElement("th", new XAttribute("class", "num"), "Doanh thu"))),
                            new XElement("tbody",
                                analytics.DoanhThuTheoDanhMuc.Select(d =>
                                    new XElement("tr",
                                        new XElement("td", d.MaDM),
                                        new XElement("td", d.TenDM),
                                        new XElement("td", new XAttribute("class", "num"), d.SoSanPham),
                                        new XElement("td", new XAttribute("class", "num"), d.TongSoLuongBan),
                                        new XElement("td", new XAttribute("class", "num"), VietnameseHelper.FormatMoney(d.DoanhThu)))))),
                        new XElement("h2", "2. Danh sách Hóa đơn chi tiết"),
                        new XElement("table",
                            new XElement("thead",
                                new XElement("tr",
                                    new XElement("th", "Mã HĐ"),
                                    new XElement("th", "Ngày lập"),
                                    new XElement("th", "Khách hàng"),
                                    new XElement("th", "Nhân viên"),
                                    new XElement("th", "Trạng thái"),
                                    new XElement("th", new XAttribute("class", "num"), "Tổng tiền"))),
                            new XElement("tbody",
                                analytics.DanhSachHoaDon.Select(h =>
                                    new XElement("tr",
                                        new XElement("td", h.MaHD),
                                        new XElement("td", h.NgayLap),
                                        new XElement("td", $"{h.TenKH} ({h.HangKH})"),
                                        new XElement("td", h.TenNV),
                                        new XElement("td", h.TrangThai),
                                        new XElement("td", new XAttribute("class", "num"), VietnameseHelper.FormatMoney(h.TongTien)))))),
                        new XElement("p", new XAttribute("style", "margin-top:18px;font-size:12.5px;color:#64748b"),
                            $"Thương hiệu phân phối: {string.Join(", ", analytics.CacHangSXDistinct)}"))));

            string fullHtml = "<!DOCTYPE html>\n" + html.ToString();
            _store.SaveExportText(fullHtml, outFile);
            return (outFile, _store.ExportUrl(outFile));
        }

        private static decimal ParseDec(string s) =>
            decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }
}
