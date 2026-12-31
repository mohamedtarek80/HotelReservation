using System.Security.Claims;
using HotelReservation.Controllers;
using HotelReservation.DTo;
using HotelReservation.DTo.CheckAvailabilityDto;
using HotelReservation.model;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HotelReservation.Tests
{
    /// <summary>
    /// Covers the booking rules in <see cref="ReservationController"/>.
    /// Uses the EF Core in-memory provider, so no SQL Server instance is needed.
    /// </summary>
    public class ReservationControllerTests
    {
        private const int CustomerId = 7;

        private static AppDbContext CreateContext() =>
            new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        private static ReservationController CreateController(AppDbContext context, int userId = CustomerId)
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Name, "Test Customer"),
                new Claim(ClaimTypes.Email, "customer@example.com"),
                new Claim(ClaimTypes.Role, "customer")
            }, "TestScheme"));

            return new ReservationController(context)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = user }
                }
            };
        }

        private static async Task<Room> SeedRoomAsync(AppDbContext context, decimal pricePerNight = 500m)
        {
            var hotel = new Hotel
            {
                Name = "Nile Hotel",
                Description = "Riverside hotel",
                Address = "Cairo",
                Rating = 4.5m
            };
            var roomType = new RoomType { Name = "Double", Description = "Two beds" };

            context.Hotels.Add(hotel);
            context.RoomTypes.Add(roomType);
            await context.SaveChangesAsync();

            var room = new Room
            {
                RoomNumber = 101,
                PricePerNight = pricePerNight,
                IsAvailable = true,
                HotelId = hotel.Id,
                RoomTypeId = roomType.Id
            };

            context.Rooms.Add(room);
            await context.SaveChangesAsync();

            return room;
        }

        private static async Task<Reservation> SeedReservationAsync(
            AppDbContext context,
            int roomId,
            DateTime checkIn,
            DateTime checkOut,
            string status = "Pending",
            int userId = CustomerId)
        {
            var reservation = new Reservation
            {
                UserId = userId,
                RoomId = roomId,
                CheckIn = checkIn,
                CheckOut = checkOut,
                TotalPrice = (checkOut - checkIn).Days * 500m,
                Status = status
            };

            context.Reservations.Add(reservation);
            await context.SaveChangesAsync();

            return reservation;
        }

        [Fact]
        public async Task CreateReservation_CalculatesTotalPriceFromNumberOfNights()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context, pricePerNight: 500m);
            var controller = CreateController(context);
            var checkIn = DateTime.UtcNow.Date.AddDays(10);
            var checkOut = checkIn.AddDays(3);

            var result = await controller.CreateReservation(new CreateReservationDto
            {
                RoomId = room.Id,
                CheckIn = checkIn,
                CheckOut = checkOut
            });

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            var dto = Assert.IsType<ReservationDto>(ok.Value);

            Assert.Equal(1500m, dto.TotalPrice);
            Assert.Equal("Pending", dto.Status);
            Assert.Equal(CustomerId, dto.UserId);
            Assert.Equal(room.RoomNumber, dto.RoomNumber);
            Assert.Single(context.Reservations);
        }

        [Fact]
        public async Task CreateReservation_RejectsCheckOutThatIsNotAfterCheckIn()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var controller = CreateController(context);
            var day = DateTime.UtcNow.Date.AddDays(10);

            var result = await controller.CreateReservation(new CreateReservationDto
            {
                RoomId = room.Id,
                CheckIn = day,
                CheckOut = day
            });

            var bad = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal("Check-out must be after check-in", bad.Value);
            Assert.Empty(context.Reservations);
        }

        [Fact]
        public async Task CreateReservation_RejectsCheckInInThePast()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var controller = CreateController(context);

            var result = await controller.CreateReservation(new CreateReservationDto
            {
                RoomId = room.Id,
                CheckIn = DateTime.UtcNow.Date.AddDays(-2),
                CheckOut = DateTime.UtcNow.Date.AddDays(2)
            });

            var bad = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal("Check-in date cannot be in the past", bad.Value);
            Assert.Empty(context.Reservations);
        }

        [Fact]
        public async Task CreateReservation_ReturnsNotFoundForUnknownRoom()
        {
            await using var context = CreateContext();
            await SeedRoomAsync(context);
            var controller = CreateController(context);

            var result = await controller.CreateReservation(new CreateReservationDto
            {
                RoomId = 9999,
                CheckIn = DateTime.UtcNow.Date.AddDays(10),
                CheckOut = DateTime.UtcNow.Date.AddDays(12)
            });

            var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
            Assert.Equal("Room not found", notFound.Value);
        }

        [Fact]
        public async Task CreateReservation_RejectsOverlappingDates()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            await SeedReservationAsync(context, room.Id, start, start.AddDays(3));
            var controller = CreateController(context);

            var result = await controller.CreateReservation(new CreateReservationDto
            {
                RoomId = room.Id,
                CheckIn = start.AddDays(1),
                CheckOut = start.AddDays(4)
            });

            var bad = Assert.IsType<BadRequestObjectResult>(result.Result);
            Assert.Equal("Room is already reserved for these dates", bad.Value);
            Assert.Single(context.Reservations);
        }

        [Fact]
        public async Task CreateReservation_AllowsDatesThatFollowACancelledReservation()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            await SeedReservationAsync(context, room.Id, start, start.AddDays(3), status: "Cancelled");
            var controller = CreateController(context);

            var result = await controller.CreateReservation(new CreateReservationDto
            {
                RoomId = room.Id,
                CheckIn = start,
                CheckOut = start.AddDays(3)
            });

            Assert.IsType<OkObjectResult>(result.Result);
            Assert.Equal(2, context.Reservations.Count());
        }

        [Fact]
        public async Task CancelReservation_SetsStatusToCancelled()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            var reservation = await SeedReservationAsync(context, room.Id, start, start.AddDays(2));
            var controller = CreateController(context);

            var result = await controller.CancelReservation(reservation.Id);

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal("Cancelled", (await context.Reservations.FindAsync(reservation.Id))!.Status);
        }

        [Fact]
        public async Task CancelReservation_RejectsAnAlreadyCancelledReservation()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            var reservation = await SeedReservationAsync(context, room.Id, start, start.AddDays(2), status: "Cancelled");
            var controller = CreateController(context);

            var result = await controller.CancelReservation(reservation.Id);

            var bad = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Reservation is already cancelled", bad.Value);
        }

        [Fact]
        public async Task CancelReservation_ReturnsNotFoundForAnotherUsersReservation()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            var reservation = await SeedReservationAsync(context, room.Id, start, start.AddDays(2), userId: CustomerId + 1);
            var controller = CreateController(context);

            var result = await controller.CancelReservation(reservation.Id);

            Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal("Pending", (await context.Reservations.FindAsync(reservation.Id))!.Status);
        }

        [Fact]
        public async Task CheckAvailability_ReturnsFalseWhenTheRoomIsBooked()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            await SeedReservationAsync(context, room.Id, start, start.AddDays(3));
            var controller = CreateController(context);

            var result = await controller.CheckAvailability(new CheckAvailabilityDto
            {
                RoomId = room.Id,
                CheckIn = start.AddDays(2),
                CheckOut = start.AddDays(5)
            });

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.False(Assert.IsType<bool>(ok.Value));
        }

        [Fact]
        public async Task CheckAvailability_ReturnsTrueWhenTheDatesAreFree()
        {
            await using var context = CreateContext();
            var room = await SeedRoomAsync(context);
            var start = DateTime.UtcNow.Date.AddDays(10);
            await SeedReservationAsync(context, room.Id, start, start.AddDays(3));
            var controller = CreateController(context);

            var result = await controller.CheckAvailability(new CheckAvailabilityDto
            {
                RoomId = room.Id,
                CheckIn = start.AddDays(5),
                CheckOut = start.AddDays(8)
            });

            var ok = Assert.IsType<OkObjectResult>(result.Result);
            Assert.True(Assert.IsType<bool>(ok.Value));
        }
    }
}
