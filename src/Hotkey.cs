using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The key that opens the console. The game binds actions to most keys, so a press that
// opens the console must also be taken away from whatever the game would do with it.
internal static class Hotkey
{
    internal const KeyCode Default = KeyCode.O;

    private static readonly KeyCode[] Choices = Enumerable.Range((int)KeyCode.A, 26)
        .Concat(Enumerable.Range((int)KeyCode.F1, 12)).Concat(Enumerable.Range((int)KeyCode.Alpha0, 10)).Select(code => (KeyCode)code)
        .Concat(new[] { KeyCode.BackQuote, KeyCode.Minus, KeyCode.Equals, KeyCode.LeftBracket, KeyCode.RightBracket, KeyCode.Backslash,
            KeyCode.Semicolon, KeyCode.Quote, KeyCode.Comma, KeyCode.Period, KeyCode.Slash, KeyCode.Insert, KeyCode.Home, KeyCode.End,
            KeyCode.PageUp, KeyCode.PageDown }).ToArray();

    internal static KeyCode Key { get; private set; } = Default;

    internal static string Label => Name(Key);

    internal static void Use(string saved) =>
        Key = Enum.TryParse(saved, out KeyCode key) && Choices.Contains(key) ? key : Default;

    internal static string Name(KeyCode key) => key switch
    {
        >= KeyCode.Alpha0 and <= KeyCode.Alpha9 => ((int)key - (int)KeyCode.Alpha0).ToString(),
        KeyCode.BackQuote => "`", KeyCode.Minus => "-", KeyCode.Equals => "=", KeyCode.LeftBracket => "[", KeyCode.RightBracket => "]",
        KeyCode.Backslash => "\\", KeyCode.Semicolon => ";", KeyCode.Quote => "'", KeyCode.Comma => ",", KeyCode.Period => ".", KeyCode.Slash => "/",
        _ => key.ToString()
    };

    internal static bool TryReadPress(out KeyCode pressed)
    {
        foreach (var key in Choices)
            if (Input.GetKeyDown(key)) { pressed = key; return true; }
        pressed = KeyCode.None;
        return false;
    }

    // One button event can stand for several actions; it is ours if the key alone triggers any of them.
    internal static bool Raised(KButtonEvent input) =>
        (input.Type == InputEventType.KeyDown ? Input.GetKeyDown(Key) : Input.GetKeyUp(Key)) &&
        Bindings(Key).Any(binding => input.IsAction(binding.mAction));

    internal static string[] GameUses(KeyCode key) => Bindings(key)
        .Select(binding => Strings.TryGet(new StringKey("STRINGS.INPUT_BINDINGS." + binding.mGroup?.ToUpperInvariant() + "." +
            binding.mAction.ToString().ToUpperInvariant()), out var name) ? STRINGS.UI.StripLinkFormatting(name.String) : null)
        .Where(name => !string.IsNullOrEmpty(name)).Distinct().ToArray();

    private static IEnumerable<BindingEntry> Bindings(KeyCode key) =>
        GameInputMapping.KeyBindings.Where(binding => binding.mKeyCode == (KKeyCode)key && binding.mModifier == Modifier.None);
}
