namespace Pad8Lab.Core.Ops;

/// <summary>Recipes kept in the code but never offered or shown by the app.</summary>
public static class Tweaks
{
    public static readonly IReadOnlySet<string> Hidden = new HashSet<string> { "ble_interval" };

    /// <summary>The Home ring level installed alongside a choice that needs its code.</summary>
    public const string RingBase = "ring_normal";

    /// <summary>The choices the setup offers, in the order the window shows them.</summary>
    public static readonly IReadOnlyList<Choice> Choices = new[]
    {
        new Choice("XInput + rumble", "Bluetooth Xbox mode; pair the controller again after installing.",
            new[] { "bt_xbox", "bt_rumble" }, NeedsRing: false, DefaultOn: true),
        new Choice("Finer stick movement", "Improves stick precision with smaller input steps.",
            new[] { "stick_precision" }, NeedsRing: true, DefaultOn: false),
    };

    /// <summary>The keys worth naming in the log, without the ones the app keeps quiet.</summary>
    public static IReadOnlyList<string> Shown(IEnumerable<string> keys) =>
        keys.Where(k => !Hidden.Contains(k)).ToList();
}

/// <summary>One tweak choice: the keys it installs and whether it needs the Home ring code.</summary>
public sealed record Choice(string Title, string Hint, IReadOnlyList<string> Keys, bool NeedsRing, bool DefaultOn);
