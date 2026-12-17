-- ============================================================================
-- HỌC PHẦN: CÔNG NGHỆ XML - ĐẠI HỌC SƯ PHẠM KỸ THUẬT - ĐẠI HỌC ĐÀ NẴNG
-- ĐỀ TÀI: XÂY DỰNG WEBSITE BÁN HÀNG ĐIỆN TỬ (NOVATECH STORE)
-- SINH VIÊN: [Họ tên SV] | MSSV: [Mã SV] | LỚP: [Lớp] | GVHD: [GVHD]
-- KỊCH BẢN KHỞI TẠO CSDL SQL SERVER (IDEMPOTENT): QLBanHangDienTu
-- ============================================================================

USE master;
GO

IF DB_ID(N'QLBanHangDienTu') IS NULL
BEGIN
    CREATE DATABASE QLBanHangDienTu;
END
GO

USE QLBanHangDienTu;
GO

-- Xóa bảng theo thứ tự khóa ngoại để script có thể chạy lại nhiều lần (Idempotent)
IF OBJECT_ID(N'dbo.CTHoaDon', N'U') IS NOT NULL DROP TABLE dbo.CTHoaDon;
IF OBJECT_ID(N'dbo.HoaDon', N'U') IS NOT NULL DROP TABLE dbo.HoaDon;
IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL DROP TABLE dbo.TaiKhoan;
IF OBJECT_ID(N'dbo.KhachHang', N'U') IS NOT NULL DROP TABLE dbo.KhachHang;
IF OBJECT_ID(N'dbo.NhanVien', N'U') IS NOT NULL DROP TABLE dbo.NhanVien;
IF OBJECT_ID(N'dbo.SanPham', N'U') IS NOT NULL DROP TABLE dbo.SanPham;
IF OBJECT_ID(N'dbo.DanhMuc', N'U') IS NOT NULL DROP TABLE dbo.DanhMuc;
GO

-- 1. Bảng DanhMuc (Danh mục sản phẩm điện tử)
CREATE TABLE dbo.DanhMuc (
    MaDM        VARCHAR(10)     NOT NULL PRIMARY KEY,
    TenDM       NVARCHAR(100)   NOT NULL,
    MoTa        NVARCHAR(300)   NULL,
    Icon        NVARCHAR(50)    NOT NULL DEFAULT N'box'
);
GO

-- 2. Bảng SanPham (Sản phẩm điện tử)
CREATE TABLE dbo.SanPham (
    MaSP            VARCHAR(10)     NOT NULL PRIMARY KEY,
    TenSP           NVARCHAR(150)   NOT NULL,
    MaDM            VARCHAR(10)     NOT NULL,
    HangSX          NVARCHAR(80)    NOT NULL,
    DonGia          DECIMAL(18, 0)  NOT NULL CONSTRAINT CK_SanPham_DonGia CHECK (DonGia >= 0),
    GiaGoc          DECIMAL(18, 0)  NOT NULL CONSTRAINT CK_SanPham_GiaGoc CHECK (GiaGoc >= 0),
    SoLuongTon      INT             NOT NULL CONSTRAINT CK_SanPham_SoLuongTon CHECK (SoLuongTon >= 0),
    BaoHanhThang    INT             NOT NULL DEFAULT 12 CONSTRAINT CK_SanPham_BaoHanh CHECK (BaoHanhThang >= 0),
    ThongSoKyThuat  NVARCHAR(500)   NULL,
    MoTa            NVARCHAR(1000)  NULL,
    HinhAnh         NVARCHAR(255)   NULL,
    NoiBat          BIT             NOT NULL DEFAULT 0,
    CONSTRAINT FK_SanPham_DanhMuc FOREIGN KEY (MaDM) REFERENCES dbo.DanhMuc(MaDM)
);
GO

-- 3. Bảng NhanVien (Nhân viên cửa hàng điện tử)
CREATE TABLE dbo.NhanVien (
    MaNV        VARCHAR(10)     NOT NULL PRIMARY KEY,
    HoTen       NVARCHAR(100)   NOT NULL,
    GioiTinh    NVARCHAR(10)    NOT NULL CONSTRAINT CK_NhanVien_GioiTinh CHECK (GioiTinh IN (N'Nam', N'Nữ', N'Khác')),
    NgaySinh    DATE            NULL,
    SoDT        VARCHAR(15)     NOT NULL,
    Email       NVARCHAR(100)   NULL,
    ChucVu      NVARCHAR(60)    NOT NULL,
    LuongCoBan  DECIMAL(18, 0)  NOT NULL CONSTRAINT CK_NhanVien_Luong CHECK (LuongCoBan >= 0),
    NgayVaoLam  DATE            NULL
);
GO

