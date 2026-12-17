<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" omit-xml-declaration="yes" />
  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8" />
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <title>Hóa Đơn <xsl:value-of select="HoaDon/@MaDH" /> — Nội Thất Chạm Nhà</title>
        <link href="https://fonts.googleapis.com/css2?family=Be+Vietnam+Pro:wght@300;400;500&amp;family=Cormorant+Garamond:wght@400;500&amp;display=swap" rel="stylesheet" />
        <style><![CDATA[
          * { box-sizing: border-box; }
          body { margin: 0; padding: 36px 20px; background: #FAF7F2; color: #1F1D1A; font-family: 'Be Vietnam Pro', 'Segoe UI', sans-serif; font-size: 14px; line-height: 1.65; }
          .invoice { max-width: 860px; margin: 0 auto; background: #fff; border: 1px solid #EAE2D7; border-radius: 18px; padding: 44px 48px; box-shadow: 0 14px 40px rgba(31,29,26,0.06); }
          .inv-head { display: flex; justify-content: space-between; align-items: flex-start; padding-bottom: 22px; margin-bottom: 24px; border-bottom: 1px solid #DFD4C6; }
          .brand { font-family: 'Cormorant Garamond', serif; font-size: 25px; font-weight: 500; letter-spacing: 0.14em; }
          .brand span { color: #7A5434; }
          h1 { font-family: 'Cormorant Garamond', serif; font-size: 38px; font-weight: 400; color: #7A5434; margin: 8px 0 4px; line-height: 1.1; }
          .muted { color: #756B60; font-size: 13px; font-weight: 300; }
          .btn-print { border: 0; border-radius: 999px; background: #7A5434; color: #fff; padding: 10px 22px; font-size: 13px; cursor: pointer; }
          .meta-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 14px 28px; padding: 20px 24px; background: #FAF7F2; border-radius: 12px; margin-bottom: 26px; }
          .meta-grid small { display: block; font-size: 11px; text-transform: uppercase; letter-spacing: 0.08em; color: #847A6E; }
          table { width: 100%; border-collapse: collapse; margin-bottom: 20px; }
          th { background: #F6F1EA; color: #6B5D4F; text-align: left; padding: 12px 14px; font-size: 11px; font-weight: 500; text-transform: uppercase; letter-spacing: 0.08em; border-top: 1px solid #E5DBCE; border-bottom: 1px solid #DFD4C6; }
          td { padding: 14px; border-bottom: 1px solid #F1EAE0; }
          .num { text-align: right; white-space: nowrap; }
          .totals { max-width: 340px; margin-left: auto; display: grid; gap: 10px; }
          .tot-row { display: flex; justify-content: space-between; color: #554E46; }
          .tot-grand { padding-top: 12px; border-top: 1px solid #DFD4C6; align-items: baseline; }
          .tot-grand strong { font-family: 'Cormorant Garamond', serif; font-size: 30px; font-weight: 500; color: #7A5434; }
          .inv-foot { margin-top: 32px; padding-top: 16px; border-top: 1px dashed #DFD4C6; display: flex; justify-content: space-between; font-size: 12.5px; color: #847A6E; }
          @media print { body { background: #fff; padding: 0; } .invoice { border: 0; box-shadow: none; padding: 0; } .btn-print { display: none; } }
        ]]></style>
      </head>
      <body>
        <div class="invoice">
          <div class="inv-head">
            <div>
              <div class="brand">CHẠM <span>NHÀ</span></div>
              <h1>Hóa Đơn Bán Hàng</h1>
              <div class="muted">248 Nguyễn Văn Linh, Hải Châu, Đà Nẵng · Hotline: 0905 123 456</div>
            </div>
            <button class="btn-print" onclick="window.print()">In hóa đơn</button>
          </div>
          <div class="meta-grid">
            <div><small>Mã đơn hàng</small><span><xsl:value-of select="HoaDon/@MaDH" /></span></div>
            <div><small>Ngày đặt hàng</small><span><xsl:value-of select="HoaDon/@NgayDat" /> · <xsl:value-of select="HoaDon/@TrangThai" /></span></div>
            <div><small>Khách hàng / Người nhận</small><span><xsl:value-of select="HoaDon/KhachHang/HoTen" /> (<xsl:value-of select="HoaDon/KhachHang/SoDienThoai" />)</span></div>
            <div><small>Phương thức thanh toán</small><span><xsl:value-of select="HoaDon/ThanhToan/PhuongThuc" /></span></div>
            <div style="grid-column:1/-1"><small>Địa chỉ giao hàng</small><span><xsl:value-of select="HoaDon/KhachHang/DiaChi" /></span></div>
          </div>
          <table>
            <thead>
              <tr>
                <th>Mã SP</th>
                <th>Tên sản phẩm</th>
                <th class="num">SL</th>
                <th class="num">Đơn giá</th>
                <th class="num">Thành tiền</th>
              </tr>
            </thead>
            <tbody>
              <xsl:for-each select="HoaDon/ChiTiet/SanPham">
                <tr>
                  <td><xsl:value-of select="MaSP" /></td>
                  <td><xsl:value-of select="TenSP" /></td>
                  <td class="num"><xsl:value-of select="SoLuong" /></td>
                  <td class="num"><xsl:value-of select="DonGiaHienThi" /> ₫</td>
                  <td class="num" style="color:#7A5434"><xsl:value-of select="ThanhTienHienThi" /> ₫</td>
                </tr>
              </xsl:for-each>
            </tbody>
          </table>
          <div class="totals">
            <div class="tot-row"><span>Tạm tính</span><span><xsl:value-of select="HoaDon/ThanhToan/TamTinhHienThi" /> ₫</span></div>
            <xsl:if test="number(HoaDon/ThanhToan/GiamGia) &gt; 0">
              <div class="tot-row" style="color:#2C6B4F"><span>Ưu đãi (<xsl:value-of select="HoaDon/ThanhToan/MaVoucher" />)</span><span>-<xsl:value-of select="HoaDon/ThanhToan/GiamGiaHienThi" /> ₫</span></div>
            </xsl:if>
            <div class="tot-row"><span>Phí vận chuyển</span><span><xsl:value-of select="HoaDon/ThanhToan/PhiVanChuyenHienThi" /></span></div>
            <div class="tot-row tot-grand"><span>Tổng thanh toán</span><strong><xsl:value-of select="HoaDon/ThanhToan/TongThanhToanHienThi" /> ₫</strong></div>
          </div>
          <div class="inv-foot">
            <span>Cảm ơn Quý khách đã tin chọn Nội Thất Chạm Nhà.</span>
            <span>Xuất bản qua XSLT · Bảo hành chính hãng 12–36 tháng</span>
          </div>
        </div>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
