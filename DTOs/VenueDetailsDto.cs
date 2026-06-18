using System;
using System.Collections.Generic;

namespace E7gezhaa.API.DTOs
{
    public class VenueDetailsDto
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Category { get; set; }
        public decimal? PricePerHour { get; set; }
        public int? Capacity { get; set; }
        public string? Description { get; set; }
        public string? Location { get; set; }
        public string? Features { get; set; }

        // لستة لينكات الصور اللي هتروح للفرونت اند
        public List<string> Images { get; set; } = new();

        // لستة المواعيد المتاحة جوه صفحة التفاصيل
        public List<VenueTimeSlotDto> TimeSlots { get; set; } = new();
    }

    public class VenueTimeSlotDto
    {
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public bool IsBooked { get; set; }
    }
}