-- 4. Bảng KhachHang (Khách hàng mua sắm)
CREATE TABLE dbo.KhachHang (
    MaKH            VARCHAR(10)     NOT NULL PRIMARY KEY,
    HoTen           NVARCHAR(100)   NOT NULL,
    SoDT            VARCHAR(15)     NOT NULL,
    Email           NVARCHAR(100)   NULL,
    DiaChi          NVARCHAR(250)   NULL,
    HangThanhVien   NVARCHAR(30)    NOT NULL DEFAULT N'Thường'
                    CONSTRAINT CK_KhachHang_Hang CHECK (HangThanhVien IN (N'VIP', N'Thân thiết', N'Thường')),
    NgayDangKy      DATE            NULL
);
GO

-- 5. Bảng TaiKhoan (Tài khoản xác thực hệ thống)
CREATE TABLE dbo.TaiKhoan (
    TenDangNhap     VARCHAR(50)     NOT NULL PRIMARY KEY,
    MatKhau         NVARCHAR(100)   NOT NULL,
    HoTenHienThi    NVARCHAR(100)   NOT NULL,
    VaiTro          NVARCHAR(20)    NOT NULL CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN (N'Admin', N'NhanVien', N'KhachHang')),
    MaLienKet       VARCHAR(10)     NULL,
    TrangThai       BIT             NOT NULL DEFAULT 1
);
GO

-- 6. Bảng HoaDon (Hóa đơn bán hàng)
CREATE TABLE dbo.HoaDon (
    MaHD            VARCHAR(12)     NOT NULL PRIMARY KEY,
    NgayLap         DATE            NOT NULL,
    MaKH            VARCHAR(10)     NOT NULL,
    MaNV            VARCHAR(10)     NULL,
    PhuongThucTT    NVARCHAR(50)    NOT NULL DEFAULT N'Chuyển khoản',
    TrangThai       NVARCHAR(40)    NOT NULL DEFAULT N'Chờ xác nhận'
                    CONSTRAINT CK_HoaDon_TrangThai CHECK (TrangThai IN (N'Chờ xác nhận', N'Đang giao', N'Hoàn thành', N'Đã hủy')),
    TongTien        DECIMAL(18, 0)  NOT NULL DEFAULT 0 CONSTRAINT CK_HoaDon_TongTien CHECK (TongTien >= 0),
    DiaChiGiao      NVARCHAR(250)   NULL,
    GhiChu          NVARCHAR(300)   NULL,
    CONSTRAINT FK_HoaDon_KhachHang FOREIGN KEY (MaKH) REFERENCES dbo.KhachHang(MaKH),
    CONSTRAINT FK_HoaDon_NhanVien  FOREIGN KEY (MaNV) REFERENCES dbo.NhanVien(MaNV)
);
GO

-- 7. Bảng CTHoaDon (Chi tiết hóa đơn)
CREATE TABLE dbo.CTHoaDon (
    MaHD        VARCHAR(12)     NOT NULL,
    MaSP        VARCHAR(10)     NOT NULL,
    SoLuong     INT             NOT NULL CONSTRAINT CK_CTHoaDon_SoLuong CHECK (SoLuong > 0),
    DonGiaBan   DECIMAL(18, 0)  NOT NULL CONSTRAINT CK_CTHoaDon_DonGia CHECK (DonGiaBan >= 0),
    ThanhTien   DECIMAL(18, 0)  NOT NULL CONSTRAINT CK_CTHoaDon_ThanhTien CHECK (ThanhTien >= 0),
    CONSTRAINT PK_CTHoaDon PRIMARY KEY (MaHD, MaSP),
    CONSTRAINT FK_CTHoaDon_HoaDon  FOREIGN KEY (MaHD) REFERENCES dbo.HoaDon(MaHD) ON DELETE CASCADE,
    CONSTRAINT FK_CTHoaDon_SanPham FOREIGN KEY (MaSP) REFERENCES dbo.SanPham(MaSP)
);
GO

-- ============================================================================
-- DỮ LIỆU MẪU THỰC TẾ (ĐỒNG BỘ 1-1 VỚI KHO SEED XML)
-- ============================================================================

