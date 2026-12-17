using System.Collections.Generic;

namespace WebBanHangDienTu.Models
{
    public class StorefrontViewModel
    {
        public List<DanhMucModel> DanhMucs { get; set; } = new List<DanhMucModel>();
        public List<SanPhamModel> SanPhams { get; set; } = new List<SanPhamModel>();
        public List<TinTucRssModel> TinTucs { get; set; } = new List<TinTucRssModel>();
        public string MaDM { get; set; } = string.Empty;
        public string HangSX { get; set; } = string.Empty;
        public string TuKhoa { get; set; } = string.Empty;
        public string KhoangGia { get; set; } = string.Empty;
        public string SapXep { get; set; } = "noibat";
        public int TongSanPhamHeThong { get; set; }
        public bool ShowGroupedStorefront { get; set; }
        public List<FlashDealItem> FlashDeals { get; set; } = new List<FlashDealItem>();
        public List<CategorySectionViewModel> CategorySections { get; set; } = new List<CategorySectionViewModel>();
        public List<QuickCategoryTile> QuickCategories { get; set; } = new List<QuickCategoryTile>();
        public Dictionary<string, ProductCardMeta> CardMetas { get; set; } = new Dictionary<string, ProductCardMeta>();
        public Dictionary<string, string> NewsThumbnails { get; set; } = new Dictionary<string, string>();
    }

    public class ProductDetailViewModel
    {
        public SanPhamModel SanPham { get; set; }
        public DanhMucModel DanhMuc { get; set; }
        public List<SanPhamModel> SanPhamLienQuan { get; set; } = new List<SanPhamModel>();
        public ProductMerchandisingProfile Merchandising { get; set; } = new ProductMerchandisingProfile();
        public Dictionary<int, int> StarCounts { get; set; } = new Dictionary<int, int>();
        public int? FilterStar { get; set; }
    }

    public class CartViewModel
    {
        public List<CartItemModel> Items { get; set; } = new List<CartItemModel>();
        public decimal TongTien { get; set; }
        public int TongSoLuong { get; set; }
        public CheckoutRequest Prefill { get; set; } = new CheckoutRequest();
    }

    public class CheckoutRequest
    {
        public string HoTen { get; set; } = string.Empty;
        public string SoDT { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DiaChiGiao { get; set; } = string.Empty;
        public string PhuongThucTT { get; set; } = "Chuyển khoản";
        public string GhiChu { get; set; } = string.Empty;
    }

    public class OrderSuccessViewModel
    {
        public HoaDonModel HoaDon { get; set; }
        public KhachHangModel KhachHang { get; set; }
        public List<HoaDonLineViewModel> ChiTiets { get; set; } = new List<HoaDonLineViewModel>();
    }

    public class AdminDashboardViewModel
    {
        public int TongSanPham { get; set; }
        public int TongDanhMuc { get; set; }
        public int TongNhanVien { get; set; }
        public int TongKhachHang { get; set; }
        public int TongHoaDon { get; set; }
        public decimal TongDoanhThu { get; set; }
        public int TongTonKho { get; set; }
        public bool SqlConnected { get; set; }
        public string SqlStatusMessage { get; set; } = string.Empty;
        public List<HoaDonJoinedViewModel> HoaDonMoiNhat { get; set; } = new List<HoaDonJoinedViewModel>();
        public List<SanPhamModel> SanPhamSapHet { get; set; } = new List<SanPhamModel>();
    }

    public class ProductCrudViewModel
    {
        public List<SanPhamModel> DanhSach { get; set; } = new List<SanPhamModel>();
        public List<DanhMucModel> DanhMucs { get; set; } = new List<DanhMucModel>();
        public SanPhamModel DangChon { get; set; } = new SanPhamModel();
        public int CurrentIndex { get; set; }
        public string TuKhoa { get; set; } = string.Empty;
        public string MaDM { get; set; } = string.Empty;
        public bool IsEditMode { get; set; }
    }

