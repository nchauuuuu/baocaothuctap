using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoCafe.API.Data;
using QuanLyKhoCafe.API.Models;

namespace QuanLyKhoCafe.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class PhieuNhapKhoController : ControllerBase
	{
		private readonly QuanLyKhoCafeDbContext _context;

		public PhieuNhapKhoController(QuanLyKhoCafeDbContext context)
		{
			_context = context;
		}

		// GET: api/PhieuNhapKho
		[HttpGet]
		public async Task<IActionResult> LayDanhSach()
		{
			var danhSach = await _context.PhieuNhapKhos
				.Include(x => x.NhaCungCap)
				.Include(x => x.NguoiLap)
				.Include(x => x.NguoiDuyet)
				.Include(x => x.ChiTietPhieuNhapKhos)
					.ThenInclude(ct => ct.NguyenVatLieu)
				.OrderByDescending(x => x.NgayNhap)
				.Select(x => new
				{
					x.PhieuNhapKhoId,
					x.MaPhieuNhap,
					x.NhaCungCapId,
					TenNhaCungCap = x.NhaCungCap != null ? x.NhaCungCap.TenNhaCungCap : null,
					x.NguoiLapId,
					TenNguoiLap = x.NguoiLap.HoTen,
					x.NguoiDuyetId,
					TenNguoiDuyet = x.NguoiDuyet != null ? x.NguoiDuyet.HoTen : null,
					x.NgayNhap,
					x.NgayDuyet,
					x.TrangThai,
					x.GhiChu,
					TongTien = x.ChiTietPhieuNhapKhos.Sum(ct => ct.SoLuongNhap * (ct.DonGia ?? 0)),
					ChiTiet = x.ChiTietPhieuNhapKhos.Select(ct => new
					{
						ct.ChiTietPhieuNhapKhoId,
						ct.NguyenVatLieuId,
						ct.NguyenVatLieu.TenNguyenVatLieu,
						ct.SoLuongNhap,
						ct.DonGia,
						ThanhTien = ct.SoLuongNhap * (ct.DonGia ?? 0),
						ct.GhiChu
					})
				})
				.ToListAsync();

			return Ok(danhSach);
		}

		// GET: api/PhieuNhapKho/1
		[HttpGet("{id}")]
		public async Task<IActionResult> LayTheoId(int id)
		{
			var phieu = await _context.PhieuNhapKhos
				.Include(x => x.NhaCungCap)
				.Include(x => x.NguoiLap)
				.Include(x => x.NguoiDuyet)
				.Include(x => x.ChiTietPhieuNhapKhos)
					.ThenInclude(ct => ct.NguyenVatLieu)
				.Where(x => x.PhieuNhapKhoId == id)
				.Select(x => new
				{
					x.PhieuNhapKhoId,
					x.MaPhieuNhap,
					x.NhaCungCapId,
					TenNhaCungCap = x.NhaCungCap != null ? x.NhaCungCap.TenNhaCungCap : null,
					x.NguoiLapId,
					TenNguoiLap = x.NguoiLap.HoTen,
					x.NguoiDuyetId,
					TenNguoiDuyet = x.NguoiDuyet != null ? x.NguoiDuyet.HoTen : null,
					x.NgayNhap,
					x.NgayDuyet,
					x.TrangThai,
					x.GhiChu,
					TongTien = x.ChiTietPhieuNhapKhos.Sum(ct => ct.SoLuongNhap * (ct.DonGia ?? 0)),
					ChiTiet = x.ChiTietPhieuNhapKhos.Select(ct => new
					{
						ct.ChiTietPhieuNhapKhoId,
						ct.NguyenVatLieuId,
						ct.NguyenVatLieu.TenNguyenVatLieu,
						ct.SoLuongNhap,
						ct.DonGia,
						ThanhTien = ct.SoLuongNhap * (ct.DonGia ?? 0),
						ct.GhiChu
					})
				})
				.FirstOrDefaultAsync();

			if (phieu == null)
			{
				return NotFound("Không tìm thấy phiếu nhập kho.");
			}

			return Ok(phieu);
		}

		// POST: api/PhieuNhapKho
		[HttpPost]
		public async Task<IActionResult> TaoPhieuNhap([FromBody] TaoPhieuNhapKhoDto dto)
		{
			var nguoiLap = await _context.NguoiDungs.FindAsync(dto.NguoiLapId);

			if (nguoiLap == null)
			{
				return BadRequest("Người lập phiếu không tồn tại.");
			}

			if (dto.NhaCungCapId != null)
			{
				var nhaCungCap = await _context.NhaCungCaps.FindAsync(dto.NhaCungCapId);

				if (nhaCungCap == null)
				{
					return BadRequest("Nhà cung cấp không tồn tại.");
				}
			}

			if (dto.ChiTiet == null || !dto.ChiTiet.Any())
			{
				return BadRequest("Phiếu nhập kho phải có ít nhất một nguyên vật liệu.");
			}

			foreach (var item in dto.ChiTiet)
			{
				if (item.SoLuongNhap <= 0)
				{
					return BadRequest("Số lượng nhập phải lớn hơn 0.");
				}

				if (item.DonGia != null && item.DonGia < 0)
				{
					return BadRequest("Đơn giá không được nhỏ hơn 0.");
				}

				var nguyenVatLieu = await _context.NguyenVatLieus.FindAsync(item.NguyenVatLieuId);

				if (nguyenVatLieu == null)
				{
					return BadRequest($"Nguyên vật liệu Id = {item.NguyenVatLieuId} không tồn tại.");
				}

				if (nguyenVatLieu.TrangThai == "NgungSuDung")
				{
					return BadRequest($"Nguyên vật liệu {nguyenVatLieu.TenNguyenVatLieu} đã ngưng sử dụng.");
				}
			}

			using var transaction = await _context.Database.BeginTransactionAsync();

			try
			{
				var phieu = new PhieuNhapKho
				{
					MaPhieuNhap = TaoMaPhieuNhap(),
					NhaCungCapId = dto.NhaCungCapId,
					NguoiLapId = dto.NguoiLapId,
					NgayNhap = DateTime.Now,
					TrangThai = "ChoDuyet",
					GhiChu = dto.GhiChu
				};

				_context.PhieuNhapKhos.Add(phieu);
				await _context.SaveChangesAsync();

				foreach (var item in dto.ChiTiet)
				{
					var chiTiet = new ChiTietPhieuNhapKho
					{
						PhieuNhapKhoId = phieu.PhieuNhapKhoId,
						NguyenVatLieuId = item.NguyenVatLieuId,
						SoLuongNhap = item.SoLuongNhap,
						DonGia = item.DonGia,
						GhiChu = item.GhiChu
					};

					_context.ChiTietPhieuNhapKhos.Add(chiTiet);
				}

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();

				return Ok(new
				{
					message = "Tạo phiếu nhập kho thành công.",
					data = new
					{
						phieu.PhieuNhapKhoId,
						phieu.MaPhieuNhap,
						phieu.NhaCungCapId,
						phieu.NguoiLapId,
						phieu.NgayNhap,
						phieu.TrangThai,
						phieu.GhiChu
					}
				});
			}
			catch
			{
				await transaction.RollbackAsync();
				return BadRequest("Có lỗi xảy ra khi tạo phiếu nhập kho.");
			}
		}

		// PUT: api/PhieuNhapKho/1/duyet
		[HttpPut("{id}/duyet")]
		public async Task<IActionResult> DuyetPhieuNhap(int id, [FromBody] DuyetPhieuNhapKhoDto dto)
		{
			var phieu = await _context.PhieuNhapKhos
				.Include(x => x.ChiTietPhieuNhapKhos)
				.FirstOrDefaultAsync(x => x.PhieuNhapKhoId == id);

			if (phieu == null)
			{
				return NotFound("Không tìm thấy phiếu nhập kho.");
			}

			if (phieu.TrangThai == "DaDuyet")
			{
				return BadRequest("Phiếu nhập kho đã được duyệt trước đó.");
			}

			if (phieu.TrangThai == "TuChoi")
			{
				return BadRequest("Không thể duyệt phiếu đã bị từ chối.");
			}

			var nguoiDuyet = await _context.NguoiDungs.FindAsync(dto.NguoiDuyetId);

			if (nguoiDuyet == null)
			{
				return BadRequest("Người duyệt không tồn tại.");
			}

			if (!phieu.ChiTietPhieuNhapKhos.Any())
			{
				return BadRequest("Phiếu nhập kho chưa có chi tiết nguyên vật liệu.");
			}

			using var transaction = await _context.Database.BeginTransactionAsync();

			try
			{
				foreach (var chiTiet in phieu.ChiTietPhieuNhapKhos)
				{
					var nguyenVatLieu = await _context.NguyenVatLieus
						.FirstOrDefaultAsync(x => x.NguyenVatLieuId == chiTiet.NguyenVatLieuId);

					if (nguyenVatLieu == null)
					{
						return BadRequest($"Nguyên vật liệu Id = {chiTiet.NguyenVatLieuId} không tồn tại.");
					}

					var tonTruoc = nguyenVatLieu.TonHienTai;
					var tonSau = tonTruoc + chiTiet.SoLuongNhap;

					nguyenVatLieu.TonHienTai = tonSau;

					var lichSu = new LichSuTonKho
					{
						NguyenVatLieuId = nguyenVatLieu.NguyenVatLieuId,
						LoaiGiaoDich = "NhapKho",
						BangLienQuan = "PhieuNhapKho",
						BanGhiLienQuanId = phieu.PhieuNhapKhoId,
						SoLuongThayDoi = chiTiet.SoLuongNhap,
						TonTruoc = tonTruoc,
						TonSau = tonSau,
						NguoiThucHienId = dto.NguoiDuyetId,
						ThoiGian = DateTime.Now,
						GhiChu = $"Duyệt phiếu nhập {phieu.MaPhieuNhap}"
					};

					_context.LichSuTonKhos.Add(lichSu);
				}

				phieu.TrangThai = "DaDuyet";
				phieu.NguoiDuyetId = dto.NguoiDuyetId;
				phieu.NgayDuyet = DateTime.Now;

				await _context.SaveChangesAsync();
				await transaction.CommitAsync();

				return Ok(new
				{
					message = "Duyệt phiếu nhập kho thành công. Tồn kho đã được cộng.",
					data = new
					{
						phieu.PhieuNhapKhoId,
						phieu.MaPhieuNhap,
						phieu.TrangThai,
						phieu.NguoiDuyetId,
						phieu.NgayDuyet
					}
				});
			}
			catch
			{
				await transaction.RollbackAsync();
				return BadRequest("Có lỗi xảy ra khi duyệt phiếu nhập kho.");
			}
		}

		// PUT: api/PhieuNhapKho/1/tu-choi
		[HttpPut("{id}/tu-choi")]
		public async Task<IActionResult> TuChoiPhieuNhap(int id, [FromBody] TuChoiPhieuNhapKhoDto dto)
		{
			var phieu = await _context.PhieuNhapKhos.FindAsync(id);

			if (phieu == null)
			{
				return NotFound("Không tìm thấy phiếu nhập kho.");
			}

			if (phieu.TrangThai == "DaDuyet")
			{
				return BadRequest("Không thể từ chối phiếu đã duyệt.");
			}

			phieu.TrangThai = "TuChoi";
			phieu.GhiChu = string.IsNullOrWhiteSpace(dto.LyDoTuChoi)
				? phieu.GhiChu
				: dto.LyDoTuChoi;

			await _context.SaveChangesAsync();

			return Ok(new
			{
				message = "Từ chối phiếu nhập kho thành công.",
				data = phieu
			});
		}

		private static string TaoMaPhieuNhap()
		{
			return "PNK" + DateTime.Now.ToString("yyyyMMddHHmmss");
		}
	}

	public class TaoPhieuNhapKhoDto
	{
		public int? NhaCungCapId { get; set; }

		public int NguoiLapId { get; set; }

		public string? GhiChu { get; set; }

		public List<TaoChiTietPhieuNhapKhoDto> ChiTiet { get; set; } = new();
	}

	public class TaoChiTietPhieuNhapKhoDto
	{
		public int NguyenVatLieuId { get; set; }

		public decimal SoLuongNhap { get; set; }

		public decimal? DonGia { get; set; }

		public string? GhiChu { get; set; }
	}

	public class DuyetPhieuNhapKhoDto
	{
		public int NguoiDuyetId { get; set; }
	}

	public class TuChoiPhieuNhapKhoDto
	{
		public string? LyDoTuChoi { get; set; }
	}
}