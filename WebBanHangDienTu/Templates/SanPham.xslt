<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />

  <xsl:param name="tuKhoa" select="''" />
  <xsl:param name="maDM" select="''" />
  <xsl:param name="giaMax" select="0" />

  <xsl:variable name="srcChars" select="'ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴÈÉẸẺẼÊỀẾỆỂỄÌÍỊỈĨÒÓỌỎÕÔỒỐỘỔỖƠỜỚỢỞỠÙÚỤỦŨƯỪỨỰỬỮỲÝỴỶỸĐàáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ'" />
  <xsl:variable name="dstChars" select="'abcdefghijklmnopqrstuvwxyzaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd'" />
  <xsl:variable name="kw" select="normalize-space(translate($tuKhoa, $srcChars, $dstChars))" />
  <xsl:variable name="dmNorm" select="normalize-space(translate($maDM, $srcChars, $dstChars))" />

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Danh mục Sản phẩm Điện tử — Biến đổi XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; color: #0f172a; background: #f8fafc; margin: 0; padding: 20px; }
          .xslt-sheet { max-width: 1120px; margin: 0 auto; background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 24px; box-shadow: 0 4px 16px rgba(15,23,42,.06); }
          .sheet-header { display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 2px solid #1d4ed8; padding-bottom: 14px; margin-bottom: 18px; gap: 16px; flex-wrap: wrap; }
          .sheet-header h1 { margin: 0 0 4px; font-size: 20px; color: #0f172a; }
          .sheet-header p { margin: 0; color: #475569; font-size: 13px; }
          .filter-meta { background: #eff6ff; color: #1e40af; padding: 8px 12px; border-radius: 8px; font-size: 12.5px; font-weight: 600; }
          table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
          th { background: #0f172a; color: #fff; text-align: left; padding: 10px 12px; font-weight: 600; }
          td { padding: 10px 12px; border-bottom: 1px solid #e2e8f0; vertical-align: top; }
          tr:nth-child(even) td { background: #f8fafc; }
          .num { text-align: right; white-space: nowrap; font-variant-numeric: tabular-nums; }
          .code { font-family: Consolas, monospace; font-weight: 700; color: #1d4ed8; }
          .price { font-weight: 700; color: #dc2626; }
          .old-price { font-size: 11.5px; color: #94a3b8; text-decoration: line-through; display: block; }
          .spec { font-size: 12px; color: #475569; margin-top: 3px; }
          .badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 11.5px; font-weight: 600; background: #dbeafe; color: #1d4ed8; }
          .badge-hot { background: #fef3c7; color: #b45309; margin-left: 4px; }
          .summary { margin-top: 16px; display: flex; justify-content: space-between; align-items: center; background: #f1f5f9; padding: 12px 16px; border-radius: 8px; font-size: 13.5px; flex-wrap: wrap; gap: 10px; }
          @media print { body { background: #fff; padding: 0; } .xslt-sheet { border: none; box-shadow: none; padding: 0; } }
        </style>
      </head>
      <body>
        <xsl:variable name="filtered" select="DanhSachSanPham/SanPham[
          ($dmNorm = '' or normalize-space(translate(@MaDM, $srcChars, $dstChars)) = $dmNorm) and
          (number($giaMax) &lt;= 0 or number(DonGia) &lt;= number($giaMax)) and
          ($kw = '' or contains(translate(TenSP, $srcChars, $dstChars), $kw) or contains(translate(HangSX, $srcChars, $dstChars), $kw) or contains(translate(@MaSP, $srcChars, $dstChars), $kw) or contains(translate(ThongSoKyThuat, $srcChars, $dstChars), $kw))
        ]" />

        <div class="xslt-sheet">
          <div class="sheet-header">
            <div>
              <h1>BẢNG DANH MỤC SẢN PHẨM ĐIỆN TỬ (XSLT 1.0)</h1>
              <p>NovaTech Store — Biến đổi trực tiếp từ <code>SanPham.xml</code> qua <code>SanPham.xslt</code></p>
            </div>
            <div class="filter-meta">
              Lọc XSLT:
              Từ khóa = "<xsl:value-of select="$tuKhoa" />" |
              Danh mục = "<xsl:value-of select="$maDM" />" |
              Giá tối đa = <xsl:choose><xsl:when test="number($giaMax) &gt; 0"><xsl:value-of select="format-number($giaMax, '#,##0')" /> đ</xsl:when><xsl:otherwise>Không giới hạn</xsl:otherwise></xsl:choose>
            </div>
          </div>

          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Mã SP</th>
                <th>Tên sản phẩm &amp; Thông số kỹ thuật</th>
                <th>Danh mục</th>
                <th>Hãng SX</th>
                <th class="num">Đơn giá</th>
                <th class="num">Tồn kho</th>
                <th class="num">Bảo hành</th>
              </tr>
            </thead>
            <tbody>
              <xsl:choose>
                <xsl:when test="count($filtered) = 0">
                  <tr>
                    <td colspan="8" style="text-align:center; padding:24px; color:#64748b;">
                      Không có sản phẩm nào thỏa mãn điều kiện tham số XSLT.
                    </td>
                  </tr>
                </xsl:when>
                <xsl:otherwise>
                  <xsl:for-each select="$filtered">
                    <xsl:sort select="number(DonGia)" order="descending" data-type="number" />
                    <tr>
                      <td><xsl:value-of select="position()" /></td>
                      <td class="code"><xsl:value-of select="@MaSP" /></td>
                      <td>
                        <strong><xsl:value-of select="TenSP" /></strong>
                        <xsl:if test="@NoiBat = 'true'">
                          <span class="badge badge-hot">Nổi bật</span>
                        </xsl:if>
                        <div class="spec"><xsl:value-of select="ThongSoKyThuat" /></div>
                      </td>
                      <td><span class="badge"><xsl:value-of select="@MaDM" /></span></td>
                      <td><xsl:value-of select="HangSX" /></td>
                      <td class="num">
                        <span class="price"><xsl:value-of select="format-number(DonGia, '#,##0')" /> đ</span>
                        <xsl:if test="number(GiaGoc) &gt; number(DonGia)">
                          <span class="old-price"><xsl:value-of select="format-number(GiaGoc, '#,##0')" /> đ</span>
                        </xsl:if>
                      </td>
                      <td class="num"><xsl:value-of select="SoLuongTon" /></td>
                      <td class="num"><xsl:value-of select="BaoHanhThang" /> tháng</td>
                    </tr>
                  </xsl:for-each>
                </xsl:otherwise>
              </xsl:choose>
            </tbody>
          </table>

          <div class="summary">
            <span>Tổng số sản phẩm khớp điều kiện: <strong><xsl:value-of select="count($filtered)" /></strong> / <xsl:value-of select="count(DanhSachSanPham/SanPham)" /></span>
            <span>Tổng tồn kho: <strong><xsl:value-of select="sum($filtered/SoLuongTon)" /></strong> thiết bị</span>
            <span>Giá bán trung bình: <strong>
              <xsl:choose>
                <xsl:when test="count($filtered) &gt; 0">
                  <xsl:value-of select="format-number(sum($filtered/DonGia) div count($filtered), '#,##0')" /> đ
                </xsl:when>
                <xsl:otherwise>0 đ</xsl:otherwise>
              </xsl:choose>
            </strong></span>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
