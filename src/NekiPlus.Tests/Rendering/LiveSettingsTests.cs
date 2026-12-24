using NekiPlus.Runtime.Rendering.Client;
using Xunit;

namespace NekiPlus.Tests.Rendering;

public sealed class LiveSettingsTests
{
    private const string Switch = LiveSettings.PauseKey;
    private const string Name = LiveSettings.NameKey;

    private readonly LiveSettings live = new LiveSettings(new Dictionary<string, object>
    {
        [Switch] = new FakeSwitch(true),
        [Name] = new FakeText("{title}"),
    });

    [Fact]
    public void A_new_setting_has_its_usual_value()
    {
        Assert.True(live.IsUsual(Switch));
        Assert.True(live.IsUsual(Name));
    }

    [Fact]
    public void Flipping_a_switch_twice_brings_it_back()
    {
        live.Flip(Switch);
        Assert.False(live.Flag(Switch));
        Assert.False(live.IsUsual(Switch));

        live.Flip(Switch);
        Assert.True(live.Flag(Switch));
        Assert.True(live.IsUsual(Switch));
    }

    [Fact]
    public void Reset_brings_the_usual_values_back()
    {
        live.Flip(Switch);
        live.Set(Name, "my video");
        Assert.False(live.IsUsual(Name));

        live.Reset(Switch);
        live.Reset(Name);

        Assert.True(live.Flag(Switch));
        Assert.Equal("{title}", live.Text(Name));
    }

    /// <summary>Like neki's: one open field, the usual value.</summary>
    private sealed class FakeSwitch(bool usual)
    {
        public readonly bool Usual = usual;
        private bool now = usual;

        public void Turn(bool isOn) => now = isOn;

        public override string ToString() => now ? "1" : "0";
    }

    private sealed class FakeText(string usual)
    {
        public readonly string Usual = usual;
        private string now = usual;

        public void SetValue(string text) => now = text;

        public override string ToString() => now;
    }
}
