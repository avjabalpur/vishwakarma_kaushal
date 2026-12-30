using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Application.Tests.Common;

public sealed class ListingTests
{
    [Theory]
    [InlineData(null, null, 1, 10)]
    [InlineData(3, 20, 3, 20)]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, 5000, 1, 50)]
    public void Pages_stay_within_the_limits(int? page, int? size, int expectedPage, int expectedSize) =>
        Assert.Equal(new PageRequest(expectedPage, expectedSize), new PaginationPolicy().Request(page, size));

    [Fact]
    public void A_huge_page_number_does_not_overflow() => Assert.True(new PaginationPolicy().Request(int.MaxValue, 50).Skip > 0);

    [Fact]
    public void Only_listed_fields_can_be_sorted()
    {
        Assert.Equal(new SortRequest("name", true), ListSorts.Users.Query(null, "NAME", "DESC").Sort);
        Assert.Equal(new SortRequest("name", false), ListSorts.Users.Query(null, "name", "sideways").Sort);
        Assert.Null(ListSorts.Users.Query(null, "name; DROP TABLE users", "asc").Sort);
    }

    [Fact]
    public void Search_text_is_trimmed_and_cut()
    {
        Assert.Equal("ramesh", ListSorts.Users.Query("  ramesh ", null, null).Search);
        Assert.Null(ListSorts.Users.Query("   ", null, null).Search);
        Assert.Equal(100, ListSorts.Users.Query(new string('a', 500), null, null).Search!.Length);
    }

    [Theory]
    [InlineData(" abc234 ", "ABC234")]
    [InlineData("ABC23", null)]
    [InlineData("ABC230", null)]    // 0 looks like O and is never used
    [InlineData(null, null)]
    public void Typed_codes_are_cleaned_up(string? typed, string? code) => Assert.Equal(code, ShortCodes.Normalize(typed));

    [Fact]
    public void New_codes_are_valid_codes() =>
        Assert.All(Enumerable.Range(0, 200).Select(_ => ShortCodes.New()), c => Assert.Equal(c, ShortCodes.Normalize(c)));

    [Fact]
    public void Customers_and_professionals_are_not_admins()
    {
        Assert.False(Permissions.IsAdministrative([Permissions.BookingCreate, Permissions.BookingFulfil]));
        Assert.True(Permissions.IsAdministrative([Permissions.BookingCreate, Permissions.UsersView]));
        Assert.Subset(Permissions.All.ToHashSet(), Permissions.Reserved.ToHashSet());
    }
}