INSERT INTO dbo.DanhMuc (MaDM, TenDM, MoTa, Icon) VALUES
('DM01', N'Laptop & Máy tính xách tay', N'Laptop gaming, văn phòng, đồ họa mỏng nhẹ chính hãng', N'laptop'),
('DM02', N'Điện thoại thông minh',      N'Smartphone flagship 5G chính hãng Apple, Samsung, Xiaomi', N'phone'),
('DM03', N'Màn hình máy tính',          N'Màn hình gaming tần số quét cao và màn hình đồ họa chuẩn màu', N'monitor'),
('DM04', N'Tai nghe & Âm thanh',        N'Tai nghe chống ồn chủ động ANC, True Wireless và loa Bluetooth', N'audio'),
('DM05', N'Linh kiện PC',               N'Card đồ họa RTX, ổ cứng SSD NVMe tốc độ cao, RAM DDR5', N'gpu'),
('DM06', N'Phụ kiện thông minh',        N'Bàn phím cơ custom, chuột công thái học, phụ kiện làm việc', N'accessory');
GO

INSERT INTO dbo.SanPham (MaSP, TenSP, MaDM, HangSX, DonGia, GiaGoc, SoLuongTon, BaoHanhThang, ThongSoKyThuat, MoTa, HinhAnh, NoiBat) VALUES
('SP01', N'ASUS ROG Strix G16 RTX 4060', 'DM01', N'ASUS', 32990000, 35990000, 14, 24,
 N'Intel Core i7-13650HX | RAM 16GB DDR5 | SSD 512GB NVMe | RTX 4060 8GB | 16" FHD+ 165Hz',
 N'Laptop gaming hiệu năng cao với tản nhiệt 3 quạt ROG Intelligent Cooling, màn hình 165Hz chuẩn màu 100% sRGB.',
 N'/images/products/sp01.png', 1),
('SP02', N'MacBook Air M3 13 inch 16GB/512GB', 'DM01', N'Apple', 29490000, 31990000, 18, 12,
 N'Apple M3 8-Core CPU / 10-Core GPU | RAM 16GB | SSD 512GB | 13.6" Liquid Retina | Pin 18 giờ',
 N'Thiết kế vỏ nhôm nguyên khối siêu mỏng nhẹ 1.24kg, chạy mượt lập trình, đồ họa và làm việc cả ngày không cần sạc.',
 N'/images/products/sp02.png', 1),
('SP03', N'Dell XPS 13 9340 Core Ultra 7', 'DM01', N'Dell', 38990000, 41990000, 8, 24,
 N'Intel Core Ultra 7 155H | RAM 16GB LPDDR5X | SSD 1TB NVMe | 13.4" 3K OLED Touch',
 N'Dòng ultrabook doanh nhân cao cấp với màn hình InfinityEdge OLED sắc nét và khung nhôm CNC sang trọng.',
 N'/images/products/sp03.png', 0),
('SP04', N'iPhone 16 Pro Max 256GB Titan Sa Mạc', 'DM02', N'Apple', 32490000, 34990000, 22, 12,
 N'Chip Apple A18 Pro | Màn hình 6.9" Super Retina XDR 120Hz | Camera 48MP Fusion | Nút Camera Control',
 N'Flagship cao cấp nhất với khung Titan cấp 5 siêu bền, quay phim 4K 120fps Dolby Vision và pin vượt trội.',
 N'/images/products/sp04.png', 1),
('SP05', N'Samsung Galaxy S25 Ultra 5G 256GB', 'DM02', N'Samsung', 29990000, 33990000, 19, 12,
 N'Snapdragon 8 Elite | RAM 12GB | 256GB | 6.9" Dynamic AMOLED 2X | Camera 200MP | Bút S-Pen',
 N'Tích hợp trọn bộ Galaxy AI tiếng Việt, camera zoom quang 5x sắc nét cùng bút S-Pen ghi chú chuyên nghiệp.',
 N'/images/products/sp05.jpg', 1),
('SP06', N'Xiaomi 14T Pro 5G 12GB/512GB', 'DM02', N'Xiaomi', 15990000, 17990000, 25, 18,
 N'Dimensity 9300+ | RAM 12GB | 512GB | 6.67" AMOLED 144Hz | Camera Leica 50MP | Sạc 120W',
 N'Cấu hình đỉnh cao trong tầm giá cận cao cấp, ống kính Leica Summilux chụp đêm xuất sắc và sạc siêu nhanh 120W.',
 N'/images/products/sp06.jpg', 0),