    public class MasterDataViewModel
    {
        public string ActiveTab { get; set; } = "danhmuc";
        public List<DanhMucModel> DanhMucs { get; set; } = new List<DanhMucModel>();
        public List<NhanVienModel> NhanViens { get; set; } = new List<NhanVienModel>();
        public List<KhachHangModel> KhachHangs { get; set; } = new List<KhachHangModel>();
        public List<TaiKhoanModel> TaiKhoans { get; set; } = new List<TaiKhoanModel>();
    }

    public class HoaDonLineViewModel
    {
        public string MaHD { get; set; } = string.Empty;
        public string MaSP { get; set; } = string.Empty;
        public string TenSP { get; set; } = string.Empty;
        public string HangSX { get; set; } = string.Empty;
        public string TenDM { get; set; } = string.Empty;
        public int SoLuong { get; set; }
        public decimal DonGiaBan { get; set; }
        public decimal ThanhTien { get; set; }
    }

    public class HoaDonJoinedViewModel
    {
        public string MaHD { get; set; } = string.Empty;
        public string NgayLap { get; set; } = string.Empty;
        public string MaKH { get; set; } = string.Empty;
        public string TenKH { get; set; } = string.Empty;
        public string HangKH { get; set; } = string.Empty;
        public string MaNV { get; set; } = string.Empty;
        public string TenNV { get; set; } = string.Empty;
        public string PhuongThucTT { get; set; } = string.Empty;
        public string TrangThai { get; set; } = string.Empty;
        public decimal TongTien { get; set; }
        public string DiaChiGiao { get; set; } = string.Empty;
        public string GhiChu { get; set; } = string.Empty;
        public List<HoaDonLineViewModel> ChiTiets { get; set; } = new List<HoaDonLineViewModel>();
    }

    public class CategoryRevenueStat
    {
        public string MaDM { get; set; } = string.Empty;
        public string TenDM { get; set; } = string.Empty;
        public int SoSanPham { get; set; }
        public int TongSoLuongBan { get; set; }
        public decimal DoanhThu { get; set; }
    }

    public class CustomerSpendStat
    {
        public string MaKH { get; set; } = string.Empty;
        public string TenKH { get; set; } = string.Empty;
        public string HangThanhVien { get; set; } = string.Empty;
        public int SoHoaDon { get; set; }
        public decimal TongChiTieu { get; set; }
    }

    public class HoaDonAnalyticsViewModel
    {
        public List<HoaDonJoinedViewModel> DanhSachHoaDon { get; set; } = new List<HoaDonJoinedViewModel>();
        public List<KhachHangModel> KhachHangs { get; set; } = new List<KhachHangModel>();
        public List<NhanVienModel> NhanViens { get; set; } = new List<NhanVienModel>();
        public List<SanPhamModel> SanPhams { get; set; } = new List<SanPhamModel>();
        public string FilterTrangThai { get; set; } = string.Empty;
        public string FilterMaKH { get; set; } = string.Empty;
        public string FilterTuKhoa { get; set; } = string.Empty;

        // 6 kết quả LINQ to XML (Where, OrderBy, Join, GroupBy, Sum/Avg/Min/Max, Distinct)
        public decimal TongDoanhThu { get; set; }
        public decimal DonHangTrungBinh { get; set; }
        public decimal DonHangCaoNhat { get; set; }
        public decimal DonHangThapNhat { get; set; }
        public List<string> CacHangSXDistinct { get; set; } = new List<string>();
        public List<CategoryRevenueStat> DoanhThuTheoDanhMuc { get; set; } = new List<CategoryRevenueStat>();
        public List<CustomerSpendStat> TopKhachHang { get; set; } = new List<CustomerSpendStat>();
        public string ExportedHtmlUrl { get; set; } = string.Empty;
    }

    public class TableSyncStatus
    {
        public string TableName { get; set; } = string.Empty;
        public string XmlFile { get; set; } = string.Empty;
        public int SqlRows { get; set; }
        public int XmlNodes { get; set; }
        public string Status => SqlRows == XmlNodes ? "Khớp" : "Lệch số bản ghi";
    }

