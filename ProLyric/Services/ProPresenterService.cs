using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Google.Protobuf;
using Pro.SerializationInterop.RVProtoData;
using ProLyric.Models;
using ProAction = Pro.SerializationInterop.RVProtoData.Action;
using ProVersion = Pro.SerializationInterop.RVProtoData.Version;

namespace ProLyric.Services;

public record TemplateValidationResult(
    bool IsValid,
    string? ErrorMessage,
    bool HasLang1 = false,
    bool HasLang2 = false
);

/// <summary>
/// Validates ProPresenter 7+ (.pro) templates and generates complete presentations
/// by cloning template slide cues, updating RTF text elements, and grouping slides.
/// </summary>
public class ProPresenterService
{
    private const string Lang1Name = "Lang1";
    private const string Lang2Name = "Lang2";

    /// <summary>
    /// Creates default application info metadata for ProPresenter 7+.
    /// </summary>
    public static ApplicationInfo CreateDefaultApplicationInfo()
    {
        return new ApplicationInfo
        {
            Platform = ApplicationInfo.Types.Platform.Windows,
            PlatformVersion = new ProVersion
            {
                MajorVersion = 10,
                MinorVersion = 0,
                PatchVersion = 0,
                Build = "0"
            },
            Application = ApplicationInfo.Types.Application.Propresenter,
            ApplicationVersion = new ProVersion
            {
                MajorVersion = 7,
                MinorVersion = 16,
                PatchVersion = 0,
                Build = "0"
            }
        };
    }

    /// <summary>
    /// Creates a rectangular Graphics.Path for element geometry.
    /// </summary>
    public static Graphics.Types.Path CreateRectangularPath(double width, double height)
    {
        var path = new Graphics.Types.Path
        {
            Closed = true,
            Shape = new Graphics.Types.Path.Types.Shape
            {
                Type = Graphics.Types.Path.Types.Shape.Types.Type.Rectangle
            }
        };

        path.Points.Add(new Graphics.Types.Path.Types.BezierPoint
        {
            Point = new Graphics.Types.Point { X = 0, Y = 0 }
        });
        path.Points.Add(new Graphics.Types.Path.Types.BezierPoint
        {
            Point = new Graphics.Types.Point { X = width, Y = 0 }
        });
        path.Points.Add(new Graphics.Types.Path.Types.BezierPoint
        {
            Point = new Graphics.Types.Point { X = width, Y = height }
        });
        path.Points.Add(new Graphics.Types.Path.Types.BezierPoint
        {
            Point = new Graphics.Types.Point { X = 0, Y = height }
        });

        return path;
    }

    /// <summary>
    /// Creates default typography and paragraph styling attributes for a text element.
    /// </summary>
    public static Graphics.Types.Text.Types.Attributes CreateDefaultTextAttributes(double fontSize = 54.0)
    {
        return new Graphics.Types.Text.Types.Attributes
        {
            Font = new Font
            {
                Name = "Arial",
                Size = fontSize,
                Family = "Arial"
            },
            TextSolidFill = new Color { Red = 1.0f, Green = 1.0f, Blue = 1.0f, Alpha = 1.0f },
            ParagraphStyle = new Graphics.Types.Text.Types.Attributes.Types.Paragraph
            {
                Alignment = Graphics.Types.Text.Types.Attributes.Types.Alignment.Center
            }
        };
    }

