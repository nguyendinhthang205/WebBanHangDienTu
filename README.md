# NovaTech Store — Xây dựng Website Bán Hàng Điện Tử Chính Hãng (Công nghệ XML)

* **Học phần:** Công nghệ XML — Trường Đại học Sư phạm Kỹ thuật, Đại học Đà Nẵng
* **Đề tài:** Xây dựng Website bán hàng điện tử
* **Sinh viên thực hiện:** `[Họ tên SV]`
* **Mã sinh viên:** `[Mã SV]`
* **Lớp học phần:** `[Lớp]`
* **Giảng viên hướng dẫn:** `[GVHD]`

## 1. Kiến trúc & Công nghệ
* **Nền tảng Web:** ASP.NET Core MVC (`netcoreapp3.1`), Razor Views, Cookie Authentication (`TaiKhoan.xml`), CSRF Protection (`AutoValidateAntiforgeryTokenAttribute`), Session Cart.
* **CSDL Quan hệ:** Microsoft SQL Server (`QLBanHangDienTu` trên `.\SQLEXPRESS`) qua `Microsoft.Data.SqlClient` (7 bảng chuẩn hóa: `DanhMuc`, `SanPham`, `NhanVien`, `KhachHang`, `TaiKhoan`, `HoaDon`, `CTHoaDon` có PK, FK, `CHECK` constraints).
* **Công nghệ XML tích hợp đầy đủ 10 yêu cầu + RSS/XML API + Mức B:**
  * Bảo mật chống XXE (`DtdProcessing.Prohibit`, `XmlResolver = null`) & Ghi nguyên tử Atomic Save (`.tmp` + `lock`).
  * Lược đồ XSD (`Schemas/SanPham.xsd`, `HoaDon.xsd`, `NhanVien.xsd`, `QLBanHangDienTu.xsd`) & kiểm định `XmlSchemaSet` báo chính xác dòng/cột.
  * 5 mẫu XSLT 1.0 (`Templates/*.xslt`) với `<xsl:param>` chạy bằng `XslCompiledTransform` (gồm báo cáo 1–N `BaoCaoDoanhThu.xslt`).
  * `XmlDocument` DOM (Đánh giá sản phẩm, Duyệt cây DOM đệ quy, Live Search AJAX không dấu tiếng Việt).
  * `XDocument` & LINQ to XML đa tệp (Join 5 tệp XML, `SortByCode`, `Where/OrderBy/Join/GroupBy/Sum/Avg/Min/Max/Distinct`, `XElement → HTML`).
  * SQL Server ⇄ XML (`FOR XML AUTO`, `FOR XML AUTO, ELEMENTS`, `DataSet.WriteXml`, `DataSet.WriteXmlSchema`, xuất 7 bảng DB → XML, Upload XML Upsert, Đồng bộ XML → SQL Server bằng `SqlTransaction` + `SqlParameter`).
  * RSS 2.0 Feed (`/rss.xml`) & XML Web Service API (`/api/xml/sanpham`, `/api/xml/sanpham/{id}`, `/api/xml/danhmuc`, `/api/xml/hoadon`).

## 2. Hướng dẫn khởi chạy nhanh
1. **Khởi tạo CSDL SQL Server:**
   ```powershell
   sqlcmd -S .\SQLEXPRESS -E -C -f 65001 -i Database\01_QLBanHangDienTu.sql
   ```
2. **Biên dịch và chạy ứng dụng:**
   ```powershell
   dotnet build D:\WebBanHangDienTu\WebBanHangDienTu.sln
   dotnet run --project D:\WebBanHangDienTu\WebBanHangDienTu\WebBanHangDienTu.csproj --urls http://localhost:5288
   ```
3. **Tài khoản quản trị mẫu (`Seed/TaiKhoan.xml`):**
   * Quản trị viên (`Admin`): `admin` / `1234`
   * Nhân viên (`NhanVien`): `nv01` / `1234` hoặc `nv02` / `1234`
   * Khách hàng (`KhachHang`): `kh01` / `1234`
