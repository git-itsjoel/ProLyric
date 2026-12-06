using Pro.SerializationInterop.RVProtoData;

namespace ProLyric.Models;

public record SongSectionOption(
    string Name,
    string Category,
    string ColorHex,
    float Red,
    float Green,
    float Blue
);

public record SongSectionCategory(
    string Title,
    IReadOnlyList<SongSectionOption> Items
);

/// <summary>
/// Standard ProPresenter 7+ song section (Group) definitions and colors.
/// </summary>
public static class SongSectionCatalog
{
    private const string DefaultColorHex = "#71717A";
    private const float DefaultR = 0.443f;
    private const float DefaultG = 0.443f;
    private const float DefaultB = 0.478f;

    public static IReadOnlyList<SongSectionCategory> Categories { get; } =
    [
        new SongSectionCategory("Verse",
        [
            Create("Verse",      "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
            Create("Verse 1",    "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
            Create("Verse 2",    "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
            Create("Verse 3",    "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
            Create("Verse 4",    "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
            Create("Verse 5",    "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
            Create("Verse 6",    "Verse", "#3B82F6", 0.231f, 0.510f, 0.965f),
        ]),
        new SongSectionCategory("Chorus",
        [
            Create("Chorus",     "Chorus", "#EF4444", 0.937f, 0.267f, 0.267f),
            Create("Chorus 1",   "Chorus", "#EF4444", 0.937f, 0.267f, 0.267f),
            Create("Chorus 2",   "Chorus", "#EF4444", 0.937f, 0.267f, 0.267f),
            Create("Chorus 3",   "Chorus", "#EF4444", 0.937f, 0.267f, 0.267f),
            Create("Chorus 4",   "Chorus", "#EF4444", 0.937f, 0.267f, 0.267f),
            Create("Chorus 5",   "Chorus", "#EF4444", 0.937f, 0.267f, 0.267f),
        ]),
        new SongSectionCategory("Pre-Chorus",
        [
            Create("Pre-Chorus",   "Pre-Chorus", "#06B6D4", 0.024f, 0.714f, 0.831f),
            Create("Pre-Chorus 1", "Pre-Chorus", "#06B6D4", 0.024f, 0.714f, 0.831f),
            Create("Pre-Chorus 2", "Pre-Chorus", "#06B6D4", 0.024f, 0.714f, 0.831f),
        ]),
        new SongSectionCategory("Bridge",
        [
            Create("Bridge",     "Bridge", "#A855F7", 0.659f, 0.333f, 0.969f),
            Create("Bridge 1",   "Bridge", "#A855F7", 0.659f, 0.333f, 0.969f),
            Create("Bridge 2",   "Bridge", "#A855F7", 0.659f, 0.333f, 0.969f),
            Create("Bridge 3",   "Bridge", "#A855F7", 0.659f, 0.333f, 0.969f),
            Create("Bridge 4",   "Bridge", "#A855F7", 0.659f, 0.333f, 0.969f),
        ]),
        new SongSectionCategory("Intro & Outro",
        [
            Create("Intro",        "Intro & Outro", "#22C55E", 0.133f, 0.773f, 0.369f),
            Create("Outro",        "Intro & Outro", "#F97316", 0.976f, 0.451f, 0.086f),
            Create("Ending",       "Intro & Outro", "#F97316", 0.976f, 0.451f, 0.086f),
            Create("Tag",          "Intro & Outro", "#EAB308", 0.918f, 0.702f, 0.031f),
            Create("Refrain",      "Intro & Outro", "#EAB308", 0.918f, 0.702f, 0.031f),
            Create("Hook",         "Intro & Outro", "#EAB308", 0.918f, 0.702f, 0.031f),
            Create("Coda",         "Intro & Outro", "#EAB308", 0.918f, 0.702f, 0.031f),
        ]),
        new SongSectionCategory("Breaks & Slides",
        [
            Create("Interlude",    "Breaks & Slides", "#6366F1", 0.388f, 0.400f, 0.945f),
            Create("Instrumental", "Breaks & Slides", "#6366F1", 0.388f, 0.400f, 0.945f),
            Create("Vamp",         "Breaks & Slides", "#6366F1", 0.388f, 0.400f, 0.945f),
            Create("Turnaround",   "Breaks & Slides", "#6366F1", 0.388f, 0.400f, 0.945f),
            Create("Title",        "Breaks & Slides", "#94A3B8", 0.580f, 0.639f, 0.722f),
            Create("Blank",        "Breaks & Slides", "#52525B", 0.322f, 0.322f, 0.357f),
        ])
    ];

    public static IReadOnlyList<SongSectionOption> AllSections { get; } =
        Categories.SelectMany(c => c.Items).ToList();

    private static SongSectionOption Create(string name, string category, string hex, float r, float g, float b) =>
        new(name, category, hex, r, g, b);

    public static SongSectionOption? FindOption(string? groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
            return null;

        string trimmed = groupName.Trim();

        var exact = AllSections.FirstOrDefault(s =>
            string.Equals(s.Name, trimmed, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
            return exact;

        // Prefix fallback for numbered variants like "Verse 7", "Chorus 6", "Bridge 5"
        if (trimmed.StartsWith("Pre-Chorus", StringComparison.OrdinalIgnoreCase))
            return AllSections.First(s => s.Name == "Pre-Chorus");
        if (trimmed.StartsWith("Verse", StringComparison.OrdinalIgnoreCase))
            return AllSections.First(s => s.Name == "Verse");
        if (trimmed.StartsWith("Chorus", StringComparison.OrdinalIgnoreCase))
            return AllSections.First(s => s.Name == "Chorus");
        if (trimmed.StartsWith("Bridge", StringComparison.OrdinalIgnoreCase))
            return AllSections.First(s => s.Name == "Bridge");

        return null;
    }

    public static string GetColorHex(string? groupName) =>
        FindOption(groupName)?.ColorHex ?? DefaultColorHex;

    public static Color GetProColor(string? groupName)
    {
        var option = FindOption(groupName);
        return option is not null
            ? new Color { Red = option.Red, Green = option.Green, Blue = option.Blue, Alpha = 1.0f }
            : new Color { Red = DefaultR, Green = DefaultG, Blue = DefaultB, Alpha = 1.0f };
    }
}