    public class XsdValidationErrorItem
    {
        public string Severity { get; set; } = string.Empty;
        public int LineNumber { get; set; }
        public int LinePosition { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class XsdValidationResult
    {
        public string Title { get; set; } = string.Empty;
        public string XmlSourceName { get; set; } = string.Empty;
        public string XsdSchemaName { get; set; } = string.Empty;
        public bool IsValid { get; set; }
        public string SampleXmlWithLines { get; set; } = string.Empty;
        public List<XsdValidationErrorItem> Errors { get; set; } = new List<XsdValidationErrorItem>();
    }

    public class SqlXmlViewModel
    {
        public bool SqlConnected { get; set; }
        public string SqlConnectionInfo { get; set; } = string.Empty;
        public List<TableSyncStatus> TableStatuses { get; set; } = new List<TableSyncStatus>();
        public string ActiveOutputTitle { get; set; } = string.Empty;
        public string ActiveOutputContent { get; set; } = string.Empty;
        public string ActiveOutputUrl { get; set; } = string.Empty;
        public string ActiveSecondaryUrl { get; set; } = string.Empty;
        public XsdValidationResult ValidationResult { get; set; }
    }

    public class XsltBrowserViewModel
    {
        public string TemplateKey { get; set; } = "sanpham";
        public string TuKhoa { get; set; } = string.Empty;
        public string MaDM { get; set; } = string.Empty;
        public decimal GiaMax { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public string MaHD { get; set; } = string.Empty;
        public string GioiTinh { get; set; } = string.Empty;
        public string Nguon { get; set; } = "xml";
        public string RenderedHtml { get; set; } = string.Empty;
        public string ExportedHtmlUrl { get; set; } = string.Empty;
        public string ExportedXmlUrl { get; set; } = string.Empty;
        public List<DanhMucModel> DanhMucs { get; set; } = new List<DanhMucModel>();
        public List<HoaDonModel> HoaDons { get; set; } = new List<HoaDonModel>();
    }

    public class LiveSearchItem
    {
        public string Type { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string HighlightedTitle { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string PriceText { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
    }

    public class LiveSearchResponse
    {
        public string Query { get; set; } = string.Empty;
        public string NormalizedQuery { get; set; } = string.Empty;
        public long ElapsedMs { get; set; }
        public int TotalCount { get; set; }
        public List<LiveSearchItem> Items { get; set; } = new List<LiveSearchItem>();
    }

    public class RssApiExplorerViewModel
    {
        public List<TinTucRssModel> TinTucs { get; set; } = new List<TinTucRssModel>();
        public string RssPreviewXml { get; set; } = string.Empty;
        public string ApiSanPhamPreviewXml { get; set; } = string.Empty;
    }

    public class CustomerOrdersViewModel
    {
        public KhachHangModel KhachHang { get; set; }
        public List<HoaDonJoinedViewModel> DonHangs { get; set; } = new List<HoaDonJoinedViewModel>();
    }

    public class CustomerInvoicePrintViewModel
    {
        public HoaDonJoinedViewModel HoaDon { get; set; }
        public KhachHangModel KhachHang { get; set; }
        public string XsltItemsHtml { get; set; } = string.Empty;
        public string BackUrl { get; set; } = "/";
    }

    public class NewsListViewModel
    {
        public string ActiveCategory { get; set; } = string.Empty;
        public List<TinTucRssModel> TinTucs { get; set; } = new List<TinTucRssModel>();
        public Dictionary<string, string> Thumbnails { get; set; } = new Dictionary<string, string>();
    }

    public class RegisterViewModel
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
        public string XacNhanMatKhau { get; set; } = string.Empty;
        public string HoTen { get; set; } = string.Empty;
        public string SoDT { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string DiaChi { get; set; } = string.Empty;
        public string ReturnUrl { get; set; } = string.Empty;
    }
}
