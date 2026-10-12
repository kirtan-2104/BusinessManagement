using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Xunit;

namespace BusinessManagement.UnitTests.SharedKernel;

public class PagedResultTests
{
    [Fact]
    public void PagedResult_WhenCalculated_ShouldHaveCorrectTotalPagesAndNavigation()
    {
        // Arrange
        var items = new[] { "item1", "item2" };
        var pagedResult = new PagedResult<string>(items, 55, page: 2, pageSize: 20);

        // Assert
        pagedResult.TotalPages.Should().Be(3);
        pagedResult.HasNextPage.Should().BeTrue();
        pagedResult.HasPreviousPage.Should().BeTrue();

        var meta = pagedResult.ToMeta();
        meta.Page.Should().Be(2);
        meta.PageSize.Should().Be(20);
        meta.TotalCount.Should().Be(55);
        meta.TotalPages.Should().Be(3);
        meta.HasNextPage.Should().BeTrue();
        meta.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public void PagedRequest_WhenValuesOutOfBounds_ShouldClampProperly()
    {
        // Act
        var request = new PagedRequest
        {
            Page = -5,
            PageSize = 500
        };

        // Assert
        request.Page.Should().Be(1);
        request.PageSize.Should().Be(100); // Clamped to MaxPageSize
    }
}
