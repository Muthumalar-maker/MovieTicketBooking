using Xunit;

using MovieTicketBooking.DTOs.Theatres;

namespace MovieTicketBooking.Tests.Services;

public class TheatreServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsTheatreFieldsAndReturnsResponse()
    {
        var repository = new Mock<ITheatreRepository>();
        repository
            .Setup(x => x.AddAsync(It.IsAny<Theatre>()))
            .ReturnsAsync((Theatre theatre) =>
            {
                theatre.TheatreId = 3;
                return theatre;
            });

        var service = new TheatreService(repository.Object);
        var request = new CreateTheatreRequest
        {
            Name = "  Central Theatre ",
            Location = "  Downtown "
        };

        var result = await service.CreateAsync(request);

        Assert.Equal(3, result.TheatreId);
        Assert.Equal("Central Theatre", result.Name);
        Assert.Equal("Downtown", result.Location);
        repository.Verify(x => x.AddAsync(It.Is<Theatre>(theatre =>
            theatre.Name == "Central Theatre" &&
            theatre.Location == "Downtown")), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenIdIsInvalid_ThrowsArgumentException()
    {
        var repository = new Mock<ITheatreRepository>();
        var service = new TheatreService(repository.Object);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetByIdAsync(0));

        Assert.Equal("Invalid theatre ID.", exception.Message);
        repository.Verify(x => x.GetByIdAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenTheatreHasScreens_ThrowsConflictException()
    {
        var repository = new Mock<ITheatreRepository>();
        repository
            .Setup(x => x.GetByIdAsync(2))
            .ReturnsAsync(new Theatre { TheatreId = 2, Name = "Theatre" });
        repository
            .Setup(x => x.HasScreensAsync(2))
            .ReturnsAsync(true);

        var service = new TheatreService(repository.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeleteAsync(2));

        Assert.Equal(
            "Cannot delete theatre because screens are associated with it.",
            exception.Message);
        repository.Verify(x => x.DeleteAsync(It.IsAny<Theatre>()), Times.Never);
    }
}
