using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;

namespace GamersCommunity.Core.Tests.Rabbit;

public class ConsumerParamParserTests
{
    [Fact]
    public void Parses_scalars()
    {
        Assert.Equal((short)12, ConsumerParamParser.ToShort("12"));
        Assert.Equal(12, ConsumerParamParser.ToInt("12"));
        Assert.Equal(12, ConsumerParamParser.ToInt((int?)12));
        Assert.Equal(5_000_000_000, ConsumerParamParser.ToLong("5000000000"));
    }

    [Fact]
    public void Refuses_invalid_scalars()
    {
        AssertCode("PARSE_SHORT", () => ConsumerParamParser.ToShort("70000"));
        AssertCode("PARSE_INT", () => ConsumerParamParser.ToInt("x"));
        AssertCode("PARSE_INT", () => ConsumerParamParser.ToInt((int?)null));
        AssertCode("PARSE_LONG", () => ConsumerParamParser.ToLong(""));
    }

    [Fact]
    public void Parses_objects_ignoring_case_and_unknown_members()
    {
        var sample = ConsumerParamParser.ToObject<Sample>("""{"name":"a","WHEN":"2026-01-02T03:04:05Z","extra":1}""");

        Assert.Equal("a", sample.Name);
        Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), sample.When);
        Assert.Equal("b", ConsumerParamParser.ToNullableObject<Sample>("""{"Name":"b"}""")?.Name);
        Assert.Null(ConsumerParamParser.ToNullableObject<Sample>("null"));
    }

    [Fact]
    public void Refuses_invalid_objects()
    {
        AssertCode("PARSE_OBJECT", () => ConsumerParamParser.ToObject<Sample>("{"));
        AssertCode("PARSE_NOT_NULL", () => ConsumerParamParser.ToObject<Sample>("null"));
        AssertCode("PARSE_NULLABLE_OBJECT", () => ConsumerParamParser.ToNullableObject<Sample>("["));
    }

    [Fact]
    public void Parses_lists()
    {
        Assert.Equal([1, 2], ConsumerParamParser.ToListObject<int>("[1,2]"));
        Assert.Empty(ConsumerParamParser.ToListObject<int>("[]", throwIfEmpty: false));
        Assert.Equal([1], ConsumerParamParser.ToNullableListObject<int>("[1]")!);
        Assert.Null(ConsumerParamParser.ToNullableListObject<int>("null"));
    }

    [Fact]
    public void Refuses_invalid_lists()
    {
        AssertCode("PARSE_LIST", () => ConsumerParamParser.ToListObject<int>("{}"));
        AssertCode("PARSE_NOT_NULL", () => ConsumerParamParser.ToListObject<int>("null"));
        AssertCode("PARSE_NOT_EMPTY_LIST", () => ConsumerParamParser.ToListObject<int>("[]"));
        AssertCode("PARSE_NULLABLE_LIST", () => ConsumerParamParser.ToNullableListObject<int>("{}"));
    }

    private static void AssertCode(string code, Func<object?> act) =>
        Assert.Equal(code, Assert.Throws<BadRequestException>(act).Code);

    private sealed class Sample
    {
        public string Name { get; set; } = "";

        public DateTime When { get; set; }
    }
}
