<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />

  <xsl:param name="maHD" select="''" />
  <xsl:variable name="upper" select="'ABCDEFGHIJKLMNOPQRSTUVWXYZ'" />
  <xsl:variable name="lower" select="'abcdefghijklmnopqrstuvwxyz'" />
  <xsl:variable name="hdNorm" select="normalize-space(translate($maHD, $upper, $lower))" />

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Chi tiết Hóa đơn — Biến đổi XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; color: #0f172a; background: #f8fafc; margin: 0; padding: 20px; }
          .xslt-sheet { max-width: 980px; margin: 0 auto; background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 24px; }
          h1 { margin: 0 0 6px; font-size: 20px; }
          p { margin: 0 0 16px; color: #475569; font-size: 13px; }
          table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
          th { background: #1e293b; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e2e8f0; }
          tr:nth-child(even) td { background: #f8fafc; }
          .num { text-align: right; font-variant-numeric: tabular-nums; }
          .code { font-family: Consolas, monospace; font-weight: 700; color: #1d4ed8; }
          .total { margin-top: 14px; text-align: right; font-size: 15px; background: #f1f5f9; padding: 12px 16px; border-radius: 8px; }
        </style>
      </head>
      <body>
        <xsl:variable name="rows" select="DanhSachCTHoaDon/CTHoaDon[$hdNorm = '' or normalize-space(translate(@MaHD, $upper, $lower)) = $hdNorm]" />
        <div class="xslt-sheet">
          <h1>BẢNG CHI TIẾT HÓA ĐƠN BÁN HÀNG (XSLT 1.0)</h1>
          <p>
            Nguồn: <code>CTHoaDon.xml</code> • Bộ lọc Mã HĐ:
            <strong><xsl:choose><xsl:when test="$maHD != ''"><xsl:value-of select="$maHD" /></xsl:when><xsl:otherwise>Tất cả hóa đơn</xsl:otherwise></xsl:choose></strong>
          </p>
          <table>
            <thead>
              <tr>
                <th>STT</th>
                <th>Mã Hóa đơn</th>
                <th>Mã Sản phẩm</th>
                <th class="num">Số lượng</th>
                <th class="num">Đơn giá bán</th>
                <th class="num">Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              <xsl:choose>
                <xsl:when test="count($rows) = 0">
                  <tr><td colspan="6" style="text-align:center; padding:20px; color:#64748b;">Không có dòng chi tiết hóa đơn nào khớp mã hóa đơn đã chọn.</td></tr>
                </xsl:when>
                <xsl:otherwise>
                  <xsl:for-each select="$rows">
                    <xsl:sort select="@MaHD" />
                    <tr>
                      <td><xsl:value-of select="position()" /></td>
                      <td class="code"><xsl:value-of select="@MaHD" /></td>
                      <td class="code"><xsl:value-of select="@MaSP" /></td>
                      <td class="num"><xsl:value-of select="SoLuong" /></td>
                      <td class="num"><xsl:value-of select="format-number(DonGiaBan, '#,##0')" /> đ</td>
                      <td class="num" style="font-weight:700; color:#dc2626;"><xsl:value-of select="format-number(ThanhTien, '#,##0')" /> đ</td>
                    </tr>
                  </xsl:for-each>
                </xsl:otherwise>
              </xsl:choose>
            </tbody>
          </table>
          <div class="total">
            Tổng số lượng thiết bị: <strong><xsl:value-of select="sum($rows/SoLuong)" /></strong> •
            Tổng thành tiền: <strong style="color:#dc2626;"><xsl:value-of select="format-number(sum($rows/ThanhTien), '#,##0')" /> đ</strong>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
