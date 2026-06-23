using PomomonAI.State;

namespace PomomonAI.Tests.State;

public class GuidMapperTests
{
    [Fact]
    public void GetOrAdd_EmptyGuid_ReturnsMinusOne()
    {
        var mapper = new GuidMapper();
        var result = mapper.GetOrAdd(Guid.Empty);
        Assert.Equal(-1, result);
    }

    [Fact]
    public void GetOrAdd_NewGuid_ReturnsSequentialIds()
    {
        var mapper = new GuidMapper();
        var guid1 = Guid.NewGuid();
        var guid2 = Guid.NewGuid();

        var id1 = mapper.GetOrAdd(guid1);
        var id2 = mapper.GetOrAdd(guid2);

        Assert.Equal(0, id1);
        Assert.Equal(1, id2);
    }

    [Fact]
    public void GetOrAdd_ExistingGuid_ReturnsSameId()
    {
        var mapper = new GuidMapper();
        var guid = Guid.NewGuid();

        var id1 = mapper.GetOrAdd(guid);
        var id2 = mapper.GetOrAdd(guid);

        Assert.Equal(0, id1);
        Assert.Equal(0, id2);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(99)]
    public void GetGuid_InvalidId_ReturnsEmptyGuid(short invalidId)
    {
        var mapper = new GuidMapper();
        var result = mapper.GetGuid(invalidId);
        Assert.Equal(Guid.Empty, result);
    }

    [Fact]
    public void GetGuid_ValidId_ReturnsOriginalGuid()
    {
        var mapper = new GuidMapper();
        var guid = Guid.NewGuid();
        var id = mapper.GetOrAdd(guid);

        var result = mapper.GetGuid(id);
        Assert.Equal(guid, result);
    }

    [Fact]
    public void Clear_RemovesAllMappings()
    {
        var mapper = new GuidMapper();
        var guid = Guid.NewGuid();
        mapper.GetOrAdd(guid);

        mapper.Clear();

        var idAfterClear = mapper.GetOrAdd(guid);

        Assert.Equal(0, idAfterClear);
        Assert.Equal(Guid.Empty, mapper.GetGuid(1));
    }
}