('SP07', N'Màn hình LG UltraGear 27GR75Q 27" 2K 165Hz', 'DM03', N'LG', 6490000, 7690000, 16, 24,
 N'27 inch QHD (2560x1440) | Tấm nền IPS 1ms GtG | 165Hz | HDR10 | G-Sync & FreeSync',
 N'Màn hình gaming 2K IPS mượt mà không bóng mờ, chân đế công thái học nâng hạ xoay dọc linh hoạt.',
 N'/images/products/sp07.webp', 1),
('SP08', N'Màn hình Dell UltraSharp U2724D 27" QHD 120Hz', 'DM03', N'Dell', 9890000, 10990000, 11, 36,
 N'27 inch QHD | IPS Black 2000:1 | 120Hz | 98% DCI-P3 | ComfortView Plus | USB-C Hub',
 N'Tấm nền IPS Black cho độ tương phản gấp đôi IPS thường, cực kỳ lý tưởng cho lập trình viên và nhà thiết kế.',
 N'/images/products/sp08.png', 0),
('SP09', N'Màn hình ASUS ProArt PA278QV 27" 2K IPS', 'DM03', N'ASUS', 7590000, 8490000, 9, 36,
 N'27 inch WQHD | 100% sRGB & Rec.709 | Delta E < 2 | Calman Verified | DisplayPort/HDMI',
 N'Màn hình đồ họa chuyên dụng được cân màu sẵn tại nhà máy, đảm bảo độ chính xác màu sắc tuyệt đối.',
 N'/images/products/sp09.png', 0),
('SP10', N'Tai nghe Sony WH-1000XM5 Chống ồn chủ động', 'DM04', N'Sony', 7490000, 8490000, 20, 12,
 N'8 Micro chống ồn ANC | Chip V1 + QN1 | LDAC Hi-Res Audio | Pin 30 giờ | Đa điểm Bluetooth 5.2',
 N'Khả năng chống ồn hàng đầu thị trường, trọng lượng nhẹ đeo êm tai cả ngày và chất âm chi tiết.',
 N'/images/products/sp10.webp', 1),
('SP11', N'Tai nghe Apple AirPods Pro 2 USB-C', 'DM04', N'Apple', 5690000, 6190000, 30, 12,
 N'Chip Apple H2 | Chống ồn thích ứng ANC | Âm thanh không gian | Hộp sạc MagSafe USB-C | IP54',
 N'Chuyển đổi mượt mà giữa iPhone, iPad và MacBook với tính năng Xuyên âm thông minh và tìm kiếm chính xác.',
 N'/images/products/sp11.png', 0),
('SP12', N'Loa Bluetooth Marshall Emberton II', 'DM04', N'Marshall', 4290000, 4990000, 15, 12,
 N'Công suất 20W True Stereophonic 360° | Pin 30 giờ | Chống nước bụi IP67 | Bluetooth 5.1',
 N'Thiết kế cổ điển biểu tượng Marshall, âm thanh đa hướng giàu nội lực, gọn nhẹ mang đi mọi nơi.',
 N'/images/products/sp12.jpg', 0),
('SP13', N'Card đồ họa ASUS Dual RTX 4070 SUPER 12GB', 'DM05', N'ASUS', 17490000, 18990000, 10, 36,
 N'NVIDIA GeForce RTX 4070 SUPER | 12GB GDDR6X | DLSS 3.5 | Ray Tracing | 2 quạt Axial-tech',
 N'Hiệu năng chiến game 2K/4K và xử lý AI, dựng phim Premiere/Blender vượt trội với mức điện năng tối ưu.',
 N'/images/products/sp13.png', 1),
('SP14', N'SSD Samsung 990 PRO 2TB PCIe 4.0 NVMe', 'DM05', N'Samsung', 4490000, 4990000, 35, 60,
 N'Dung lượng 2TB | Chuẩn M.2 2280 PCIe Gen4 x4 | Đọc 7450MB/s | Ghi 6900MB/s | TBW 1200TB',
 N'Ổ cứng SSD NVMe tốc độ dẫn đầu cho PC gaming, workstation và nâng cấp PlayStation 5.',
 N'/images/products/sp14.webp', 0),
('SP15', N'Bàn phím cơ Keychron Q1 Pro QMK/VIA', 'DM06', N'Keychron', 4590000, 4990000, 17, 12,
 N'Layout 75% | Nhôm CNC nguyên khối | Gasket Mount | Hot-swap | Bluetooth 5.1 / Type-C | Switch Banana',
 N'Bàn phím cơ custom cao cấp hỗ trợ lập trình phím QMK/VIA, tương thích hoàn hảo Windows và macOS.',
 N'/images/products/sp15.jpg', 0),
