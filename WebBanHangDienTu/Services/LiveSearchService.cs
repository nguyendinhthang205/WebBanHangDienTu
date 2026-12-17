using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Xml;
using WebBanHangDienTu.Infrastructure;
using WebBanHangDienTu.Models;

namespace WebBanHangDienTu.Services
{
    /// <summary>
    /// Tìm kiếm tức thời AJAX Live Search trên dữ liệu XML bằng XmlDocument DOM,
    /// hỗ trợ chuẩn hóa tiếng Việt không dấu, highlight thẻ &lt;mark&gt; và đo thời gian thực thi (ms).
    /// </summary>
    public class LiveSearchService
    {
        private readonly XmlStore _store;

        public LiveSearchService(XmlStore store)
        {
            _store = store;
        }

        public LiveSearchResponse Search(string query, int limit = 25)
        {
            var sw = Stopwatch.StartNew();
            string rawQuery = (query ?? string.Empty).Trim();
            string normQuery = VietnameseHelper.RemoveDiacritics(rawQuery);
            var items = new List<LiveSearchItem>();

            XmlDocument spDoc, dmDoc, rssDoc;
            lock (_store.SyncRoot)
            {
                spDoc = _store.LoadXmlDoc("SanPham.xml");
                dmDoc = _store.LoadXmlDoc("DanhMuc.xml");
                rssDoc = _store.LoadXmlDoc("TinTucRSS.xml");
            }

            // 1. Tìm kiếm trên SanPham.xml bằng XmlDocument
            var spNodes = spDoc.SelectNodes("/DanhSachSanPham/SanPham");
            if (spNodes != null)
            {
                foreach (XmlNode node in spNodes)
                {
                    string maSP = node.Attributes?["MaSP"]?.Value ?? string.Empty;
                    string maDM = node.Attributes?["MaDM"]?.Value ?? string.Empty;
                    string tenSP = node.SelectSingleNode("TenSP")?.InnerText ?? string.Empty;
                    string hangSX = node.SelectSingleNode("HangSX")?.InnerText ?? string.Empty;
                    string specs = node.SelectSingleNode("ThongSoKyThuat")?.InnerText ?? string.Empty;
                    decimal gia = decimal.TryParse(node.SelectSingleNode("DonGia")?.InnerText, NumberStyles.Any, CultureInfo.InvariantCulture, out var g) ? g : 0;
                    string ton = node.SelectSingleNode("SoLuongTon")?.InnerText ?? "0";

                    string hay = VietnameseHelper.RemoveDiacritics($"{maSP} {tenSP} {hangSX} {maDM} {specs}");
                    if (string.IsNullOrEmpty(normQuery) || hay.Contains(normQuery))
                    {
                        items.Add(new LiveSearchItem
                        {
                            Type = "Sản phẩm",
                            Code = maSP,
                            Title = tenSP,
                            HighlightedTitle = VietnameseHelper.HighlightMatch(tenSP, rawQuery),
                            Subtitle = $"{hangSX} • {specs}",
                            PriceText = $"{VietnameseHelper.FormatMoney(gia)} (Còn {ton})",
                            Url = $"/Home/ChiTiet/{maSP}",
                            ImageUrl = VietnameseHelper.SafeImage(node.SelectSingleNode("HinhAnh")?.InnerText, maDM)
                        });
                    }
                }
            }

            // 2. Tìm kiếm trên DanhMuc.xml bằng XmlDocument
            var dmNodes = dmDoc.SelectNodes("/DanhSachDanhMuc/DanhMuc");
            if (dmNodes != null)
            {
                foreach (XmlNode node in dmNodes)
                {
                    string maDM = node.Attributes?["MaDM"]?.Value ?? string.Empty;
                    string tenDM = node.SelectSingleNode("TenDM")?.InnerText ?? string.Empty;
                    string moTa = node.SelectSingleNode("MoTa")?.InnerText ?? string.Empty;

                    string hay = VietnameseHelper.RemoveDiacritics($"{maDM} {tenDM} {moTa}");
                    if (!string.IsNullOrEmpty(normQuery) && hay.Contains(normQuery))
                    {
                        items.Add(new LiveSearchItem
                        {
                            Type = "Danh mục",
                            Code = maDM,
                            Title = tenDM,
                            HighlightedTitle = VietnameseHelper.HighlightMatch(tenDM, rawQuery),
                            Subtitle = moTa,
                            PriceText = "Danh mục sản phẩm",
                            Url = $"/?maDM={maDM}"
                        });
                    }
                }
            }

            // 3. Tìm kiếm trên TinTucRSS.xml bằng XmlDocument
            var ttNodes = rssDoc.SelectNodes("/DanhSachTinTuc/TinTuc");
            if (ttNodes != null)
            {
                foreach (XmlNode node in ttNodes)
                {
                    string maTin = node.Attributes?["MaTin"]?.Value ?? string.Empty;
                    string tieuDe = node.SelectSingleNode("TieuDe")?.InnerText ?? string.Empty;
                    string moTa = node.SelectSingleNode("MoTa")?.InnerText ?? string.Empty;
                    string duongDan = VietnameseHelper.SafeUrl(node.SelectSingleNode("DuongDan")?.InnerText, "/RssApi");

                    string hay = VietnameseHelper.RemoveDiacritics($"{maTin} {tieuDe} {moTa}");
                    if (!string.IsNullOrEmpty(normQuery) && hay.Contains(normQuery))
                    {
                        items.Add(new LiveSearchItem
                        {
                            Type = "Tin RSS",
                            Code = maTin,
                            Title = tieuDe,
                            HighlightedTitle = VietnameseHelper.HighlightMatch(tieuDe, rawQuery),
                            Subtitle = moTa,
                            PriceText = "Tin công nghệ & Khuyến mãi",
                            Url = duongDan
                        });
                    }
                }
            }

            sw.Stop();
            if (!string.IsNullOrEmpty(normQuery))
            {
                items.Sort((a, b) =>
                {
                    bool aTitle = VietnameseHelper.RemoveDiacritics(a.Title).Contains(normQuery);
                    bool bTitle = VietnameseHelper.RemoveDiacritics(b.Title).Contains(normQuery);
                    return bTitle.CompareTo(aTitle);
                });
            }
            int total = items.Count;
            if (items.Count > limit) items = items.GetRange(0, limit);

            return new LiveSearchResponse
            {
                Query = rawQuery,
                NormalizedQuery = normQuery,
                ElapsedMs = sw.ElapsedMilliseconds,
                TotalCount = total,
                Items = items
            };
        }
    }
}
