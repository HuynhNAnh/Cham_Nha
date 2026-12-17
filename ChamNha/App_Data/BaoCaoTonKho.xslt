<?xml version="1.0" encoding="utf-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
	<xsl:output method="html" encoding="utf-8" omit-xml-declaration="yes" />
	<xsl:template match="/">
	<html lang="vi">
	  <head>
		<meta charset="utf-8" />
		<meta name="viewport" content="width=device-width, initial-scale=1" />
		<title>Báo Cáo Tồn Kho — Nội Thất Chạm Nhà</title>
		<link rel="preconnect" href="https://fonts.googleapis.com" />
		<link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="anonymous" />
		<link href="https://fonts.googleapis.com/css2?family=Be+Vietnam+Pro:wght@300;400;500&amp;family=Cormorant+Garamond:ital,wght@0,400;0,500;0,600;1,400&amp;display=swap" rel="stylesheet" />
		<style><![CDATA[
			* { box-sizing: border-box; }
			body {
				margin: 0;
				padding: 40px 24px;
				background: #FAF7F2;
				color: #1F1D1A;
				font-family: 'Be Vietnam Pro', 'Segoe UI', -apple-system, sans-serif;
				font-size: 14px;
				font-weight: 400;
				line-height: 1.65;
				-webkit-font-smoothing: antialiased;
			}
			.sheet {
				max-width: 1120px;
				margin: 0 auto;
				background: #FFFFFF;
				border: 1px solid #EAE2D7;
				border-radius: 18px;
				padding: 44px 48px;
				box-shadow: 0 14px 40px rgba(31, 29, 26, 0.05);
			}
			.report-head {
				display: flex;
				justify-content: space-between;
				align-items: flex-start;
				gap: 24px;
				padding-bottom: 26px;
				margin-bottom: 28px;
				border-bottom: 1px solid #DFD4C6;
			}
			.brand {
				font-family: 'Cormorant Garamond', 'Times New Roman', serif;
				font-size: 24px;
				font-weight: 500;
				letter-spacing: 0.14em;
				color: #1F1D1A;
			}
			.brand span { color: #7A5434; }
			.report-head h1 {
				margin: 10px 0 6px;
				font-family: 'Cormorant Garamond', 'Times New Roman', serif;
				font-size: 40px;
				font-weight: 400;
				line-height: 1.12;
				letter-spacing: 0.01em;
				color: #7A5434;
			}
			.meta {
				color: #7C7267;
				font-size: 13px;
				font-weight: 300;
				margin: 0;
			}
			.meta span {
				color: #1F1D1A;
				font-weight: 400;
			}
			.print-btn {
				border: 1px solid #7A5434;
				border-radius: 999px;
				background: #7A5434;
				color: #FFFDF9;
				padding: 10px 22px;
				font-family: 'Be Vietnam Pro', sans-serif;
				font-size: 13px;
				font-weight: 400;
				letter-spacing: 0.02em;
				cursor: pointer;
				transition: background-color 0.2s ease;
			}
			.print-btn:hover { background: #5E3E24; }
			table {
				width: 100%;
				border-collapse: collapse;
			}
			th {
				background: #F6F1EA;
				color: #6B5D4F;
				text-align: left;
				padding: 13px 16px;
				font-size: 11px;
				font-weight: 500;
				text-transform: uppercase;
				letter-spacing: 0.1em;
				border-top: 1px solid #E5DBCE;
				border-bottom: 1px solid #DFD4C6;
				white-space: nowrap;
			}
			td {
				border-bottom: 1px solid #F1EAE0;
				padding: 15px 16px;
				vertical-align: middle;
				font-weight: 400;
				color: #3E3831;
			}
			tbody tr:hover td { background: #FCFBF8; }
			.prod-name {
				color: #1F1D1A;
				font-weight: 400;
				font-size: 14.5px;
			}
			.muted-cell {
				color: #6E6459;
				font-weight: 300;
			}
			.num {
				text-align: right;
				white-space: nowrap;
				font-variant-numeric: tabular-nums;
			}
			.line-total {
				color: #7A5434;
				font-weight: 500;
			}
			.code {
				display: inline-block;
				padding: 3px 10px;
				border-radius: 999px;
				background: #F6F0E7;
				color: #7A5434;
				font-weight: 400;
				font-size: 12px;
				letter-spacing: 0.04em;
			}
			.summary-bar {
				margin-top: 28px;
				padding: 22px 28px;
				border-radius: 14px;
				background: #F7F2EA;
				border: 1px solid #EAE0D2;
				display: flex;
				justify-content: space-between;
				align-items: baseline;
				flex-wrap: wrap;
				gap: 14px;
			}
			.summary-label {
				color: #685E53;
				font-weight: 400;
				font-size: 13.5px;
			}
			.grand-total {
				font-family: 'Cormorant Garamond', 'Times New Roman', serif;
				font-size: 32px;
				font-weight: 500;
				color: #7A5434;
				margin-left: 10px;
			}
			@media print {
				body { background: #fff; padding: 0; }
				.sheet { box-shadow: none; border: 0; padding: 0; }
				.print-btn { display: none; }
			}
		]]></style>
	  </head>
	  <body>
		<div class="sheet">
			<div class="report-head">
				<div>
					<div class="brand">CHẠM <span>NHÀ</span></div>
					<h1>Báo Cáo Tồn Kho Nội Thất</h1>
					<p class="meta">Ngày xuất báo cáo: <span><xsl:value-of select="BaoCao/@NgayXuat" /></span> · Showroom Nội Thất Chạm Nhà Đà Nẵng</p>
				</div>
				<button class="print-btn" onclick="window.print()">In báo cáo</button>
			</div>

			<table>
			  <thead>
				<tr>
				  <th>Mã SP</th>
				  <th>Tên sản phẩm</th>
				  <th>Danh mục</th>
				  <th>Chất liệu</th>
				  <th class="num">Đơn giá</th>
				  <th class="num">Tồn kho</th>
				  <th class="num">Thành tiền</th>
				</tr>
			  </thead>
			  <tbody>
				<xsl:for-each select="BaoCao/SanPham">
				  <tr>
					<td><span class="code"><xsl:value-of select="MaSP" /></span></td>
					<td class="prod-name"><xsl:value-of select="TenSP" /></td>
					<td class="muted-cell"><xsl:value-of select="DanhMuc" /></td>
					<td class="muted-cell"><xsl:value-of select="ChatLieu" /></td>
					<td class="num"><xsl:value-of select="GiaBan" /> ₫</td>
					<td class="num"><xsl:value-of select="SoLuongTon" /></td>
					<td class="num line-total"><xsl:value-of select="ThanhTien" /> ₫</td>
				  </tr>
				</xsl:for-each>
			  </tbody>
			</table>

			<div class="summary-bar">
			  <span class="summary-label">Tổng số mặt hàng: <xsl:value-of select="count(BaoCao/SanPham)" /> thiết kế</span>
			  <div>
				<span class="summary-label">Tổng giá trị tồn kho:</span>
				<span class="grand-total">
				  <xsl:value-of select="translate(format-number(number(BaoCao/TongGiaTriTatCaSanPham), '#,##0'), ',', '.')" /> ₫
				</span>
			  </div>
			</div>
		</div>
	  </body>
	</html>
  </xsl:template>
</xsl:stylesheet>
