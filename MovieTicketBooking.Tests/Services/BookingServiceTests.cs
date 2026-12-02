
using MovieTicketBooking.DTOs.Bookings;
using Xunit;

namespace MovieTicketBooking.Tests.Services;

public class BookingServiceTests
{
    [Fact]
    public async Task CreateAsync_WithDuplicateSeatIds_ThrowsArgumentException()
    {
        var repository = new Mock<IBookingRepository>();
        var service = new BookingService(repository.Object);

        var request = new CreateBookingRequest
        {
            ShowId = 1,
            CustomerPhone = "9876543210",
            SeatIds = new List<int> { 4, 4 }
        };

        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CreateAsync(
                request,
                10,
                "Customer",
                "customer@example.com"));

        Assert.Equal("Duplicate seat IDs are not allowed.", exception.Message);

        repository.Verify(
            x => x.GetShowByIdAsync(It.IsAny<int>()),
            Times.Never);

        repository.Verify(
            x => x.CreateWithSeatsAsync(
                It.IsAny<Booking>(),
                It.IsAny<List<int>>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithFutureShow_CreatesConfirmedBooking()
    {
        var repository = new Mock<IBookingRepository>();

        repository
            .Setup(x => x.GetShowByIdAsync(7))
            .ReturnsAsync(new Show
            {
                ShowId = 7,
                StartTime = DateTime.Now.AddHours(2),
                TicketPrice = 250m
            });

        repository
            .Setup(x => x.CreateWithSeatsAsync(
                It.IsAny<Booking>(),
                It.IsAny<List<int>>()))
            .ReturnsAsync((Booking booking, List<int> _) =>
            {
                booking.BookingId = 12;
                return booking;
            });

        var service = new BookingService(repository.Object);

        var request = new CreateBookingRequest
        {
            ShowId = 7,
            CustomerPhone = " 9876543210 ",
            SeatIds = new List<int> { 1, 2 }
        };

        var result = await service.CreateAsync(
            request,
            10,
            "  Customer Name ",
            " customer@example.com ");

        Assert.Equal(12, result.BookingId);
        Assert.Equal("Confirmed", result.Status);
        Assert.Equal("Customer Name", result.CustomerName);
        Assert.Equal("customer@example.com", result.CustomerEmail);
        Assert.Equal("9876543210", result.CustomerPhone);

        repository.Verify(
            x => x.CreateWithSeatsAsync(
                It.Is<Booking>(booking =>
                    booking.UserId == 10 &&
                    booking.ShowId == 7 &&
                    booking.Status == "Confirmed"),
                It.Is<List<int>>(seatIds =>
                    seatIds.SequenceEqual(new[] { 1, 2 }))),
            Times.Once);
    }

    [Fact]
    public async Task CancelAsync_WhenBookingIsConfirmed_ReturnsCancelledBooking()
    {
        var repository = new Mock<IBookingRepository>();

        var booking = new Booking
        {
            BookingId = 20,
            BookingReference = "MOVREFERENCE",
            ShowId = 7,
            CustomerName = "Customer",
            CustomerEmail = "customer@example.com",
            CustomerPhone = "9876543210",
            BookingDate = DateTime.UtcNow,
            Status = "Confirmed",
            TotalAmount = 500m,
            BookingSeats = new List<BookingSeat>()
        };

        var cancelledBooking = new Booking
        {
            BookingId = 20,
            BookingReference = "MOVREFERENCE",
            ShowId = 7,
            CustomerName = "Customer",
            CustomerEmail = "customer@example.com",
            CustomerPhone = "9876543210",
            BookingDate = booking.BookingDate,
            Status = "Cancelled",
            TotalAmount = 500m,
            BookingSeats = new List<BookingSeat>()
        };

        repository
            .Setup(x => x.GetByIdAsync(20, 10))
            .Returns(Task.FromResult<Booking?>(booking));

        repository
            .Setup(x => x.CancelWithSeatsAsync(20, 10))
            .Returns(Task.FromResult<Booking?>(cancelledBooking));

        var service = new BookingService(repository.Object);

        var result = await service.CancelAsync(20, 10);

        Assert.NotNull(result);
        Assert.Equal("Cancelled", result.Status);

        repository.Verify(
            x => x.GetByIdAsync(20, 10),
            Times.Once);

        repository.Verify(
            x => x.CancelWithSeatsAsync(20, 10),
            Times.Once);
    }
}