('SP16', N'Chuột không dây Logitech MX Master 3S', 'DM06', N'Logitech', 2390000, 2790000, 40, 12,
 N'Cảm biến 8000 DPI Darkfield | Cuộn điện từ MagSpeed | Quiet Clicks | Kết nối 3 thiết bị',
 N'Chuột công thái học số 1 cho lập trình viên và dân sáng tạo nội dung, di mượt trên cả mặt kính.',
 N'/images/products/sp16.webp', 1);
GO

INSERT INTO dbo.NhanVien (MaNV, HoTen, GioiTinh, NgaySinh, SoDT, Email, ChucVu, LuongCoBan, NgayVaoLam) VALUES
('NV01', N'Trần Quốc Bảo',    N'Nam', '1995-04-18', '0905112233', N'bao.tran@novatech.vn',   N'Quản lý cửa hàng',     18500000, '2022-01-10'),
('NV02', N'Lê Thị Minh Thư',  N'Nữ',  '1998-09-22', '0905223344', N'thu.le@novatech.vn',     N'Bán hàng Online',      12000000, '2023-03-15'),
('NV03', N'Phạm Hoàng Nam',   N'Nam', '1997-11-05', '0905334455', N'nam.pham@novatech.vn',   N'Tư vấn kỹ thuật',      13500000, '2022-08-01'),
('NV04', N'Nguyễn Ngọc Hân',  N'Nữ',  '2000-02-14', '0905445566', N'han.nguyen@novatech.vn', N'Thu ngân & CSKH',      11500000, '2024-01-20'),
('NV05', N'Võ Đình Khang',    N'Nam', '1996-07-30', '0905556677', N'khang.vo@novatech.vn',   N'Kỹ thuật bảo hành',    14000000, '2023-06-05'),
('NV06', N'Đặng Gia Huy',     N'Nam', '1999-12-09', '0905667788', N'huy.dang@novatech.vn',   N'Quản lý kho vận',      12500000, '2023-10-12');
GO

INSERT INTO dbo.KhachHang (MaKH, HoTen, SoDT, Email, DiaChi, HangThanhVien, NgayDangKy) VALUES
('KH01', N'Nguyễn Minh Khôi',  '0914223344', N'khoi.nm@gmail.com',     N'48 Cao Thắng, Hải Châu, Đà Nẵng',         N'VIP',        '2024-06-15'),
('KH02', N'Trần Thảo Vy',      '0914334455', N'vy.tranthao@gmail.com', N'125 Nguyễn Văn Linh, Hải Châu, Đà Nẵng',  N'VIP',        '2024-08-20'),
('KH03', N'Lê Quang Vinh',     '0935445566', N'vinh.lq@gmail.com',     N'82 Tôn Đức Thắng, Liên Chiểu, Đà Nẵng',   N'Thân thiết', '2025-01-12'),
('KH04', N'Huỳnh Bảo Trâm',    '0935556677', N'tram.hb@gmail.com',     N'210 Phan Châu Trinh, Hải Châu, Đà Nẵng',  N'Thân thiết', '2025-02-05'),
('KH05', N'Phan Đức Mạnh',     '0988667788', N'manh.pd@gmail.com',     N'19 Ngô Quyền, Sơn Trà, Đà Nẵng',          N'Thường',     '2025-05-18'),
('KH06', N'Đỗ Thị Lan Anh',    '0988778899', N'lananh.do@gmail.com',   N'64 Lê Duẩn, Thanh Khê, Đà Nẵng',          N'Thân thiết', '2025-07-22'),
('KH07', N'Bùi Tuấn Kiệt',     '0977889900', N'kiet.bt@gmail.com',     N'305 Điện Biên Phủ, Thanh Khê, Đà Nẵng',   N'Thường',     '2025-11-03'),
('KH08', N'Ngô Phương Linh',   '0977990011', N'linh.np@gmail.com',     N'14 Võ Nguyên Giáp, Ngũ Hành Sơn, Đà Nẵng', N'VIP',       '2026-01-09');
GO

INSERT INTO dbo.TaiKhoan (TenDangNhap, MatKhau, HoTenHienThi, VaiTro, MaLienKet, TrangThai) VALUES
('admin', '1234', N'Quản trị viên Hệ thống', N'Admin',     'NV01', 1),
('nv01',  '1234', N'Lê Thị Minh Thư',        N'NhanVien',  'NV02', 1),
('nv02',  '1234', N'Phạm Hoàng Nam',         N'NhanVien',  'NV03', 1),
('kh01',  '1234', N'Nguyễn Minh Khôi',       N'KhachHang', 'KH01', 1);
GO

