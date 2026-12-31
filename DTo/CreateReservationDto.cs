using System.ComponentModel.DataAnnotations;

namespace HotelReservation.DTo
{
    public class CreateReservationDto
    {
        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "RoomId must be a positive room id")]
        public int RoomId { get; set; }
        [Required]
        public DateTime CheckIn { get; set; }
        [Required]
        public DateTime CheckOut { get; set; }
       


    }
}
