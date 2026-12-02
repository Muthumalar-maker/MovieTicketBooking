using Xunit;

using MovieTicketBooking.DTOs.Movies;

namespace MovieTicketBooking.Tests.Services;

public class MovieServiceTests
{
    [Fact]
    public async Task GetAllAsync_ReturnsPagedMovieResponses()
    {
        var repository = new Mock<IMovieRepository>();
        repository
            .Setup(x => x.GetPagedAsync(1, 10, null))
            .ReturnsAsync((
                new List<Movie>
                {
                    new()
                    {
                        MovieId = 1,
                        Title = "Inception",
                        Description = "A dream thriller",
                        DurationMinutes = 148,
                        ReleaseDate = new DateTime(2010, 7, 16),
                        Language = "English",
                        Genre = "Sci-Fi"
                    }
                },
                1));

        var service = new MovieService(repository.Object);

        var result = await service.GetAllAsync(1, 10, null);

        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("Inception", result.Items[0].Title);
        repository.Verify(x => x.GetPagedAsync(1, 10, null), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_WhenPageNumberIsInvalid_ThrowsArgumentException()
    {
        var repository = new Mock<IMovieRepository>();
        var service = new MovieService(repository.Object);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.GetAllAsync(0, 10, null));

        Assert.Equal("Page number must be greater than zero.", exception.Message);
        repository.Verify(
            x => x.GetPagedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>()),
            Times.Never);
    }

    [Fact]
    public async Task CreateAsync_TrimsMovieTextAndCallsRepository()
    {
        var repository = new Mock<IMovieRepository>();
        repository
            .Setup(x => x.AddAsync(It.IsAny<Movie>()))
            .ReturnsAsync((Movie movie) =>
            {
                movie.MovieId = 5;
                return movie;
            });

        var service = new MovieService(repository.Object);
        var request = new CreateMovieRequest
        {
            Title = "  Interstellar  ",
            Description = "  Space travel  ",
            DurationMinutes = 169,
            ReleaseDate = new DateTime(2014, 11, 7),
            Language = "  English ",
            Genre = "  Sci-Fi "
        };

        var result = await service.CreateAsync(request);

        Assert.Equal(5, result.MovieId);
        Assert.Equal("Interstellar", result.Title);
        Assert.Equal("Space travel", result.Description);
        Assert.Equal("English", result.Language);
        Assert.Equal("Sci-Fi", result.Genre);
        repository.Verify(x => x.AddAsync(It.Is<Movie>(movie =>
            movie.Title == "Interstellar" &&
            movie.Description == "Space travel" &&
            movie.Language == "English" &&
            movie.Genre == "Sci-Fi")), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenMovieHasShows_ThrowsConflictException()
    {
        var repository = new Mock<IMovieRepository>();
        repository
            .Setup(x => x.GetByIdAsync(1))
            .ReturnsAsync(new Movie { MovieId = 1, Title = "Movie" });
        repository
            .Setup(x => x.HasShowsAsync(1))
            .ReturnsAsync(true);

        var service = new MovieService(repository.Object);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeleteAsync(1));

        Assert.Equal(
            "This movie cannot be deleted because shows are associated with it.",
            exception.Message);
        repository.Verify(x => x.DeleteAsync(It.IsAny<Movie>()), Times.Never);
    }
}