    /// <summary>
    /// Ensures that all required geometry and styling sub-messages are non-null
    /// so ProPresenter does not throw NullReferenceException during deserialization.
    /// Preserves existing template values when present.
    /// </summary>
    public static void EnsureElementRequiredFields(Graphics.Types.Element element, Graphics.Types.Size slideSize)
    {
        if (element.Bounds is null)
        {
            element.Bounds = new Graphics.Types.Rect
            {
                Origin = new Graphics.Types.Point { X = 100, Y = 100 },
                Size = new Graphics.Types.Size
                {
                    Width = Math.Max(100, slideSize.Width - 200),
                    Height = Math.Max(100, slideSize.Height - 200)
                }
            };
        }
        else
        {
            element.Bounds.Origin ??= new Graphics.Types.Point { X = 0, Y = 0 };
            element.Bounds.Size ??= new Graphics.Types.Size
            {
                Width = Math.Max(100, slideSize.Width - 200),
                Height = Math.Max(100, slideSize.Height - 200)
            };
        }

        double elemWidth = element.Bounds.Size?.Width ?? 1720;
        double elemHeight = element.Bounds.Size?.Height ?? 880;

        if (element.Path is null)
        {
            element.Path = CreateRectangularPath(elemWidth, elemHeight);
        }
        else if (element.Path.Shape is null)
        {
            element.Path.Shape = new Graphics.Types.Path.Types.Shape
            {
                Type = Graphics.Types.Path.Types.Shape.Types.Type.Rectangle
            };
        }

        element.Fill ??= new Graphics.Types.Fill { Enable = false };
        element.Stroke ??= new Graphics.Types.Stroke { Enable = false };
        element.Shadow ??= new Graphics.Types.Shadow { Enable = false };

        if (element.Text is not null)
        {
            element.Text.Attributes ??= CreateDefaultTextAttributes();

            if (element.Text.Attributes.Font is null)
            {
                element.Text.Attributes.Font = new Font
                {
                    Name = "Arial",
                    Size = 54.0,
                    Family = "Arial"
                };
            }

            if (element.Text.Attributes.ParagraphStyle is null)
            {
                element.Text.Attributes.ParagraphStyle = new Graphics.Types.Text.Types.Attributes.Types.Paragraph
                {
                    Alignment = Graphics.Types.Text.Types.Attributes.Types.Alignment.Center
                };
            }

            if (element.Text.Attributes.FillCase == Graphics.Types.Text.Types.Attributes.FillOneofCase.None)
            {
                element.Text.Attributes.TextSolidFill = new Color { Red = 1.0f, Green = 1.0f, Blue = 1.0f, Alpha = 1.0f };
            }
        }
    }

