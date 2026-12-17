using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    public class StorefrontMerchandisingService
    {
        private readonly XmlStore _store;
        private readonly string _qaFilePath;

        public StorefrontMerchandisingService(XmlStore store)
        {
            _store = store;
            _qaFilePath = Path.Combine(store.ContentRoot, "App_Data", "qa.json");
        }

        public List<QuickCategoryTile> BuildQuickCategories() => new List<QuickCategoryTile>
        {
            new QuickCategoryTile { Title = "Laptop Gaming", MaDM = "DM01", TuKhoa = "rog", ImageUrl = "/images/products/sp01.png", SubLabel = "RTX 40 Series" },
            new QuickCategoryTile { Title = "MacBook Apple", MaDM = "DM01", TuKhoa = "macbook", ImageUrl = "/images/products/sp02.png", SubLabel = "Chip M3 siêu mỏng" },
            new QuickCategoryTile { Title = "iPhone Series", MaDM = "DM02", TuKhoa = "iphone", ImageUrl = "/images/products/sp04.png", SubLabel = "Chính hãng VN/A" },
            new QuickCategoryTile { Title = "iPad & Tablet", MaDM = "DM07", TuKhoa = "", ImageUrl = "/images/products/sp29.jpg", SubLabel = "Apple M4 & Galaxy Tab" },
            new QuickCategoryTile { Title = "Samsung Galaxy S", MaDM = "DM02", TuKhoa = "samsung", ImageUrl = "/images/products/sp05.jpg", SubLabel = "Galaxy AI 2026" },
            new QuickCategoryTile { Title = "Màn hình 2K/4K", MaDM = "DM03", TuKhoa = "", ImageUrl = "/images/products/sp07.webp", SubLabel = "120Hz – 165Hz" },
            new QuickCategoryTile { Title = "Tai nghe & Loa", MaDM = "DM04", TuKhoa = "", ImageUrl = "/images/products/sp10.webp", SubLabel = "ANC Hi-Res Audio" },
            new QuickCategoryTile { Title = "Linh kiện & Gear", MaDM = "DM05", TuKhoa = "", ImageUrl = "/images/products/sp13.png", SubLabel = "VGA, RAM DDR5 & PSU" }
        };

        public List<FlashDealItem> BuildFlashDeals(List<SanPhamModel> all)
        {
            var dealSpecs = new (string Code, int Sold, int Quota, string Tab)[]
            {
                ("SP05", 4, 5, "mobile"),
                ("SP01", 3, 5, "gaming"),
                ("SP29", 5, 8, "mobile"),
                ("SP19", 4, 6, "gaming"),
                ("SP07", 4, 6, "gaming"),
                ("SP10", 3, 5, "all"),
                ("SP21", 6, 9, "mobile"),
                ("SP13", 3, 4, "gaming"),
                ("SP24", 7, 10, "all"),
                ("SP16", 6, 8, "all")
            };

            var list = new List<FlashDealItem>();
            foreach (var d in dealSpecs)
            {
                var sp = all.FirstOrDefault(x => string.Equals(x.MaSP, d.Code, StringComparison.OrdinalIgnoreCase));
                if (sp != null)
                {
                    list.Add(new FlashDealItem
                    {
                        Product = sp,
                        SoldCount = Math.Min(d.Sold, d.Quota),
                        QuotaCount = d.Quota,
                        TabGroup = d.Tab
                    });
                }
            }
            return list;
        }

        public List<CategorySectionViewModel> BuildCategorySections(List<SanPhamModel> all, List<DanhMucModel> danhMucs)
        {
            var defs = new (string Title, string MaDM, string Badge, string[] ExtraDMs)[]
            {
                ("Điện thoại thông minh nổi bật", "DM02", "Trả góp 0% • Thu cũ lên đời đến 2.5 triệu", Array.Empty<string>()),
                ("Laptop Gaming & Ultrabook Văn phòng", "DM01", "Tặng balo & Giảm thêm HSSV 500K", Array.Empty<string>()),
                ("Máy tính bảng & iPad Chính hãng", "DM07", "Giảm 1.000.000₫ khi mua kèm bút & bàn phím", Array.Empty<string>()),
                ("Màn hình Gaming & Đồ họa Chuẩn màu", "DM03", "Bảo hành điểm ảnh chính hãng 36 tháng", Array.Empty<string>()),
                ("Âm thanh Hi-Res, Linh kiện PC & Phụ kiện", "DM04", "Combo mua kèm giảm đến 400K", new[] { "DM05", "DM06" })
            };

            var sections = new List<CategorySectionViewModel>();
            foreach (var def in defs)
            {
                var allowedCats = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { def.MaDM };
                foreach (var ex in def.ExtraDMs) allowedCats.Add(ex);

                var items = all
                    .Where(s => allowedCats.Contains(s.MaDM))
                    .OrderByDescending(s => s.NoiBat)
                    .ThenBy(s => s.MaSP)
                    .ToList();

                if (items.Count == 0) continue;

                var brands = items.Select(i => i.HangSX)
                    .Where(b => !string.IsNullOrWhiteSpace(b))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(6)
                    .ToList();

                sections.Add(new CategorySectionViewModel
                {
                    Title = def.Title,
                    MaDM = def.MaDM,
                    AccentBadge = def.Badge,
                    Brands = brands,
                    Products = items.Take(8).ToList()
                });
            }
            return sections;
        }

        public Dictionary<string, ProductCardMeta> BuildCardMetas(List<SanPhamModel> products)
        {
            var dict = new Dictionary<string, ProductCardMeta>(StringComparer.OrdinalIgnoreCase);
            foreach (var sp in products)
            {
                var parts = (sp.ThongSoKyThuat ?? string.Empty)
                    .Split('|', StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .Where(p => p.Length <= 24)
                    .Take(2)
                    .ToList();

                dict[sp.MaSP] = new ProductCardMeta
                {
                    ColorHexes = GetColorOptions(sp).Select(c => c.Hex).Take(4).ToList(),
                    SpecTags = parts,
                    ZeroInstallment = sp.DonGia >= 3_000_000m,
                    PromoNote = sp.MaDM switch
                    {
                        "DM02" => "Thu cũ trợ giá đến 2.000.000₫ • Trả góp 0%",
                        "DM01" => "HSSV giảm thêm 500.000₫ • Tặng Balo Laptop",
                        "DM07" => "Giảm 1.000.000₫ khi mua kèm Bút & Bàn phím",
                        "DM03" => "Tặng cáp DisplayPort 1.4 & Cân màu miễn phí",
                        "DM05" => "Miễn phí lắp đặt & vệ sinh PC tại showroom",
                        _ => "Giảm thêm 5% khi thanh toán qua VNPAY-QR"
                    }
                };
            }
            return dict;
        }

        public Dictionary<string, string> GetNewsThumbnails() => new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["TT01"] = "/images/banners/hero-gaming.jpg",
            ["TT02"] = "/images/products/sp04.png",
            ["TT03"] = "/images/products/sp08.png",
            ["TT04"] = "/images/products/sp13.png",
            ["TT05"] = "/images/products/sp10.webp",
            ["TT06"] = "/images/banners/hero-apple.jpg",
            ["TT07"] = "/images/products/sp29.jpg",
            ["TT08"] = "/images/products/sp19.jpg",
            ["TT09"] = "/images/products/sp21.jpg",
            ["TT10"] = "/images/products/sp23.jpg"
        };

        public ProductMerchandisingProfile BuildProductProfile(SanPhamModel sp, List<SanPhamModel> all)
        {
            var colors = GetColorOptions(sp);
            var profile = new ProductMerchandisingProfile
            {
                Variants = GetVariantOptions(sp),
                Colors = colors,
                Gallery = GetGallery(sp),
                SpecGroups = BuildSpecGroups(sp),
                Promotions = GetPromotions(sp),
                BankOffers = new List<(string, string)>
                {
                    ("VNPAY-QR", "Giảm thêm 300.000₫ cho đơn từ 10 triệu (mã NOVAVNPAY)"),
                    ("Ví MoMo", "Hoàn tiền 250.000₫ khi thanh toán qua Ví Trả Sau MoMo"),
                    ("Visa / Mastercard", "Trả góp 0% lãi suất kỳ hạn 6–12 tháng qua 26 ngân hàng"),
                    ("Học sinh — Sinh viên", "Giảm thêm đến 500.000₫ khi xuất trình thẻ SV/GV")
                },
                TradeInMaxBonus = sp.MaDM switch
                {
                    "DM02" => 2_000_000m,
                    "DM01" => 2_500_000m,
                    "DM07" => 1_800_000m,
                    "DM03" => 1_000_000m,
                    _ => 500_000m
                },
                ComboAccessories = PickComboAccessories(sp, all),
                Branches = BuildBranches(sp),
                QaItems = GetQaItems(sp)
            };

            return profile;
        }

        public void AddQuestion(string maSP, string author, string question)
        {
            if (string.IsNullOrWhiteSpace(maSP) || string.IsNullOrWhiteSpace(author) || string.IsNullOrWhiteSpace(question))
                return;

            var item = new ProductQaItem
            {
                MaSP = maSP.Trim().ToUpperInvariant(),
                Author = author.Trim(),
                RoleTag = "Khách hàng",
                Date = DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                Question = question.Trim(),
                Answer = "NovaTech Care đã tiếp nhận câu hỏi của bạn. Chuyên viên kỹ thuật sẽ phản hồi chi tiết trong vòng 15 phút."
            };

            lock (_store.SyncRoot)
            {
                var all = LoadPersistedQaUnlocked();
                all.Insert(0, item);
                Directory.CreateDirectory(Path.GetDirectoryName(_qaFilePath));
                var tmp = _qaFilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, _qaFilePath, true);
            }
        }

        private List<ProductQaItem> LoadPersistedQaUnlocked()
        {
            if (!File.Exists(_qaFilePath)) return new List<ProductQaItem>();
            try
            {
                return JsonSerializer.Deserialize<List<ProductQaItem>>(File.ReadAllText(_qaFilePath)) ?? new List<ProductQaItem>();
            }
            catch
            {
                return new List<ProductQaItem>();
            }
        }

        private List<ProductQaItem> GetQaItems(SanPhamModel sp)
        {
            List<ProductQaItem> custom;
            lock (_store.SyncRoot)
            {
                custom = LoadPersistedQaUnlocked()
                    .Where(q => string.Equals(q.MaSP, sp.MaSP, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var defaults = new List<ProductQaItem>
            {
                new ProductQaItem
                {
                    MaSP = sp.MaSP,
                    Author = "Trần Hoàng Minh",
                    RoleTag = "Khách hàng",
                    Date = "18/03/2026",
                    Question = $"{sp.TenSP} có hỗ trợ xuất hóa đơn VAT và bảo hành chính hãng tại Đà Nẵng không?",
                    Answer = $"Chào anh Minh, sản phẩm {sp.TenSP} tại NovaTech là hàng chính hãng mới 100% nguyên seal, xuất hóa đơn điện tử VAT ngay trong ngày và bảo hành chính hãng {sp.BaoHanhThang} tháng toàn quốc."
                },
                new ProductQaItem
                {
                    MaSP = sp.MaSP,
                    Author = "Nguyễn Thảo Nhi",
                    RoleTag = "Khách hàng",
                    Date = "21/03/2026",
                    Question = "Mình đặt online hôm nay tại Hải Châu, Đà Nẵng thì bao lâu nhận được hàng và có được kiểm tra máy trước không?",
                    Answer = "Dạ NovaTech hỗ trợ giao nhanh miễn phí trong vòng 2 giờ tại nội thành Đà Nẵng. Khách hàng được mở hộp kiểm tra ngoại quan và tem niêm phong chính hãng trước khi thanh toán ạ."
                }
            };

            custom.AddRange(defaults);
            return custom;
        }

        private static List<ProductVariantOption> GetVariantOptions(SanPhamModel sp)
        {
            if (sp.MaDM == "DM01")
            {
                return new List<ProductVariantOption>
                {
                    new ProductVariantOption { Label = "Tiêu chuẩn (16GB / 512GB)", PriceDelta = 0, IsDefault = true },
                    new ProductVariantOption { Label = "Nâng cấp (32GB / 1TB SSD)", PriceDelta = 3_800_000m }
                };
            }
            if (sp.MaDM == "DM02")
            {
                return new List<ProductVariantOption>
                {
                    new ProductVariantOption { Label = "256GB Chính hãng", PriceDelta = 0, IsDefault = true },
                    new ProductVariantOption { Label = "512GB Chính hãng", PriceDelta = 3_500_000m },
                    new ProductVariantOption { Label = "1TB Cao cấp", PriceDelta = 7_500_000m }
                };
            }
            if (sp.MaDM == "DM03")
            {
                return new List<ProductVariantOption>
                {
                    new ProductVariantOption { Label = "Chân đế tiêu chuẩn", PriceDelta = 0, IsDefault = true },
                    new ProductVariantOption { Label = "Kèm tay đỡ Monitor Arm", PriceDelta = 790_000m }
                };
            }
            return new List<ProductVariantOption>
            {
                new ProductVariantOption { Label = "Bản Tiêu chuẩn Chính hãng", PriceDelta = 0, IsDefault = true },
                new ProductVariantOption { Label = "Kèm Bảo hành VIP 1 đổi 1", PriceDelta = 590_000m }
            };
        }

        private static List<ProductColorOption> GetColorOptions(SanPhamModel sp)
        {
            return sp.MaSP.ToUpperInvariant() switch
            {
                "SP04" => new List<ProductColorOption>
                {
                    new ProductColorOption { Name = "Titan Sa Mạc", Hex = "#c2a88d", ImageUrl = "/images/products/sp04.png", IsDefault = true },
                    new ProductColorOption { Name = "Mặt lưng Titan Sa Mạc", Hex = "#a68b6d", ImageUrl = "/images/products/sp04_alt.png", PriceDelta = 0 },
                    new ProductColorOption { Name = "Titan Đen", Hex = "#262629", ImageUrl = "/images/products/sp04.png", PriceDelta = -300_000m }
                },
                "SP05" => new List<ProductColorOption>
                {
                    new ProductColorOption { Name = "Titan Xám Bạc", Hex = "#8a919e", ImageUrl = "/images/products/sp05.jpg", IsDefault = true },
                    new ProductColorOption { Name = "Titan Đen Tuyền", Hex = "#1e222b", ImageUrl = "/images/products/sp05_kv.jpg", PriceDelta = -200_000m }
                },
                "SP01" => new List<ProductColorOption>
                {
                    new ProductColorOption { Name = "Eclipse Gray", Hex = "#334155", ImageUrl = "/images/products/sp01.png", IsDefault = true },
                    new ProductColorOption { Name = "Volt Green Edition", Hex = "#475569", ImageUrl = "/images/products/sp01_alt.webp", PriceDelta = 500_000m }
                },
                "SP02" => new List<ProductColorOption>
                {
                    new ProductColorOption { Name = "Midnight", Hex = "#1f2937", ImageUrl = "/images/products/sp02.png", IsDefault = true },
                    new ProductColorOption { Name = "Starlight", Hex = "#e5dfd5", ImageUrl = "/images/products/sp02.png" },
                    new ProductColorOption { Name = "Space Gray", Hex = "#64748b", ImageUrl = "/images/products/sp02.png" }
                },
                _ => new List<ProductColorOption>
                {
                    new ProductColorOption { Name = "Đen Chính hãng", Hex = "#1e293b", ImageUrl = sp.HinhAnh, IsDefault = true },
                    new ProductColorOption { Name = "Bạc / Titan", Hex = "#94a3b8", ImageUrl = sp.HinhAnh }
                }
            };
        }

        private static List<ProductGalleryItem> GetGallery(SanPhamModel sp)
        {
            var items = new List<ProductGalleryItem>
            {
                new ProductGalleryItem { ImageUrl = sp.HinhAnh, Caption = $"{sp.TenSP} — Góc nhìn chính diện", Tag = "Ảnh chính" }
            };

            switch (sp.MaSP.ToUpperInvariant())
            {
                case "SP01":
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/products/sp01_alt.webp", Caption = "ROG Strix G16 — Hệ thống tản nhiệt & đèn LED", Tag = "Nổi bật" });
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/banners/hero-gaming.jpg", Caption = "Không gian Gaming RTX 40 Series", Tag = "Thực tế" });
                    break;
                case "SP02":
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/banners/hero-apple.jpg", Caption = "Hệ sinh thái Apple MacBook Air M3", Tag = "Hệ sinh thái" });
                    break;
                case "SP04":
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/products/sp04_alt.png", Caption = "Cụm 3 Camera Titan Sa Mạc chi tiết", Tag = "Mặt sau" });
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/banners/hero-flagship.jpg", Caption = "Trải nghiệm Flagship 2026 tại NovaTech", Tag = "Thực tế" });
                    break;
                case "SP05":
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/products/sp05_kv.jpg", Caption = "Thiết kế viền Titan & Camera 200MP", Tag = "Cận cảnh" });
                    items.Add(new ProductGalleryItem { ImageUrl = "/images/banners/hero-flagship.jpg", Caption = "Bút S-Pen & Galaxy AI tiếng Việt", Tag = "Nổi bật" });
                    break;
            }

            if (items.Count < 3)
            {
                string lifestyle = sp.MaDM switch
                {
                    "DM02" => "/images/banners/hero-flagship.jpg",
                    "DM01" => "/images/banners/hero-apple.jpg",
                    _ => "/images/banners/hero-gaming.jpg"
                };
                items.Add(new ProductGalleryItem { ImageUrl = lifestyle, Caption = $"{sp.HangSX} Chính hãng tại NovaTech Showroom", Tag = "Showroom" });
            }

            return items;
        }

        private static List<ProductSpecGroup> BuildSpecGroups(SanPhamModel sp)
        {
            var rawSpecs = (sp.ThongSoKyThuat ?? string.Empty)
                .Split('|', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();

            var coreRows = new List<KeyValuePair<string, string>>();
            string[] labels = sp.MaDM switch
            {
                "DM01" => new[] { "Vi xử lý (CPU)", "Bộ nhớ RAM", "Ổ cứng lưu trữ", "Card đồ họa", "Màn hình & Tần số" },
                "DM02" => new[] { "Vi xử lý", "Bộ nhớ / Màn hình", "Lưu trữ / Tần số quét", "Hệ thống Camera", "Tính năng / Công nghệ sạc" },
                "DM07" => new[] { "Vi xử lý", "Bộ nhớ & Lưu trữ", "Màn hình & Tần số", "Âm thanh / Kết nối", "Pin & Phụ kiện hỗ trợ" },
                "DM03" => new[] { "Kích thước & Độ phân giải", "Công nghệ tấm nền", "Tần số quét", "Chuẩn hiển thị / Màu sắc", "Công nghệ / Cổng kết nối" },
                "DM04" => new[] { "Công nghệ âm thanh / ANC", "Chip xử lý / Kết nối", "Chuẩn giải mã / Kháng nước", "Thời lượng Pin", "Tính năng nổi bật" },
                "DM05" => new[] { "Kiến trúc / Chuẩn kết nối", "Dung lượng / Bộ nhớ", "Công nghệ / Tốc độ đọc", "Tính năng / Tốc độ ghi", "Tản nhiệt / Độ bền" },
                _ => new[] { "Thiết kế / Cảm biến", "Chất liệu / Tính năng", "Cơ chế / Kết nối", "Tiện ích mở rộng", "Tương thích hệ điều hành" }
            };

            for (int i = 0; i < rawSpecs.Count; i++)
            {
                string key = i < labels.Length ? labels[i] : $"Thông số #{i + 1}";
                coreRows.Add(new KeyValuePair<string, string>(key, rawSpecs[i]));
            }

            var warrantyRows = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Thương hiệu", sp.HangSX),
                new KeyValuePair<string, string>("Mã sản phẩm", sp.MaSP),
                new KeyValuePair<string, string>("Thời hạn bảo hành", $"{sp.BaoHanhThang} tháng chính hãng tại Việt Nam"),
                new KeyValuePair<string, string>("Tình trạng sản phẩm", "Mới 100%, nguyên hộp, đầy đủ phụ kiện từ nhà sản xuất"),
                new KeyValuePair<string, string>("Chính sách đổi trả", "1 đổi 1 trong 30 ngày đầu nếu có lỗi phần cứng")
            };

            return new List<ProductSpecGroup>
            {
                new ProductSpecGroup { GroupTitle = "Thông số kỹ thuật cốt lõi", Rows = coreRows },
                new ProductSpecGroup { GroupTitle = "Xuất xứ & Chính sách bảo hành", Rows = warrantyRows }
            };
        }

        private static List<string> GetPromotions(SanPhamModel sp) => new List<string>
        {
            $"Thu cũ đổi mới trợ giá lên đến {VietnameseHelper.FormatMoney(sp.MaDM == "DM01" ? 2_500_000m : 2_000_000m)}",
            "Giảm ngay 5% (tối đa 500.000₫) khi mua kèm phụ kiện & thiết bị ngoại vi",
            "Trả góp 0% lãi suất qua thẻ tín dụng, không mất phí chuyển đổi cho kỳ hạn 6 tháng",
            $"Miễn phí giao hàng siêu tốc 2 giờ tại Đà Nẵng & hỗ trợ kiểm hàng toàn quốc"
        };

        private static List<ComboAccessoryItem> PickComboAccessories(SanPhamModel sp, List<SanPhamModel> all)
        {
            string[] preferred = sp.MaDM switch
            {
                "DM01" => new[] { "SP16", "SP10", "SP28" },
                "DM02" => new[] { "SP11", "SP24", "SP12" },
                "DM07" => new[] { "SP11", "SP15", "SP16" },
                "DM03" => new[] { "SP15", "SP16", "SP28" },
                _ => new[] { "SP16", "SP14", "SP26" }
            };

            var list = new List<ComboAccessoryItem>();
            foreach (var code in preferred)
            {
                var acc = all.FirstOrDefault(x => string.Equals(x.MaSP, code, StringComparison.OrdinalIgnoreCase) &&
                                                  !string.Equals(x.MaSP, sp.MaSP, StringComparison.OrdinalIgnoreCase));
                if (acc != null)
                {
                    decimal disc = acc.DonGia >= 5_000_000m ? 350_000m : 200_000m;
                    list.Add(new ComboAccessoryItem { Product = acc, ComboDiscount = disc });
                }
            }
            return list;
        }

        private static List<StoreBranchStock> BuildBranches(SanPhamModel sp)
        {
            bool available = sp.SoLuongTon > 0;
            return new List<StoreBranchStock>
            {
                new StoreBranchStock
                {
                    Province = "Đà Nẵng",
                    BranchName = "NovaTech Flagship Hải Châu",
                    Address = "48 Cao Thắng, Hải Châu, Đà Nẵng",
                    Phone = "0236 388 6868",
                    InStock = available,
                    DeliveryNote = "Có sẵn máy • Giao nhanh 2 giờ"
                },
                new StoreBranchStock
                {
                    Province = "Đà Nẵng",
                    BranchName = "NovaTech Thanh Khê Center",
                    Address = "305 Điện Biên Phủ, Thanh Khê, Đà Nẵng",
                    Phone = "0236 399 6868",
                    InStock = available && sp.SoLuongTon > 3,
                    DeliveryNote = available && sp.SoLuongTon > 3 ? "Còn hàng tại showroom" : "Điều chuyển trong 2 giờ"
                },
                new StoreBranchStock
                {
                    Province = "TP.HCM",
                    BranchName = "NovaTech Nguyễn Thị Minh Khai",
                    Address = "138 Nguyễn Thị Minh Khai, Quận 3, TP.HCM",
                    Phone = "028 7300 6868",
                    InStock = available,
                    DeliveryNote = "Có sẵn hàng • Giao trong ngày"
                },
                new StoreBranchStock
                {
                    Province = "Hà Nội",
                    BranchName = "NovaTech Cầu Giấy TechHub",
                    Address = "215 Xuân Thủy, Cầu Giấy, Hà Nội",
                    Phone = "024 7300 6868",
                    InStock = available,
                    DeliveryNote = "Có sẵn hàng • Giao trong ngày"
                }
            };
        }

        public static List<(string Label, List<string> Values)> BuildCompareMatrix(List<SanPhamModel> items)
        {
            var rows = new List<(string Label, List<string> Values)>
            {
                ("Thương hiệu", items.Select(i => i.HangSX).ToList()),
                ("Danh mục", items.Select(i => i.TenDM).ToList()),
                ("Giá bán hiện tại", items.Select(i => VietnameseHelper.FormatMoney(i.DonGia)).ToList()),
                ("Giá niêm yết", items.Select(i => VietnameseHelper.FormatMoney(i.GiaGoc)).ToList()),
                ("Mức giảm giá", items.Select(i => i.PhanTramGiam > 0 ? $"-{i.PhanTramGiam}%" : "Giá chuẩn").ToList()),
                ("Bảo hành chính hãng", items.Select(i => $"{i.BaoHanhThang} tháng").ToList()),
                ("Tình trạng kho", items.Select(i => i.SoLuongTon > 0 ? $"Còn {i.SoLuongTon} SP" : "Tạm hết hàng").ToList()),
                ("Điểm đánh giá", items.Select(i => $"★ {i.DiemTrungBinh:0.0} ({i.DanhGias.Count} đánh giá)").ToList())
            };

            var splitList = items
                .Select(i => (i.ThongSoKyThuat ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList())
                .ToList();

            int maxSpecs = splitList.Count > 0 ? splitList.Max(x => x.Count) : 0;
            for (int idx = 0; idx < maxSpecs; idx++)
            {
                int copyIdx = idx;
                rows.Add(($"Cấu hình #{copyIdx + 1}", splitList.Select(sp => copyIdx < sp.Count ? sp[copyIdx] : "—").ToList()));
            }

            return rows;
        }
    }
}
