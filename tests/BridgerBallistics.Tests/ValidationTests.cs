using System.Text;
using BridgerBallistics.Validation;
using Xunit;

namespace BridgerBallistics.Tests;

public class ValidationTests
{
    [Fact]
    public void ValidProfilePasses()
    {
        var result = ProfileValidator.Validate(TestSupport.SampleProfile());
        Assert.True(result.IsValid);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void IntervalCountMismatchIsWarningNotError()
    {
        var sample = TestSupport.SampleProfile();
        var p = sample with { RangeSettings = sample.RangeSettings with { IntervalCount = 99 } };
        var result = ProfileValidator.Validate(p);
        Assert.True(result.IsValid); // still valid
        Assert.Contains(result.Warnings, w => w.Field == "range_settings.interval_count");
    }

    [Fact]
    public void RawJsonMissingRequiredFieldIsRejected()
    {
        var json = Encoding.UTF8.GetBytes("""{"units":{},"range_settings":{},"ballistic_table":[]}""");
        var result = ProfileValidator.Validate(json);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Field == "chart_id");
    }

    [Fact]
    public void RawJsonNonNumericFieldIsRejected()
    {
        var json = Encoding.UTF8.GetBytes(
            """{"chart_id":"x","units":{"range":"yards"},"range_settings":{"interval_count":"oops"},"ballistic_table":[{"range_yards":100,"Comeup_distance":0,"comeup_angle":0}]}""");
        var result = ProfileValidator.Validate(json);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Field == "range_settings.interval_count");
    }

    [Fact]
    public void BooleanIsNotAcceptedAsNumeric()
    {
        var json = Encoding.UTF8.GetBytes(
            """{"chart_id":"x","units":{},"range_settings":{"start_length":true},"ballistic_table":[]}""");
        var result = ProfileValidator.Validate(json);
        Assert.Contains(result.Errors, e => e.Field == "range_settings.start_length");
    }

    [Fact]
    public void NotJsonIsRejected()
    {
        var result = ProfileValidator.Validate(Encoding.UTF8.GetBytes("not json at all"));
        Assert.False(result.IsValid);
        Assert.Single(result.Errors);
    }
}