INSERT INTO dbo.HoaDon (MaHD, NgayLap, MaKH, MaNV, PhuongThucTT, TrangThai, TongTien, DiaChiGiao, GhiChu) VALUES
('HD001', '2026-03-05', 'KH01', 'NV02', N'Chuyển khoản', N'Hoàn thành',   37480000, N'48 Cao Thắng, Hải Châu, Đà Nẵng',        N'Giao giờ hành chính, xuất hóa đơn VAT'),
('HD002', '2026-03-08', 'KH02', 'NV03', N'Thẻ tín dụng', N'Hoàn thành',   38180000, N'125 Nguyễn Văn Linh, Hải Châu, Đà Nẵng', N'Kiểm tra máy nguyên seal trước khi nhận'),
('HD003', '2026-03-11', 'KH03', 'NV02', N'Tiền mặt',     N'Hoàn thành',   19960000, N'82 Tôn Đức Thắng, Liên Chiểu, Đà Nẵng',  N'Khách nhận trực tiếp tại showroom'),
('HD004', '2026-03-14', 'KH04', 'NV04', N'Ví MoMo',      N'Hoàn thành',   36980000, N'210 Phan Châu Trinh, Hải Châu, Đà Nẵng', N'Tặng kèm túi chống sốc MacBook'),
('HD005', '2026-03-17', 'KH05', 'NV03', N'Chuyển khoản', N'Đang giao',    34280000, N'19 Ngô Quyền, Sơn Trà, Đà Nẵng',         N'Gọi điện trước 30 phút'),
('HD006', '2026-03-19', 'KH06', 'NV02', N'COD',          N'Đang giao',    27380000, N'64 Lê Duẩn, Thanh Khê, Đà Nẵng',         N'Đóng gói chống sốc kỹ cho màn hình'),
('HD007', '2026-03-21', 'KH07', 'NV05', N'Chuyển khoản', N'Chờ xác nhận', 20770000, N'305 Điện Biên Phủ, Thanh Khê, Đà Nẵng',  N'Đơn đặt hàng trực tuyến qua Website'),
('HD008', '2026-03-23', 'KH01', 'NV01', N'Chuyển khoản', N'Hoàn thành',   38990000, N'48 Cao Thắng, Hải Châu, Đà Nẵng',        N'Khách VIP ưu tiên giao nhanh 2h');
GO

INSERT INTO dbo.CTHoaDon (MaHD, MaSP, SoLuong, DonGiaBan, ThanhTien) VALUES
('HD001', 'SP01', 1, 32990000, 32990000),
('HD001', 'SP14', 1,  4490000,  4490000),
('HD002', 'SP04', 1, 32490000, 32490000),
('HD002', 'SP11', 1,  5690000,  5690000),
('HD003', 'SP07', 2,  6490000, 12980000),
('HD003', 'SP15', 1,  4590000,  4590000),
('HD003', 'SP16', 1,  2390000,  2390000),
('HD004', 'SP02', 1, 29490000, 29490000),
('HD004', 'SP10', 1,  7490000,  7490000),
('HD005', 'SP05', 1, 29990000, 29990000),
('HD005', 'SP12', 1,  4290000,  4290000),
('HD006', 'SP13', 1, 17490000, 17490000),
('HD006', 'SP08', 1,  9890000,  9890000),
('HD007', 'SP06', 1, 15990000, 15990000),
('HD007', 'SP16', 2,  2390000,  4780000),
('HD008', 'SP03', 1, 38990000, 38990000);
GO

-- Kiểm tra nhanh số lượng bản ghi 7 bảng
SELECT N'DanhMuc'   AS Bang, COUNT(*) AS SoBanGhi FROM dbo.DanhMuc   UNION ALL
SELECT N'SanPham',           COUNT(*)             FROM dbo.SanPham   UNION ALL
SELECT N'NhanVien',          COUNT(*)             FROM dbo.NhanVien  UNION ALL
SELECT N'KhachHang',         COUNT(*)             FROM dbo.KhachHang UNION ALL
SELECT N'TaiKhoan',          COUNT(*)             FROM dbo.TaiKhoan  UNION ALL
SELECT N'HoaDon',            COUNT(*)             FROM dbo.HoaDon    UNION ALL
SELECT N'CTHoaDon',          COUNT(*)             FROM dbo.CTHoaDon;
GO
