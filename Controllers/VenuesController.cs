using E7gezhaa.API.Entities;
using E7gezhaa.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace E7gezhaa.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VenuesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IFileService _fileService;

        public VenuesController(AppDbContext context, IFileService fileService)
        {
            _context = context;
            _fileService = fileService;
        }

        // 1. الـ Endpoint لإنشاء قاعة جديدة
        [HttpPost]
        [Authorize(Roles = "Admin,Vendor")]
        public async Task<ActionResult<Venue>> PostVenue([FromForm] Venue venue, IFormFile? imageFile)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                venue.VendorId = userId; // ربط إجباري
                _context.Venues.Add(venue);
                await _context.SaveChangesAsync();

                if (imageFile != null)
                {
                    var imageUrl = await _fileService.UploadImageAsync(imageFile, "venues");
                    _context.VenueImages.Add(new VenueImage { VenueId = venue.Id, ImageUrl = imageUrl });
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                return Ok(venue);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                return BadRequest("فشل إنشاء القاعة.");
            }
        }

        // 2. الـ Endpoint فائقة الأمان والنهائية لتخطي خطأ الـ VendorId1 تماماً
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetVenueDetails([FromRoute] int id)
        {
            try
            {
                // أ. جلب حقول القاعة وتحويلها مباشرة لـ DTO (لتخطي الـ Shadow Properties تماماً من الـ Memory)
                var venueDetailsDto = await _context.Venues
                    .Where(v => v.Id == id)
                    .Select(v => new E7gezhaa.API.DTOs.VenueDetailsDto
                    {
                        Id = v.Id,
                        Name = v.Name ?? "قاعة بدون اسم",
                        Category = v.Category ?? "عام",
                        PricePerHour = v.PricePerHour,
                        Capacity = v.Capacity,
                        Description = v.Description ?? "لا يوجد وصف متوفر حالياً.",
                        Location = v.Location ?? "غير محدد",
                        Features = v.Features ?? "",
                        Images = new List<string>(), // هنملاها بشكل منفصل في الخطوة القادمة
                        TimeSlots = new List<E7gezhaa.API.DTOs.VenueTimeSlotDto>() // هنملاها بشكل منفصل في الخطوة القادمة
                    })
                    .FirstOrDefaultAsync();

                // لو القاعة مش موجودة في قاعدة البيانات نرجع 404 صريحة
                if (venueDetailsDto == null)
                {
                    return NotFound(new { message = "القاعة غير موجودة في قاعدة البيانات." });
                }

                // ب. جلب الصور الخاصة بالقاعة من جدولها مباشرة وبشكل مستقل
                var venueImages = await _context.VenueImages
                    .Where(img => img.VenueId == id)
                    .Select(img => img.ImageUrl ?? "")
                    .ToListAsync();

                // ج. جلب المواعيد (TimeSlots) الخاصة بالقاعة بشكل مستقل تماماً
                var timeSlots = await _context.TimeSlots
                    .Where(ts => ts.VenueId == id)
                    .Select(ts => new E7gezhaa.API.DTOs.VenueTimeSlotDto
                    {
                        Id = ts.Id,
                        StartTime = ts.StartTime,
                        EndTime = ts.EndTime,
                        IsBooked = ts.IsBooked
                    })
                    .ToListAsync();

                // د. دمج القوائم المستقلة داخل كائن الـ DTO النهائي النظيف
                venueDetailsDto.Images = venueImages;
                venueDetailsDto.TimeSlots = timeSlots;

                return Ok(venueDetailsDto);
            }
            catch (Exception ex)
            {
                // طباعة تفاصيل الخطأ في تيرمنال الباك اند للمراقبة وسهولة التتبع
                Console.WriteLine($"❌ خطأ داخلي أثناء معالجة تفاصيل القاعة: {ex.Message}");
                return StatusCode(500, new { message = $"حدث عطل في السيرفر أثناء جلب البيانات: {ex.Message}" });
            }
        }
    }
}