    /// <summary>
    /// Creates a complete internal default ProPresenter 7+ presentation template.
    /// Provides Lang1 for Single mode, and both Lang1 and Lang2 for Dual mode.
    /// Built into the internal structure of ProLyric so external template files are not required.
    /// Explicitly initializes application_info, slide_size, bounds, rectangular path, and text.attributes.
    /// </summary>
    public static Presentation CreateInternalTemplate(LanguageMode mode)
    {
        bool isDual = mode == LanguageMode.Dual;
        var presentation = new Presentation
        {
            Name = "Default Template",
            Uuid = new UUID { String = Guid.NewGuid().ToString() },
            ApplicationInfo = CreateDefaultApplicationInfo()
        };

        var cue = new Cue
        {
            Name = "Slide 1",
            Uuid = new UUID { String = Guid.NewGuid().ToString() },
            IsEnabled = true
        };

        var baseSlide = new Slide
        {
            Uuid = new UUID { String = Guid.NewGuid().ToString() },
            Size = new Graphics.Types.Size { Width = 1920, Height = 1080 }
        };

        var action = new ProAction
        {
            Uuid = new UUID { String = Guid.NewGuid().ToString() },
            Type = ProAction.Types.ActionType.PresentationSlide,
            Slide = new ProAction.Types.SlideType
            {
                Presentation = new PresentationSlide
                {
                    BaseSlide = baseSlide
                }
            }
        };

        // Standard ProPresenter 7+ RTF template: centered white text with uniform formatting
        string baseRtf = @"{\rtf1\ansi\ansicpg1252\deff0\nouicompat{\fonttbl{\f0\fnil\fcharset0 Arial;}}{\colortbl ;\red255\green255\blue255;}\viewkind4\uc1\pard\qc\cf1\f0\fs54 Sample\par}";

        // Lang1 element
        double l1Width = 1720;
        double l1Height = isDual ? 420 : 880;
        double l1X = 100;
        double l1Y = 100;

        var el1 = new Slide.Types.Element
        {
            Element_ = new Graphics.Types.Element
            {
                Uuid = new UUID { String = Guid.NewGuid().ToString() },
                Name = Lang1Name,
                Opacity = 1.0,
                Bounds = new Graphics.Types.Rect
                {
                    Origin = new Graphics.Types.Point { X = l1X, Y = l1Y },
                    Size = new Graphics.Types.Size { Width = l1Width, Height = l1Height }
                },
                Path = CreateRectangularPath(l1Width, l1Height),
                Fill = new Graphics.Types.Fill { Enable = false },
                Stroke = new Graphics.Types.Stroke { Enable = false },
                Shadow = new Graphics.Types.Shadow { Enable = false },
                Text = new Graphics.Types.Text
                {
                    RtfData = ByteString.CopyFromUtf8(baseRtf),
                    VerticalAlignment = Graphics.Types.Text.Types.VerticalAlignment.Middle,
                    Attributes = CreateDefaultTextAttributes(54.0)
                }
            }
        };
        baseSlide.Elements.Add(el1);
        baseSlide.ElementBuildOrder.Add(el1.Element_.Uuid);

        // Lang2 element
        if (isDual)
        {
            double l2Width = 1720;
            double l2Height = 420;
            double l2X = 100;
            double l2Y = 560;

            var el2 = new Slide.Types.Element
            {
                Element_ = new Graphics.Types.Element
                {
                    Uuid = new UUID { String = Guid.NewGuid().ToString() },
                    Name = Lang2Name,
                    Opacity = 1.0,
                    Bounds = new Graphics.Types.Rect
                    {
                        Origin = new Graphics.Types.Point { X = l2X, Y = l2Y },
                        Size = new Graphics.Types.Size { Width = l2Width, Height = l2Height }
                    },
                    Path = CreateRectangularPath(l2Width, l2Height),
                    Fill = new Graphics.Types.Fill { Enable = false },
                    Stroke = new Graphics.Types.Stroke { Enable = false },
                    Shadow = new Graphics.Types.Shadow { Enable = false },
                    Text = new Graphics.Types.Text
                    {
                        RtfData = ByteString.CopyFromUtf8(baseRtf),
                        VerticalAlignment = Graphics.Types.Text.Types.VerticalAlignment.Middle,
                        Attributes = CreateDefaultTextAttributes(54.0)
                    }
                }
            };
            baseSlide.Elements.Add(el2);
            baseSlide.ElementBuildOrder.Add(el2.Element_.Uuid);
        }

        cue.Actions.Add(action);
        presentation.Cues.Add(cue);
        return presentation;
    }

    /// <summary>
    /// Validates whether the given template file exists and has the required
    /// text elements (Lang1 for Single mode, Lang1 + Lang2 for Dual mode).
    /// If templatePath is empty or null, validates against the internal built-in template.
    /// </summary>
    public TemplateValidationResult ValidateTemplate(string? templatePath, LanguageMode mode)
    {
        if (string.IsNullOrWhiteSpace(templatePath))
        {
            // Internal default template is built-in and always valid
            return new TemplateValidationResult(true, null, HasLang1: true, HasLang2: true);
        }

        if (!File.Exists(templatePath))
            return new TemplateValidationResult(false, $"Template file does not exist: {templatePath}");

        Presentation presentation;
        try
        {
            using var stream = File.OpenRead(templatePath);
            presentation = Presentation.Parser.ParseFrom(stream);
        }
        catch (Exception ex)
        {
            return new TemplateValidationResult(false, $"Failed to parse ProPresenter template: {ex.Message}");
        }

        bool hasLang1 = false;
        bool hasLang2 = false;

        foreach (var cue in presentation.Cues)
        {
            foreach (var action in cue.Actions)
            {
                var baseSlide = action.Slide?.Presentation?.BaseSlide;
                if (baseSlide is null) continue;

                foreach (var el in baseSlide.Elements)
                {
                    string elName = el.Element_?.Name ?? string.Empty;
                    if (string.Equals(elName, Lang1Name, StringComparison.OrdinalIgnoreCase))
                        hasLang1 = true;
                    if (string.Equals(elName, Lang2Name, StringComparison.OrdinalIgnoreCase))
                        hasLang2 = true;
                }
            }
        }

        if (!hasLang1)
        {
            return new TemplateValidationResult(
                false,
                $"Template is missing required text element '{Lang1Name}'.",
                hasLang1,
                hasLang2);
        }

        if (mode == LanguageMode.Dual && !hasLang2)
        {
            return new TemplateValidationResult(
                false,
                $"Dual Language mode requires both '{Lang1Name}' and '{Lang2Name}' text elements, but '{Lang2Name}' was not found.",
                hasLang1,
                hasLang2);
        }

        return new TemplateValidationResult(true, null, hasLang1, hasLang2);
    }

