<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />

  <xsl:param name="tuKhoa" select="''" />
  <xsl:param name="trangThai" select="''" />

  <xsl:variable name="srcChars" select="'ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴÈÉẸẺẼÊỀẾỆỂỄÌÍỊỈĨÒÓỌỎÕÔỒỐỘỔỖƠỜỚỢỞỠÙÚỤỦŨƯỪỨỰỬỮỲÝỴỶỸĐàáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ'" />
  <xsl:variable name="dstChars" select="'abcdefghijklmnopqrstuvwxyzaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd'" />
  <xsl:variable name="kw" select="normalize-space(translate($tuKhoa, $srcChars, $dstChars))" />
  <xsl:variable name="stNorm" select="normalize-space(translate($trangThai, $srcChars, $dstChars))" />

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Danh sách Hóa đơn Bán hàng — Biến đổi XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; color: #0f172a; background: #f8fafc; margin: 0; padding: 20px; }
          .xslt-sheet { max-width: 1080px; margin: 0 auto; background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 24px; }
          .head { display: flex; justify-content: space-between; border-bottom: 2px solid #0f766e; padding-bottom: 12px; margin-bottom: 16px; flex-wrap: wrap; gap: 10px; }
          .head h1 { margin: 0; font-size: 20px; }
          .head p { margin: 4px 0 0; font-size: 13px; color: #475569; }
          table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
          th { background: #0f766e; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e2e8f0; }
          tr:nth-child(even) td { background: #f8fafc; }
          .num { text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
          .code { font-family: Consolas, monospace; font-weight: 700; color: #0f766e; }
          .status { display: inline-block; padding: 3px 9px; border-radius: 999px; font-size: 11.5px; font-weight: 700; }
          .st-done { background: #dcfce7; color: #166534; }
          .st-ship { background: #dbeafe; color: #1d4ed8; }
          .st-wait { background: #fef3c7; color: #92400e; }
          .st-cancel { background: #fee2e2; color: #991b1b; }
          .summary { margin-top: 16px; background: #f0fdfa; border: 1px solid #99f6e4; border-radius: 8px; padding: 12px 16px; display: flex; justify-content: space-between; font-size: 14px; flex-wrap: wrap; gap: 12px; }
          @media print { body { background: #fff; padding: 0; } .xslt-sheet { border: none; padding: 0; } }
        </style>
      </head>
      <body>
        <xsl:variable name="filtered" select="DanhSachHoaDon/HoaDon[
          ($stNorm = '' or normalize-space(translate(@TrangThai, $srcChars, $dstChars)) = $stNorm) and
          ($kw = '' or contains(translate(@MaHD, $srcChars, $dstChars), $kw) or contains(translate(@MaKH, $srcChars, $dstChars), $kw) or contains(translate(DiaChiGiao, $srcChars, $dstChars), $kw) or contains(translate(GhiChu, $srcChars, $dstChars), $kw))
        ]" />
        <div class="xslt-sheet">
          <div class="head">
            <div>
              <h1>BẢNG TỔNG HỢP HÓA ĐƠN BÁN HÀNG (XSLT 1.0)</h1>
              <p>Nguồn dữ liệu: <code>HoaDon.xml</code> • Mẫu hiển thị: <code>HoaDon.xslt</code></p>
            </div>
            <div style="font-size:12.5px; color:#0f766e; font-weight:600;">
              Trạng thái: <xsl:choose><xsl:when test="$trangThai != ''"><xsl:value-of select="$trangThai" /></xsl:when><xsl:otherwise>Tất cả</xsl:otherwise></xsl:choose>
            </div>
          </div>
          <table>
            <thead>
              <tr>
                <th>Mã HĐ</th>
                <th>Ngày lập</th>
                <th>Mã KH</th>
                <th>Mã NV</th>
                <th>Phương thức TT</th>
                <th>Trạng thái</th>
                <th>Địa chỉ giao &amp; Ghi chú</th>
                <th class="num">Tổng tiền</th>
              </tr>
            </thead>
            <tbody>
              <xsl:choose>
                <xsl:when test="count($filtered) = 0">
                  <tr><td colspan="8" style="text-align:center; padding:20px; color:#64748b;">Không có hóa đơn phù hợp.</td></tr>
                </xsl:when>
                <xsl:otherwise>
                  <xsl:for-each select="$filtered">
                    <xsl:sort select="NgayLap" order="descending" />
                    <tr>
                      <td class="code"><xsl:value-of select="@MaHD" /></td>
                      <td><xsl:value-of select="NgayLap" /></td>
                      <td><xsl:value-of select="@MaKH" /></td>
                      <td><xsl:value-of select="@MaNV" /></td>
                      <td><xsl:value-of select="PhuongThucTT" /></td>
                      <td>
                        <xsl:choose>
                          <xsl:when test="@TrangThai = 'Hoàn thành'"><span class="status st-done"><xsl:value-of select="@TrangThai" /></span></xsl:when>
                          <xsl:when test="@TrangThai = 'Đang giao'"><span class="status st-ship"><xsl:value-of select="@TrangThai" /></span></xsl:when>
                          <xsl:when test="@TrangThai = 'Đã hủy'"><span class="status st-cancel"><xsl:value-of select="@TrangThai" /></span></xsl:when>
                          <xsl:otherwise><span class="status st-wait"><xsl:value-of select="@TrangThai" /></span></xsl:otherwise>
                        </xsl:choose>
                      </td>
                      <td>
                        <div><xsl:value-of select="DiaChiGiao" /></div>
                        <small style="color:#64748b;"><xsl:value-of select="GhiChu" /></small>
                      </td>
                      <td class="num" style="font-weight:700; color:#dc2626;"><xsl:value-of select="format-number(TongTien, '#,##0')" /> đ</td>
                    </tr>
                  </xsl:for-each>
                </xsl:otherwise>
              </xsl:choose>
            </tbody>
          </table>
          <div class="summary">
            <span>Số hóa đơn hiển thị: <strong><xsl:value-of select="count($filtered)" /></strong></span>
            <span>Tổng giá trị đơn hiển thị: <strong><xsl:value-of select="format-number(sum($filtered/TongTien), '#,##0')" /> đ</strong></span>
            <span>Doanh thu hiệu lực (trừ Đã hủy): <strong style="color:#dc2626;"><xsl:value-of select="format-number(sum($filtered[@TrangThai != 'Đã hủy']/TongTien), '#,##0')" /> đ</strong></span>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
