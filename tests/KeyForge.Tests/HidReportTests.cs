using KeyForge.Core.Models;

namespace KeyForge.Tests;

public class HidReportTests
{
    [Fact]
    public void RoundTrip_PreservesModifiersAndKeys()
    {
        var original = new HidReport
        {
            Modifiers = ModifierKey.LeftCtrl | ModifierKey.LeftShift,
        };
        original.Keys[0] = KeyCode.A;
        original.Keys[1] = KeyCode.B;

        var buffer = new byte[HidReport.ReportSize];
        original.ToBytes(buffer);
        var parsed = HidReport.FromBytes(buffer);

        Assert.Equal(original.Modifiers, parsed.Modifiers);
        Assert.Equal(original.Keys[0], parsed.Keys[0]);
        Assert.Equal(original.Keys[1], parsed.Keys[1]);
        Assert.Equal(KeyCode.None, parsed.Keys[2]);
    }

    [Fact]
    public void FromBytes_ThrowsOnShortBuffer()
    {
        Assert.Throws<ArgumentException>(() => HidReport.FromBytes(new byte[4]));
    }

    [Fact]
    public void Empty_IsAllZeroes()
    {
        var empty = HidReport.Empty;
        var buffer = new byte[HidReport.ReportSize];
        empty.ToBytes(buffer);

        Assert.All(buffer, b => Assert.Equal(0, b));
    }

    [Fact]
    public void Clone_IsIndependent()
    {
        var original = new HidReport { Modifiers = ModifierKey.LeftAlt };
        original.Keys[0] = KeyCode.Delete;

        var clone = original.Clone();
        clone.Modifiers = ModifierKey.None;
        clone.Keys[0]   = KeyCode.None;

        Assert.Equal(ModifierKey.LeftAlt, original.Modifiers);
        Assert.Equal(KeyCode.Delete, original.Keys[0]);
    }
}
