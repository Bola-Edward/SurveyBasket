using SurveyBasket.API.Abstractions;

namespace SurveyBasket.UnitTests.Abstractions;

public class PaginatedListTests
{
    [Theory]
    [InlineData(0, 1, 0, false, false)]
    [InlineData(10, 1, 1, false, false)]
    [InlineData(11, 1, 2, false, true)]
    [InlineData(21, 2, 3, true, true)]
    [InlineData(21, 3, 3, true, false)]
    public void Constructor_WithValidPaginationData_CalculatesPageInformation(
        int count,
        int pageNumber,
        int expectedTotalPages,
        bool expectedHasPreviousPage,
        bool expectedHasNextPage)
    {
        // Arrange
        const int pageSize = 10;
        var pageItems = new List<int>();

        // Act
        var result = new PaginatedList<int>(pageItems, pageNumber, count, pageSize);

        // Assert
        Assert.Equal(expectedTotalPages, result.TotalPages);
        Assert.Equal(expectedHasPreviousPage, result.HasPreviousPage);
        Assert.Equal(expectedHasNextPage, result.HasNextPage);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task CreateAsync_WithInvalidPageNumber_ThrowsArgumentOutOfRangeException(int pageNumber)
    {
        // Arrange
        var source = Array.Empty<int>().AsQueryable();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => PaginatedList<int>.CreateAsync(source, pageNumber, pageSize: 10));

        Assert.Equal("pageNumber", exception.ParamName);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(101)]
    public async Task CreateAsync_WithInvalidPageSize_ThrowsArgumentOutOfRangeException(int pageSize)
    {
        // Arrange
        var source = Array.Empty<int>().AsQueryable();

        // Act & Assert
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => PaginatedList<int>.CreateAsync(source, pageNumber: 1, pageSize: pageSize));

        Assert.Equal("pageSize", exception.ParamName);
    }
}
