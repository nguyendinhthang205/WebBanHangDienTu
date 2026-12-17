using System.Collections.Generic;

namespace WebBanHangDienTu.Models
{
    public class ProductVariantOption
    {
        public string Label { get; set; } = string.Empty;
        public decimal PriceDelta { get; set; }
        public bool IsDefault { get; set; }
    }

    public class ProductColorOption
    {
        public string Name { get; set; } = string.Empty;
        public string Hex { get; set; } = "#0f172a";
        public string ImageUrl { get; set; } = string.Empty;
        public decimal PriceDelta { get; set; }
        public bool IsDefault { get; set; }
    }

    public class ProductGalleryItem
    {
        public string ImageUrl { get; set; } = string.Empty;
        public string Caption { get; set; } = string.Empty;
        public string Tag { get; set; } = "Sản phẩm";
    }

    public class ProductSpecGroup
    {
        public string GroupTitle { get; set; } = string.Empty;
        public List<KeyValuePair<string, string>> Rows { get; set; } = new List<KeyValuePair<string, string>>();
    }

    public class StoreBranchStock
    {
        public string Province { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public bool InStock { get; set; }
        public string DeliveryNote { get; set; } = string.Empty;
    }

    public class ProductQaItem
    {
        public string MaSP { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public string RoleTag { get; set; } = "Khách hàng";
        public string Date { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
        public string Answer { get; set; } = string.Empty;
    }

    public class ComboAccessoryItem
    {
        public SanPhamModel Product { get; set; }
        public decimal ComboDiscount { get; set; }
        public decimal ComboPrice => Product != null ? (Product.DonGia > ComboDiscount ? Product.DonGia - ComboDiscount : Product.DonGia) : 0;
    }

    public class FlashDealItem
    {
        public SanPhamModel Product { get; set; }
        public int SoldCount { get; set; }
        public int QuotaCount { get; set; }
        public string TabGroup { get; set; } = "all";
        public int ProgressPercent => QuotaCount > 0 ? System.Math.Min(100, SoldCount * 100 / QuotaCount) : 0;
    }

    public class CategorySectionViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string MaDM { get; set; } = string.Empty;
        public string AccentBadge { get; set; } = string.Empty;
        public List<string> Brands { get; set; } = new List<string>();
        public List<SanPhamModel> Products { get; set; } = new List<SanPhamModel>();
    }

    public class QuickCategoryTile
    {
        public string Title { get; set; } = string.Empty;
        public string MaDM { get; set; } = string.Empty;
        public string TuKhoa { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string SubLabel { get; set; } = string.Empty;
    }

    public class ProductCardMeta
    {
        public List<string> ColorHexes { get; set; } = new List<string>();
        public List<string> SpecTags { get; set; } = new List<string>();
        public string PromoNote { get; set; } = string.Empty;
        public bool ZeroInstallment { get; set; } = true;
    }

    public class ProductMerchandisingProfile
    {
        public List<ProductVariantOption> Variants { get; set; } = new List<ProductVariantOption>();
        public List<ProductColorOption> Colors { get; set; } = new List<ProductColorOption>();
        public List<ProductGalleryItem> Gallery { get; set; } = new List<ProductGalleryItem>();
        public List<ProductSpecGroup> SpecGroups { get; set; } = new List<ProductSpecGroup>();
        public List<string> Promotions { get; set; } = new List<string>();
        public List<(string Title, string Desc)> BankOffers { get; set; } = new List<(string, string)>();
        public decimal TradeInMaxBonus { get; set; }
        public List<ComboAccessoryItem> ComboAccessories { get; set; } = new List<ComboAccessoryItem>();
        public List<StoreBranchStock> Branches { get; set; } = new List<StoreBranchStock>();
        public List<ProductQaItem> QaItems { get; set; } = new List<ProductQaItem>();
    }

    public class OrderLookupViewModel
    {
        public string MaHD { get; set; } = string.Empty;
        public string SoDT { get; set; } = string.Empty;
        public bool Searched { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
        public HoaDonJoinedViewModel Order { get; set; }
    }

    public class CompareViewModel
    {
        public List<SanPhamModel> SelectedProducts { get; set; } = new List<SanPhamModel>();
        public List<SanPhamModel> AllProducts { get; set; } = new List<SanPhamModel>();
        public List<(string Label, List<string> Values)> SpecRows { get; set; } = new List<(string, List<string>)>();
    }
}
