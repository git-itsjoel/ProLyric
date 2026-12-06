namespace ProLyric.Models;

public record KeyboardShortcutItem(string Keys, string Description);

public record KeyboardShortcutCategory(string Title, IReadOnlyList<KeyboardShortcutItem> Items);

/// <summary>
/// Central catalog of keyboard shortcuts displayed in the shortcuts popup.
/// </summary>
public static class KeyboardShortcutCatalog
{
    public static IReadOnlyList<KeyboardShortcutCategory> Categories { get; } =
    [
        new KeyboardShortcutCategory("FILE & IMPORT",
        [
            new("Ctrl + N", "New presentation"),
            new("Ctrl + S", "Save to local library"),
            new("Ctrl + E", "Export .pro presentation"),
            new("Ctrl + O", "Open song library"),
            new("Ctrl + D", "Open SongDB"),
            new("Ctrl + B", "Open Bulk Paste")
        ]),
        new KeyboardShortcutCategory("SLIDES & EDITING",
        [
            new("Ctrl + M / Ctrl + +", "Add new slide"),
            new("Ctrl + Enter", "Split slide at cursor"),
            new("Ctrl + Click", "Split slide at clicked position"),
            new("Ctrl + Backspace", "Merge into previous slide (first line)"),
            new("Alt + ↑ / ↓", "Move slide up or down")
        ]),
        new KeyboardShortcutCategory("TRANSLITERATION & HELP",
        [
            new("Ctrl + T", "Transliterate current slide"),
            new("Ctrl + Shift + T", "Transliterate all slides"),
            new("F1", "Toggle keyboard shortcuts"),
            new("Esc", "Close open popup")
        ])
    ];
}
