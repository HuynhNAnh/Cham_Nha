<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" omit-xml-declaration="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <title>Danh Sách Sản Phẩm — Nội Thất Chạm Nhà</title>
        <link href="https://fonts.googleapis.com/css2?family=Be+Vietnam+Pro:wght@300;400;500&amp;family=Cormorant+Garamond:wght@400;500&amp;display=swap" rel="stylesheet" />
        <style><![CDATA[
          * { box-sizing: border-box; }
          body { margin: 0; padding: 36px 24px; background: #FAF7F2; color: #1F1D1A; font-family: 'Be Vietnam Pro', 'Segoe UI', sans-serif; font-size: 13.5px; line-height: 1.6; }
          .sheet { max-width: 1180px; margin: 0 auto; background: #fff; border: 1px solid #EAE2D7; border-radius: 16px; padding: 40px 44px; box-shadow: 0 12px 36px rgba(31,29,26,0.05); }
          .head { display: flex; justify-content: space-between; align-items: flex-start; padding-bottom: 22px; margin-bottom: 24px; border-bottom: 1px solid #DFD4C6; }
          .brand { font-family: 'Cormorant Garamond', serif; font-size: 23px; font-weight: 500; letter-spacing: 0.14em; }
          .brand span { color: #7A5434; }
          h1 { font-family: 'Cormorant Garamond', serif; font-size: 38px; font-weight: 400; color: #7A5434; margin: 8px 0 4px; line-height: 1.12; }
          .meta { color: #7A7065; font-size: 13px; font-weight: 300; margin: 0; }
          .btn-print { border: 0; border-radius: 999px; background: #7A5434; color: #fff; padding: 10px 22px; font-size: 13px; cursor: pointer; }
          table { width: 100%; border-collapse: collapse; }
          th { background: #F6F1EA; color: #6B5D4F; text-align: left; padding: 12px 14px; font-size: 11px; font-weight: 500; text-transform: uppercase; letter-spacing: 0.08em; border-top: 1px solid #E5DBCE; border-bottom: 1px solid #DFD4C6; white-space: nowrap; }
          td { padding: 13px 14px; border-bottom: 1px solid #F1EAE0; color: #3D3730; }
          .num { text-align: right; white-space: nowrap; }
          .price { color: #7A5434; font-weight: 500; }
          .code { display: inline-block; padding: 2px 9px; border-radius: 999px; background: #F6F0E7; color: #7A5434; font-size: 12px; }
          .foot { margin-top: 24px; padding: 18px 24px; border-radius: 12px; background: #F7F2EA; display: flex; justify-content: space-between; align-items: baseline; }
          .foot strong { font-family: 'Cormorant Garamond', serif; font-size: 28px; font-weight: 500; color: #7A5434; }
          @media print { body { background: #fff; padding: 0; } .sheet { border: 0; box-shadow: none; padding: 0; } .btn-print { display: none; } }
        ]]></style>
      </head>
      <body>
        <div class="sheet">
          <div class="head">
            <div>
              <div class="brand">CHẠM <span>NHÀ</span></div>
              <h1>Danh Sách Sản Phẩm Showroom</h1>
              <p class="meta">Ngày xuất: <xsl:value-of select="DanhSachSanPham/@NgayXuat" /> · Showroom Nội Thất Chạm Nhà Đà Nẵng</p>
            </div>
            <button class="btn-print" onclick="window.print()">In danh sách</button>
          </div>
          <table>
            <thead>
              <tr>
                <th>Mã SP</th>
                <th>Tên sản phẩm</th>
                <th>Danh mục</th>
                <th>Chất liệu</th>
                <th>Kích thước</th>
                <th>Màu sắc</th>
                <th class="num">Giá bán</th>
                <th class="num">Tồn</th>
                <th>Bảo hành</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="DanhSachSanPham/SanPham">
                <tr>
                  <td><span class="code"><xsl:value-of select="MaSP" /></span></td>
                  <td style="color:#1F1D1A"><xsl:value-of select="TenSP" /></td>
                  <td><xsl:value-of select="DanhMuc" /></td>
                  <td><xsl:value-of select="ChatLieu" /></td>
                  <td><xsl:value-of select="KichThuoc" /></td>
                  <td><xsl:value-of select="MauSac" /></td>
                  <td class="num price"><xsl:value-of select="GiaBanHienThi" /> ₫</td>
                  <td class="num"><xsl:value-of select="SoLuongTon" /></td>
                  <td><xsl:value-of select="BaoHanh" /></td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
          <div class="foot">
            <span>Tổng cộng: <xsl:value-of select="count(DanhSachSanPham/SanPham)" /> mẫu thiết kế · Tổng tồn kho: <xsl:value-of select="DanhSachSanPham/@TongTon" /> sản phẩm</span>
            <div>Tổng giá trị kho: <strong><xsl:value-of select="DanhSachSanPham/@TongGiaTri" /> ₫</strong></div>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
