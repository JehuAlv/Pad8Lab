namespace Pad8Lab.Core.Ops;

/// <summary>Recipes kept in the code but never offered or shown by the app.</summary>
public static class Tweaks
{
    public static readonly IReadOnlySet<string> Hidden = new HashSet<string> { "ble_interval" };

    /// <summary>The group shared by the Home ring recipes.</summary>
    public const string RingGroup = "ring";

    /// <summary>The Home ring level installed alongside a choice that needs its code.</summary>
    public const string RingBase = "ring_normal";

    /// <summary>The choices the setup offers, in the order the window shows them.</summary>
    public static readonly IReadOnlyList<Choice> Choices = new[]
    {
        new Choice("XInput + rumble", "Bluetooth Xbox mode; pair the controller again after installing.",
            new[] { "bt_xbox", "bt_rumble" }, NeedsRing: false, DefaultOn: true),
        new Choice("Finer stick movement", "Improves stick precision with smaller input steps.",
            new[] { "stick_precision" }, NeedsRing: true, DefaultOn: false),
        new Choice("Home ring brightness", "Cycle the Home ring brightness with the selected button combination.",
            Array.Empty<string>(), NeedsRing: false, DefaultOn: false,
            Options: new[]
            {
                new ChoiceOption("Select + D-pad Up", "ring_normal_select_up"),
                new ChoiceOption("Select + D-pad Down", "ring_normal_select_down"),
                new ChoiceOption("Select + D-pad Left", "ring_normal_select_left"),
                new ChoiceOption("Select + D-pad Right", "ring_normal_select_right"),
                new ChoiceOption("L4 + R4 (legacy)", "ring_normal_l4r4"),
            }),
    };

    /// <summary>The keys worth naming in the log, without the ones the app keeps quiet.</summary>
    public static IReadOnlyList<string> Shown(IEnumerable<string> keys) =>
        keys.Where(k => !Hidden.Contains(k)).ToList();
}

/// <summary>One tweak choice: the keys it installs and whether it needs the Home ring code.</summary>
public sealed record Choice(string Title, string Hint, IReadOnlyList<string> Keys, bool NeedsRing, bool DefaultOn,
    IReadOnlyList<ChoiceOption>? Options = null);

/// <summary>One selectable variant of a choice, such as the button combination for the ring brightness.</summary>
public sealed record ChoiceOption(string Title, string Key);