    /// <summary>
    /// Generates a ProPresenter (.pro) file from the template and project data.
    /// If templatePath is null or not found, uses the internal built-in template.
    /// Deep-clones template cues, preserves styling/geometry, injects dynamic text,
    /// ensures unique UUIDs across all slides, and saves to the output path.
    /// </summary>
    public string GeneratePresentation(string? templatePath, SongProject project, string outputPath)
    {
        Presentation presentation;
        if (!string.IsNullOrWhiteSpace(templatePath) && File.Exists(templatePath))
        {
            using var stream = File.OpenRead(templatePath);
            presentation = Presentation.Parser.ParseFrom(stream);
        }
        else
        {
            presentation = CreateInternalTemplate(project.LanguageMode);
        }

        // Ensure root presentation has application_info metadata
        presentation.ApplicationInfo ??= CreateDefaultApplicationInfo();

        // Find the template cue to clone (the first cue containing a presentation slide)
        Cue? templateCue = null;
        foreach (var cue in presentation.Cues)
        {
            if (cue.Actions.Any(a => a.Slide?.Presentation?.BaseSlide is not null))
            {
                templateCue = cue.Clone(); // Deep-clone before clearing presentation cues
                break;
            }
        }

        if (templateCue is null)
            throw new InvalidOperationException("The template does not contain any slide cues.");

        // Ensure template cue's base slide size and element required fields are valid
        var templateBaseSlide = templateCue.Actions
            .FirstOrDefault(a => a.Slide?.Presentation?.BaseSlide is not null)?
            .Slide.Presentation.BaseSlide;
        if (templateBaseSlide is not null)
        {
            templateBaseSlide.Size ??= new Graphics.Types.Size { Width = 1920, Height = 1080 };
            foreach (var el in templateBaseSlide.Elements)
            {
                if (el.Element_ is not null)
                {
                    EnsureElementRequiredFields(el.Element_, templateBaseSlide.Size);
                }
            }
        }

        // Resolve presentation title and assign a fresh presentation UUID
        string resolvedTitle = LyricParserService.ResolveSongTitle(project.Title, project.Slides);
        presentation.Name = resolvedTitle;
        presentation.Uuid = new UUID { String = Guid.NewGuid().ToString() };

        // Clear existing presentation cues, cue groups, and arrangements
        presentation.Cues.Clear();
        presentation.CueGroups.Clear();
        presentation.Arrangements.Clear();
        presentation.SelectedArrangement = null;
        if (presentation.Timeline is not null)
        {
            presentation.Timeline.Cues.Clear();
            presentation.Timeline.CuesV2.Clear();
        }

        if (project.Slides.Count == 0)
        {
            // Empty slides: write out presentation as-is with title
            WritePresentationToFile(presentation, outputPath);
            return outputPath;
        }

        var generatedCues = new List<(LyricSlide Slide, Cue Cue)>();

        // Clone and populate a cue for each slide
        foreach (var slide in project.Slides)
        {
            var newCue = templateCue.Clone();
            newCue.Uuid = new UUID { String = Guid.NewGuid().ToString() };
            newCue.Name = string.IsNullOrWhiteSpace(slide.GroupName)
                ? $"Slide {slide.SortOrder + 1}"
                : slide.GroupName;

            // Update internal IDs and inject text
            foreach (var action in newCue.Actions)
            {
                action.Uuid = new UUID { String = Guid.NewGuid().ToString() };

                var baseSlide = action.Slide?.Presentation?.BaseSlide;
                if (baseSlide is null) continue;

                baseSlide.Uuid = new UUID { String = Guid.NewGuid().ToString() };
                baseSlide.Size ??= new Graphics.Types.Size { Width = 1920, Height = 1080 };

                var idMap = new Dictionary<string, UUID>();

                // 1. Assign unique UUIDs to every element and guarantee required fields
                foreach (var el in baseSlide.Elements)
                {
                    if (el.Element_ is not null)
                    {
                        string? oldId = el.Element_.Uuid?.String;
                        var newId = new UUID { String = Guid.NewGuid().ToString() };
                        el.Element_.Uuid = newId;
                        if (!string.IsNullOrEmpty(oldId))
                        {
                            idMap[oldId] = newId;
                        }

                        EnsureElementRequiredFields(el.Element_, baseSlide.Size);
                    }
                }

                // 2. Update element build order to reference the new element UUIDs
                for (int i = 0; i < baseSlide.ElementBuildOrder.Count; i++)
                {
                    if (baseSlide.ElementBuildOrder[i]?.String != null &&
                        idMap.TryGetValue(baseSlide.ElementBuildOrder[i].String, out var mappedId))
                    {
                        baseSlide.ElementBuildOrder[i] = mappedId;
                    }
                }

                // 3. Inject RTF payloads for Lang1 and Lang2
                foreach (var el in baseSlide.Elements)
                {
                    if (el.Element_?.Text is null) continue;

                    string elName = el.Element_.Name ?? string.Empty;

                    if (string.Equals(elName, Lang1Name, StringComparison.OrdinalIgnoreCase))
                    {
                        string curRtf = el.Element_.Text.RtfData.ToStringUtf8();
                        string newRtf = RtfUnicodeEncoder.ReplaceRtfPayload(curRtf, slide.Lang1Text);
                        el.Element_.Text.RtfData = ByteString.CopyFromUtf8(newRtf);

                        // Clear stale character-range custom attributes from the template
                        el.Element_.Text.Attributes?.CustomAttributes.Clear();
                    }
                    else if (string.Equals(elName, Lang2Name, StringComparison.OrdinalIgnoreCase))
                    {
                        string curRtf = el.Element_.Text.RtfData.ToStringUtf8();
                        string newText = project.LanguageMode == LanguageMode.Dual ? slide.Lang2Text : string.Empty;
                        string newRtf = RtfUnicodeEncoder.ReplaceRtfPayload(curRtf, newText);
                        el.Element_.Text.RtfData = ByteString.CopyFromUtf8(newRtf);

                        // Clear stale character-range custom attributes from the template
                        el.Element_.Text.Attributes?.CustomAttributes.Clear();
                    }
                }
            }

            presentation.Cues.Add(newCue);
            generatedCues.Add((slide, newCue));
        }

        // Organize into CueGroups
        // Consecutive slides with the same group name are collected into the same CueGroup
        var groups = new List<(string Name, List<UUID> CueIds)>();
        foreach (var (slide, cue) in generatedCues)
        {
            string groupName = string.IsNullOrWhiteSpace(slide.GroupName) ? "Verse" : slide.GroupName;

            if (groups.Count > 0 && groups[^1].Name.Equals(groupName, StringComparison.OrdinalIgnoreCase))
            {
                groups[^1].CueIds.Add(cue.Uuid);
            }
            else
            {
                groups.Add((groupName, new List<UUID> { cue.Uuid }));
            }
        }

        foreach (var (groupName, cueIds) in groups)
        {
            var cueGroup = new Presentation.Types.CueGroup
            {
                Group = new Group
                {
                    Uuid = new UUID { String = Guid.NewGuid().ToString() },
                    Name = groupName,
                    Color = SongSectionCatalog.GetProColor(groupName)
                }
            };
            cueGroup.CueIdentifiers.AddRange(cueIds);
            presentation.CueGroups.Add(cueGroup);
        }

        WritePresentationToFile(presentation, outputPath);
        return outputPath;
    }

    private static void WritePresentationToFile(Presentation presentation, string outputPath)
    {
        string? dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        using var fileStream = File.Create(outputPath);
        presentation.WriteTo(fileStream);
    }
}
