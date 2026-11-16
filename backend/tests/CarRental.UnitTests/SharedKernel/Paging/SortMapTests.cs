using CarRental.Api.SharedKernel.Paging;

namespace CarRental.UnitTests.SharedKernel.Paging;

public class SortMapTests
{
    private static readonly Item[] Items =
    [
        new(1, "Corolla", 150m),
        new(2, "Astra", 200m),
        new(3, "Yaris", 150m),
        new(4, "Astra", 120m),
    ];

    private static readonly SortMap<Item> Map = new SortMap<Item>(item => item.Id)
        .Add("name", item => item.Name)
        .Add("dailyRate", item => item.DailyRate);

    [Fact]
    public void Apply_WithoutSort_OrdersByTieBreaker()
    {
        Assert.Equal([1, 2, 3, 4], Ids(Map, null));
    }

    [Fact]
    public void Apply_WithoutSort_UsesDefaultSort()
    {
        var map = new SortMap<Item>(item => item.Id).Add("dailyRate", item => item.DailyRate).Default("-dailyRate");

        Assert.Equal([2, 1, 3, 4], Ids(map, "  "));
    }

    [Fact]
    public void Apply_SortsAscendingAndDescending_ThenByTieBreaker()
    {
        Assert.Equal([2, 4, 1, 3], Ids(Map, "name"));
        Assert.Equal([2, 1, 3, 4], Ids(Map, "-dailyRate"));
    }

    [Fact]
    public void Apply_WithSeveralFields_SortsByEachInOrder()
    {
        Assert.Equal([2, 4, 1, 3], Ids(Map, "name,-dailyRate"));
        Assert.Equal([4, 2, 1, 3], Ids(Map, "name,dailyRate"));
    }

    [Fact]
    public void Apply_IgnoresCaseAndWhitespaceOfFieldNames()
    {
        Assert.Equal([2, 1, 3, 4], Ids(Map, " -DailyRate "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("name")]
    [InlineData("-dailyRate, name")]
    public void IsValid_ForEmptyOrKnownFields_ReturnsTrue(string? sort)
    {
        Assert.True(Map.IsValid(sort));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("name,name")]
    [InlineData("name,-NAME")]
    [InlineData("name,")]
    [InlineData("-")]
    [InlineData("--name")]
    public void InvalidSort_IsRejectedByIsValidAndApply(string sort)
    {
        Assert.False(Map.IsValid(sort));
        Assert.Throws<ArgumentException>(() => Map.Apply(Items.AsQueryable(), sort));
    }

    [Fact]
    public void Fields_ListsAllowedFields()
    {
        Assert.Equal(["name", "dailyRate"], Map.Fields);
    }

    [Fact]
    public void Add_DuplicateField_Throws()
    {
        Assert.Throws<ArgumentException>(() => new SortMap<Item>(item => item.Id)
            .Add("name", item => item.Name)
            .Add("Name", item => item.Name));
    }

    [Fact]
    public void Default_WithUnknownField_Throws()
    {
        Assert.Throws<ArgumentException>(() => new SortMap<Item>(item => item.Id).Default("name"));
    }

    private static long[] Ids(SortMap<Item> map, string? sort) =>
        map.Apply(Items.AsQueryable(), sort).Select(item => item.Id).ToArray();

    internal sealed record Item(long Id, string Name, decimal DailyRate);
}
