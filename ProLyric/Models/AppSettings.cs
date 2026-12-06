using ProLyric.Services;

namespace ProLyric.Models;

public class AppSettings
{
    public string SongDbPath { get; set; } = string.Empty;
    public string DefaultTemplatePath { get; set; } = string.Empty;
    public string DefaultExportFolder { get; set; } = string.Empty;
    public SplitMode BulkPasteSplitMode { get; set; } = SplitMode.ByParagraph;
    public int BulkPasteLinesPerSlide { get; set; } = 4;
    public SongDbLanguageChoice SongDbLanguageChoice { get; set; } = SongDbLanguageChoice.Both;
    public SplitMode SongDbSplitMode { get; set; } = SplitMode.ByParagraph;
    public int SongDbLinesPerSlide { get; set; } = 4;
}
