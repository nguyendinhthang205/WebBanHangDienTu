<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />

  <xsl:param name="tuKhoa" select="''" />
  <xsl:param name="gioiTinh" select="''" />

  <xsl:variable name="srcChars" select="'ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁẠẢÃÂẦẤẬẨẪĂẰẮẶẲẴÈÉẸẺẼÊỀẾỆỂỄÌÍỊỈĨÒÓỌỎÕÔỒỐỘỔỖƠỜỚỢỞỠÙÚỤỦŨƯỪỨỰỬỮỲÝỴỶỸĐàáạảãâầấậẩẫăằắặẳẵèéẹẻẽêềếệểễìíịỉĩòóọỏõôồốộổỗơờớợởỡùúụủũưừứựửữỳýỵỷỹđ'" />
  <xsl:variable name="dstChars" select="'abcdefghijklmnopqrstuvwxyzaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd'" />
  <xsl:variable name="kw" select="normalize-space(translate($tuKhoa, $srcChars, $dstChars))" />
  <xsl:variable name="gtNorm" select="normalize-space(translate($gioiTinh, $srcChars, $dstChars))" />

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Danh sách Nhân sự Cửa hàng — Biến đổi XSLT</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; color: #0f172a; background: #f8fafc; margin: 0; padding: 20px; }
          .xslt-sheet { max-width: 1060px; margin: 0 auto; background: #fff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 24px; }
          h1 { margin: 0 0 6px; font-size: 20px; }
          p { margin: 0 0 16px; color: #475569; font-size: 13px; }
          table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
          th { background: #312e81; color: #fff; text-align: left; padding: 10px 12px; }
          td { padding: 10px 12px; border-bottom: 1px solid #e2e8f0; }
          tr:nth-child(even) td { background: #f8fafc; }
          .num { text-align: right; font-variant-numeric: tabular-nums; }
          .code { font-family: Consolas, monospace; font-weight: 700; color: #4338ca; }
          .summary { margin-top: 14px; background: #eef2ff; padding: 12px 16px; border-radius: 8px; display: flex; justify-content: space-between; font-size: 13.5px; }
        </style>
      </head>
      <body>
        <xsl:variable name="rows" select="DanhSachNhanVien/NhanVien[
          ($gtNorm = '' or normalize-space(translate(GioiTinh, $srcChars, $dstChars)) = $gtNorm) and
          ($kw = '' or contains(translate(HoTen, $srcChars, $dstChars), $kw) or contains(translate(ChucVu, $srcChars, $dstChars), $kw) or contains(translate(@MaNV, $srcChars, $dstChars), $kw))
        ]" />
        <div class="xslt-sheet">
          <h1>HỒ SƠ ĐỘI NGŨ NHÂN VIÊN NOVATECH STORE (XSLT 1.0)</h1>
          <p>Nguồn: <code>NhanVien.xml</code> • Mẫu biến đổi: <code>NhanVien.xslt</code></p>
          <table>
            <thead>
              <tr>
                <th>Mã NV</th>
                <th>Họ và tên</th>
                <th>Giới tính</th>
                <th>Ngày sinh</th>
                <th>Điện thoại</th>
                <th>Email</th>
                <th>Chức vụ</th>
                <th class="num">Lương cơ bản</th>
              </tr>
            </thead>
            <tbody>
              <xsl:choose>
                <xsl:when test="count($rows) = 0">
                  <tr><td colspan="8" style="text-align:center; padding:20px; color:#64748b;">Không có nhân viên nào phù hợp điều kiện lọc.</td></tr>
                </xsl:when>
                <xsl:otherwise>
                  <xsl:for-each select="$rows">
                    <xsl:sort select="number(LuongCoBan)" order="descending" data-type="number" />
                    <tr>
                      <td class="code"><xsl:value-of select="@MaNV" /></td>
                      <td><strong><xsl:value-of select="HoTen" /></strong></td>
                      <td><xsl:value-of select="GioiTinh" /></td>
                      <td><xsl:value-of select="NgaySinh" /></td>
                      <td><xsl:value-of select="SoDT" /></td>
                      <td><xsl:value-of select="Email" /></td>
                      <td><xsl:value-of select="ChucVu" /></td>
                      <td class="num" style="font-weight:700;"><xsl:value-of select="format-number(LuongCoBan, '#,##0')" /> đ</td>
                    </tr>
                  </xsl:for-each>
                </xsl:otherwise>
              </xsl:choose>
            </tbody>
          </table>
          <div class="summary">
            <span>Tổng nhân sự hiển thị: <strong><xsl:value-of select="count($rows)" /></strong></span>
            <span>Quỹ lương cơ bản/tháng: <strong><xsl:value-of select="format-number(sum($rows/LuongCoBan), '#,##0')" /> đ</strong></span>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
