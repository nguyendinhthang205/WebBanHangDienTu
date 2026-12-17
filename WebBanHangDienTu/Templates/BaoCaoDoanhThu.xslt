<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" />

  <xsl:template match="/BaoCaoHeThong">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <title>Báo cáo 1–N Danh mục &amp; Doanh thu NovaTech Store (XSLT)</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; color: #0f172a; background: #f1f5f9; margin: 0; padding: 24px; }
          .report { max-width: 1140px; margin: 0 auto; background: #fff; border-radius: 14px; padding: 28px; box-shadow: 0 8px 28px rgba(15,23,42,.08); }
          .banner { background: linear-gradient(135deg, #0f172a, #1d4ed8); color: #fff; padding: 22px 26px; border-radius: 12px; margin-bottom: 22px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 14px; }
          .banner h1 { margin: 0 0 6px; font-size: 22px; }
          .banner p { margin: 0; opacity: .88; font-size: 13px; }
          .kpi-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 14px; margin-bottom: 24px; }
          .kpi { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 14px 16px; }
          .kpi span { font-size: 12px; color: #64748b; text-transform: uppercase; font-weight: 700; display: block; }
          .kpi strong { font-size: 21px; color: #0f172a; display: block; margin-top: 4px; }
          .cat-card { border: 1px solid #cbd5e1; border-radius: 12px; margin-bottom: 18px; overflow: hidden; break-inside: avoid; }
          .cat-head { background: #eff6ff; padding: 12px 16px; display: flex; justify-content: space-between; align-items: center; border-bottom: 1px solid #bfdbfe; flex-wrap: wrap; gap: 8px; }
          .cat-head h2 { margin: 0; font-size: 16px; color: #1e3a8a; }
          .cat-stats { font-size: 12.5px; color: #1d4ed8; font-weight: 700; }
          table { width: 100%; border-collapse: collapse; font-size: 13px; }
          th { background: #f8fafc; color: #334155; text-align: left; padding: 9px 12px; border-bottom: 1px solid #e2e8f0; }
          td { padding: 9px 12px; border-bottom: 1px solid #f1f5f9; }
          .num { text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
          .code { font-family: Consolas, monospace; font-weight: 700; color: #1d4ed8; }
          .footer { margin-top: 22px; text-align: right; font-size: 12.5px; color: #64748b; border-top: 1px dashed #cbd5e1; padding-top: 12px; }
          @media print { body { background: #fff; padding: 0; } .report { box-shadow: none; padding: 0; } }
        </style>
      </head>
      <body>
        <div class="report">
          <div class="banner">
            <div>
              <h1>BÁO CÁO QUAN HỆ 1–N DANH MỤC, SẢN PHẨM &amp; DOANH THU</h1>
              <p>Sinh tự động từ CSDL SQL Server / XML bằng <strong>LINQ to XML</strong> và biến đổi qua <strong>XslCompiledTransform (BaoCaoDoanhThu.xslt)</strong></p>
            </div>
            <div style="text-align:right; font-size:13px;">
              <div>Ngày xuất: <strong><xsl:value-of select="@NgayXuat" /></strong></div>
              <div>Nguồn: <strong><xsl:value-of select="@NguonDuLieu" /></strong></div>
            </div>
          </div>

          <div class="kpi-grid">
            <div class="kpi">
              <span>Tổng số danh mục</span>
              <strong><xsl:value-of select="count(DanhMuc)" /></strong>
            </div>
            <div class="kpi">
              <span>Tổng mặt hàng điện tử</span>
              <strong><xsl:value-of select="count(DanhMuc/SanPham)" /></strong>
            </div>
            <div class="kpi">
              <span>Tổng số lượng tồn kho</span>
              <strong><xsl:value-of select="sum(DanhMuc/SanPham/SoLuongTon)" /></strong>
            </div>
            <div class="kpi">
              <span>Tổng doanh thu đã bán</span>
              <strong style="color:#dc2626;"><xsl:value-of select="format-number(sum(DanhMuc/SanPham/DoanhThuDaBan), '#,##0')" /> đ</strong>
            </div>
          </div>

          <xsl:for-each select="DanhMuc">
            <div class="cat-card">
              <div class="cat-head">
                <h2>[<xsl:value-of select="@MaDM" />] <xsl:value-of select="@TenDM" /></h2>
                <div class="cat-stats">
                  <xsl:value-of select="count(SanPham)" /> sản phẩm •
                  Tồn kho: <xsl:value-of select="sum(SanPham/SoLuongTon)" /> •
                  Doanh thu: <xsl:value-of select="format-number(sum(SanPham/DoanhThuDaBan), '#,##0')" /> đ
                </div>
              </div>
              <table>
                <thead>
                  <tr>
                    <th>Mã SP</th>
                    <th>Tên sản phẩm</th>
                    <th>Hãng SX</th>
                    <th class="num">Đơn giá</th>
                    <th class="num">Tồn kho</th>
                    <th class="num">Đã bán</th>
                    <th class="num">Doanh thu bán</th>
                  </tr>
                </thead>
                <tbody>
                  <xsl:for-each select="SanPham">
                    <xsl:sort select="number(DoanhThuDaBan)" order="descending" data-type="number" />
                    <tr>
                      <td class="code"><xsl:value-of select="@MaSP" /></td>
                      <td><strong><xsl:value-of select="TenSP" /></strong></td>
                      <td><xsl:value-of select="HangSX" /></td>
                      <td class="num"><xsl:value-of select="format-number(DonGia, '#,##0')" /> đ</td>
                      <td class="num"><xsl:value-of select="SoLuongTon" /></td>
                      <td class="num"><xsl:value-of select="SoLuongDaBan" /></td>
                      <td class="num" style="font-weight:700; color:#dc2626;"><xsl:value-of select="format-number(DoanhThuDaBan, '#,##0')" /> đ</td>
                    </tr>
                  </xsl:for-each>
                </tbody>
              </table>
            </div>
          </xsl:for-each>

          <div class="footer">
            NovaTech Store • Học phần Công nghệ XML — Sinh viên: [Họ tên SV] ([Mã SV]) • Lớp: [Lớp] • GVHD: [GVHD]
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
