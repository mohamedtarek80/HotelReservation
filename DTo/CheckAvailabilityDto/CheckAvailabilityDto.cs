using System.ComponentModel.DataAnnotations;

namespace HotelReservation.DTo.CheckAvailabilityDto
{
    public class CheckAvailabilityDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "RoomId must be a positive room id")]
        public int RoomId { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }

    }
}
