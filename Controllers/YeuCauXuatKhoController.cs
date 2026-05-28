using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoCafe.API.Data;
using QuanLyKhoCafe.API.Models;

namespace QuanLyKhoCafe.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class YeuCauXuatKhoController : ControllerBase
	{
		private readonly QuanLyKhoCafeDbContext _context;

		public YeuCauXuatKhoController(QuanLyKhoCafeDbContext context)
		{
			_context = context;
		}

		// GET: api/YeuCauXuatKho
		[HttpGet]
		public async Task<IActionResult> LayDanhSach()
		{
			var danhSach = await _context.YeuCauXuatKhos
				.Include(x => x.NguoiYeuCau)
				.Include(x => x.ChiTietYeuCauXuatKhos)
					.ThenInclude(ct => ct.NguyenVatLieu)
				.OrderByDescending(x => x.NgayYeuCau)
				.Select(x => new
				{
					x.YeuCauXuatKhoId,
					x.MaYeuCau,
					x.NguoiYeuCauId,
					TenNguoiYeuCau = x.NguoiYeuCau.HoTen,
					x.NgayYeuCau,
					x.TrangThai,
					x.GhiChu,
					ChiTiet = x.ChiTietYeuCauXuatKhos.Select(ct => new
					{
						ct.ChiTietYeuCauXuatKhoId,
						ct.NguyenVatLieuId,
						ct.NguyenVatLieu.TenNguyenVatLieu,
						ct.SoLuongYeuCau,
						ct.GhiChu
					})
				})
				.ToListAsync();

			return Ok(danhSach);
		}

		// GET: api/YeuCauXuatKho/1
		[HttpGet("{id}")]
		public async Task<IActionResult> LayTheoId(int id)
		{
			var yeuCau = await _context.YeuCauXuatKhos
				.Include(x => x.NguoiYeuCau)
				.Include(x => x.ChiTietYeuCauXuatKhos)
					.ThenInclude(ct => ct.NguyenVatLieu)
				.Where(x => x.YeuCauXuatKhoId == id)
				.Select(x => new
				{
					x.YeuCauXuatKhoId,
					x.MaYeuCau,
					x.NguoiYeuCauId,
					TenNguoiYeuCau = x.NguoiYeuCau.HoTen,
					x.NgayYeuCau,
					x.TrangThai,
					x.GhiChu,
					ChiTiet = x.ChiTietYeuCauXuatKhos.Select(ct => new
					{
						ct.ChiTietYeuCauXuatKhoId,
						ct.NguyenVatLieuId,
						ct.NguyenVatLieu.TenNguyenVatLieu,
						ct.SoLuongYeuCau,
						ct.GhiChu
					})
				})
				.FirstOrDefaultAsync();

			if (yeuCau == null)
			{
				return NotFound("Không tìm thấy yêu cầu xuất kho.");
			}

			return Ok(yeuCau);
		}

		// POST: api/YeuCauXuatKho
		[HttpPost]
		public async Task<IActionResult> TaoYeuCau([FromBody] TaoYeuCauXuatKhoDto dto)
		{
			if (dto.ChiTiet == null || !dto.ChiTiet.Any())
			{
				return BadRequest("Yêu cầu xuất kho phải có ít nhất một nguyên vật liệu.");
			}

			var nguoiYeuCau = await _context.NguoiDungs
				.FirstOrDefaultAsync(x => x.NguoiDungId == dto.NguoiYeuCauId);

			if (nguoiYeuCau == null)
			{
				return BadRequest("Người yêu cầu không tồn tại.");
			}

			foreach (var item in dto.ChiTiet)
			{
				if (item.SoLuongYeuCau <= 0)
				{
					return BadRequest("Số lượng yêu cầu phải lớn hơn 0.");
				}

				var nguyenVatLieu = await _context.NguyenVatLieus
					.FirstOrDefaultAsync(x => x.NguyenVatLieuId == item.NguyenVatLieuId);

				if (nguyenVatLieu == null)
				{
					return BadRequest($"Nguyên vật liệu Id = {item.NguyenVatLieuId} không tồn tại.");
				}

				if (nguyenVatLieu.TrangThai == "NgungSuDung")
				{
					return BadRequest($"Nguyên vật liệu {nguyenVatLieu.TenNguyenVatLieu} đã ngưng sử dụng.");
				}
			}

			var yeuCau = new YeuCauXuatKho
			{
				MaYeuCau = TaoMaYeuCau(),
				NguoiYeuCauId = dto.NguoiYeuCauId,
				NgayYeuCau = DateTime.Now,
				TrangThai = "ChoXuLy",
				GhiChu = dto.GhiChu
			};

			_context.YeuCauXuatKhos.Add(yeuCau);
			await _context.SaveChangesAsync();

			foreach (var item in dto.ChiTiet)
			{
				var chiTiet = new ChiTietYeuCauXuatKho
				{
					YeuCauXuatKhoId = yeuCau.YeuCauXuatKhoId,
					NguyenVatLieuId = item.NguyenVatLieuId,
					SoLuongYeuCau = item.SoLuongYeuCau,
					GhiChu = item.GhiChu
				};

				_context.ChiTietYeuCauXuatKhos.Add(chiTiet);
			}

			await _context.SaveChangesAsync();

			return Ok(new
			{
				message = "Tạo yêu cầu xuất kho thành công.",
				data = new
				{
					yeuCau.YeuCauXuatKhoId,
					yeuCau.MaYeuCau,
					yeuCau.NguoiYeuCauId,
					yeuCau.NgayYeuCau,
					yeuCau.TrangThai,
					yeuCau.GhiChu
				}
			});
		}

		// PUT: api/YeuCauXuatKho/1/tu-choi
		[HttpPut("{id}/tu-choi")]
		public async Task<IActionResult> TuChoiYeuCau(int id, [FromBody] TuChoiYeuCauXuatKhoDto dto)
		{
			var yeuCau = await _context.YeuCauXuatKhos.FindAsync(id);

			if (yeuCau == null)
			{
				return NotFound("Không tìm thấy yêu cầu xuất kho.");
			}

			if (yeuCau.TrangThai != "ChoXuLy")
			{
				return BadRequest("Chỉ có thể từ chối yêu cầu đang chờ xử lý.");
			}

			yeuCau.TrangThai = "TuChoi";
			yeuCau.GhiChu = string.IsNullOrWhiteSpace(dto.LyDoTuChoi)
				? yeuCau.GhiChu
				: dto.LyDoTuChoi;

			await _context.SaveChangesAsync();

			return Ok(new
			{
				message = "Từ chối yêu cầu xuất kho thành công.",
				data = yeuCau
			});
		}

		// PUT: api/YeuCauXuatKho/1/da-lap-phieu
		[HttpPut("{id}/da-lap-phieu")]
		public async Task<IActionResult> DanhDauDaLapPhieu(int id)
		{
			var yeuCau = await _context.YeuCauXuatKhos.FindAsync(id);

			if (yeuCau == null)
			{
				return NotFound("Không tìm thấy yêu cầu xuất kho.");
			}

			if (yeuCau.TrangThai != "ChoXuLy")
			{
				return BadRequest("Chỉ có thể cập nhật yêu cầu đang chờ xử lý.");
			}

			yeuCau.TrangThai = "DaLapPhieu";

			await _context.SaveChangesAsync();

			return Ok(new
			{
				message = "Đã cập nhật trạng thái yêu cầu xuất kho thành đã lập phiếu.",
				data = yeuCau
			});
		}

		private static string TaoMaYeuCau()
		{
			return "YCXK" + DateTime.Now.ToString("yyyyMMddHHmmss");
		}
	}

	public class TaoYeuCauXuatKhoDto
	{
		public int NguoiYeuCauId { get; set; }

		public string? GhiChu { get; set; }

		public List<TaoChiTietYeuCauXuatKhoDto> ChiTiet { get; set; } = new();
	}

	public class TaoChiTietYeuCauXuatKhoDto
	{
		public int NguyenVatLieuId { get; set; }

		public decimal SoLuongYeuCau { get; set; }

		public string? GhiChu { get; set; }
	}

	public class TuChoiYeuCauXuatKhoDto
	{
		public string? LyDoTuChoi { get; set; }
	}
}