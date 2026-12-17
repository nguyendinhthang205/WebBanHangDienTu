using System;
using System.Globalization;
using System.Text;

namespace WebBanHangDienTu.Infrastructure
{
    public static class VietnameseHelper
    {
        private static readonly CultureInfo ViCulture = new CultureInfo("vi-VN");

        public static string FormatMoney(decimal amount) => Math.Round(amount, 0).ToString("N0", ViCulture) + " đ";
        public static string FormatMoney(long amount) => amount.ToString("N0", ViCulture) + " đ";

        /// <summary>
        /// Bóc tách dấu tiếng Việt bằng Unicode FormD phục vụ Live Search không dấu & lọc dữ liệu.
        /// An toàn với ký tự surrogate pair (emoji) và không bao giờ ném ArgumentException nếu gặp surrogate lẻ.
        /// </summary>
        public static string RemoveDiacritics(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            // Loại bỏ surrogate lẻ bất hợp lệ trước khi gọi Normalize(FormD)
            string clean = StripUnpairedSurrogates(text);
            if (string.IsNullOrEmpty(clean)) return string.Empty;

            string normalized = clean.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (char c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString()
                .Normalize(NormalizationForm.FormC)
                .Replace('đ', 'd')
                .Replace('Đ', 'D')
                .ToLowerInvariant();
        }

        private static string StripUnpairedSurrogates(string text)
        {
            bool hasIssue = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        i++;
                    }
                    else
                    {
                        hasIssue = true;
                        break;
                    }
                }
                else if (char.IsLowSurrogate(c))
                {
                    hasIssue = true;
                    break;
                }
            }

            if (!hasIssue) return text;

            var sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsHighSurrogate(c))
                {
                    if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        sb.Append(c);
                        sb.Append(text[i + 1]);
                        i++;
                    }
                }
                else if (!char.IsLowSurrogate(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string EscapeHtmlKeepUtf8(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }

        /// <summary>
        /// Đánh dấu cụm từ khớp bằng thẻ &lt;mark&gt; hỗ trợ tìm kiếm không dấu tiếng Việt,
        /// bảo toàn cụm grapheme (surrogate pair/emoji &amp; dấu tổ hợp NFD) và escape HTML chống XSS.
        /// </summary>
        public static string HighlightMatch(string source, string query)
        {
            if (string.IsNullOrEmpty(source)) return string.Empty;
            string normQuery = RemoveDiacritics(query).Trim();
            if (string.IsNullOrEmpty(normQuery)) return EscapeHtmlKeepUtf8(source);

            var normChars = new StringBuilder(source.Length);
            var originSpans = new System.Collections.Generic.List<(int Start, int End)>(source.Length);

            var enumerator = StringInfo.GetTextElementEnumerator(source);
            while (enumerator.MoveNext())
            {
                int elemStart = enumerator.ElementIndex;
                string elem = enumerator.GetTextElement();
                int elemEnd = elemStart + elem.Length;

                string elemNorm = RemoveDiacritics(elem);
                foreach (char nc in elemNorm)
                {
                    originSpans.Add((elemStart, elemEnd));
                    normChars.Append(nc);
                }
            }

            string normSource = normChars.ToString();
            int idx = normSource.IndexOf(normQuery, StringComparison.Ordinal);
            if (idx < 0) return EscapeHtmlKeepUtf8(source);

            var result = new StringBuilder();
            int cursor = 0;
            while (idx >= 0 && idx < originSpans.Count)
            {
                int origStart = originSpans[idx].Start;
                int endNormIdx = idx + normQuery.Length - 1;
                int origEnd = endNormIdx < originSpans.Count ? originSpans[endNormIdx].End : source.Length;
                if (origStart < cursor) origStart = cursor;
                if (origEnd < origStart) origEnd = origStart;
                if (origEnd > source.Length) origEnd = source.Length;

                if (origStart > cursor)
                {
                    result.Append(EscapeHtmlKeepUtf8(source.Substring(cursor, origStart - cursor)));
                }
                if (origEnd > origStart)
                {
                    result.Append("<mark>");
                    result.Append(EscapeHtmlKeepUtf8(source.Substring(origStart, origEnd - origStart)));
                    result.Append("</mark>");
                }

                cursor = origEnd;
                idx = normSource.IndexOf(normQuery, idx + normQuery.Length, StringComparison.Ordinal);
            }

            if (cursor < source.Length)
            {
                result.Append(EscapeHtmlKeepUtf8(source.Substring(cursor)));
            }

            return result.ToString();
        }

        public static string SafeUrl(string url, string fallback = "/")
        {
            string trimmed = (url ?? string.Empty).Trim();
            if (!string.IsNullOrWhiteSpace(trimmed) &&
                ((trimmed.StartsWith("/") && !trimmed.StartsWith("//")) ||
                 trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                 trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            {
                return trimmed;
            }
            return fallback;
        }

        public static string SafeImage(string path, string maDM = null)
        {
            string safe = SafeUrl(path, string.Empty);
            if (!string.IsNullOrEmpty(safe))
            {
                return safe;
            }

            return (maDM ?? "").ToUpperInvariant() switch
            {
                "DM01" => "/images/products/sp01.png",
                "DM02" => "/images/products/sp04.png",
                "DM03" => "/images/products/sp07.webp",
                "DM04" => "/images/products/sp10.webp",
                "DM05" => "/images/products/sp13.png",
                _ => "/images/products/sp15.jpg"
            };
        }
    }
}
