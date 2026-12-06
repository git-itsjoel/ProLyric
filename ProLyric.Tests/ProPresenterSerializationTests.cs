using System.IO;
using Google.Protobuf;
using Pro.SerializationInterop.RVProtoData;
using ProLyric.Models;
using ProLyric.Services;
using ProAction = Pro.SerializationInterop.RVProtoData.Action;

namespace ProLyric.Tests;

public class ProPresenterSerializationTests
{
    [Fact]
    public void CreateInternalTemplate_SingleMode_InitializesAllRequiredMetadataAndElementFields()
    {
        var presentation = ProPresenterService.CreateInternalTemplate(LanguageMode.Single);

        // 1. Root presentation metadata
        Assert.NotNull(presentation.ApplicationInfo);
        Assert.Equal(ApplicationInfo.Types.Platform.Windows, presentation.ApplicationInfo.Platform);
        Assert.Equal(ApplicationInfo.Types.Application.Propresenter, presentation.ApplicationInfo.Application);
        Assert.NotNull(presentation.ApplicationInfo.ApplicationVersion);
        Assert.Equal(7u, presentation.ApplicationInfo.ApplicationVersion.MajorVersion);

        // 2. Slide metadata
        var cue = Assert.Single(presentation.Cues);
        var action = Assert.Single(cue.Actions);
        var baseSlide = action.Slide?.Presentation?.BaseSlide;
        Assert.NotNull(baseSlide);
        Assert.NotNull(baseSlide.Size);
        Assert.Equal(1920, baseSlide.Size.Width);
        Assert.Equal(1080, baseSlide.Size.Height);

        // 3. Single mode element (Lang1 only)
        var el1Wrapper = Assert.Single(baseSlide.Elements);
        var el1 = el1Wrapper.Element_;
        Assert.NotNull(el1);
        Assert.Equal("Lang1", el1.Name);

        // Bounds
        Assert.NotNull(el1.Bounds);
        Assert.NotNull(el1.Bounds.Origin);
        Assert.NotNull(el1.Bounds.Size);
        Assert.True(el1.Bounds.Size.Width > 0);
        Assert.True(el1.Bounds.Size.Height > 0);

        // Path
        Assert.NotNull(el1.Path);
        Assert.True(el1.Path.Closed);
        Assert.NotNull(el1.Path.Shape);
        Assert.Equal(Graphics.Types.Path.Types.Shape.Types.Type.Rectangle, el1.Path.Shape.Type);
        Assert.NotEmpty(el1.Path.Points);

        // Text & Attributes
        Assert.NotNull(el1.Text);
        Assert.NotNull(el1.Text.Attributes);
        Assert.NotNull(el1.Text.Attributes.Font);
        Assert.Equal("Arial", el1.Text.Attributes.Font.Name);
        Assert.Equal(54.0, el1.Text.Attributes.Font.Size);
        Assert.NotNull(el1.Text.Attributes.ParagraphStyle);
        Assert.Equal(Graphics.Types.Text.Types.Attributes.Types.Alignment.Center, el1.Text.Attributes.ParagraphStyle.Alignment);
        Assert.NotNull(el1.Text.Attributes.TextSolidFill);

        // Styling sub-messages
        Assert.NotNull(el1.Fill);
        Assert.NotNull(el1.Stroke);
        Assert.NotNull(el1.Shadow);
    }

    [Fact]
    public void CreateInternalTemplate_DualMode_InitializesBothElementsWithGeometryAndAttributes()
    {
        var presentation = ProPresenterService.CreateInternalTemplate(LanguageMode.Dual);

        var baseSlide = presentation.Cues[0].Actions[0].Slide.Presentation.BaseSlide;
        Assert.Equal(2, baseSlide.Elements.Count);

        var lang1 = baseSlide.Elements[0].Element_;
        var lang2 = baseSlide.Elements[1].Element_;

        Assert.Equal("Lang1", lang1.Name);
        Assert.Equal("Lang2", lang2.Name);

        foreach (var el in new[] { lang1, lang2 })
        {
            Assert.NotNull(el.Bounds);
            Assert.True(el.Bounds.Size.Width > 0);
            Assert.True(el.Bounds.Size.Height > 0);

            Assert.NotNull(el.Path);
            Assert.True(el.Path.Closed);
            Assert.NotNull(el.Path.Shape);
            Assert.Equal(Graphics.Types.Path.Types.Shape.Types.Type.Rectangle, el.Path.Shape.Type);
            Assert.Equal(4, el.Path.Points.Count);

            Assert.NotNull(el.Text?.Attributes);
            Assert.NotNull(el.Text.Attributes.Font);
            Assert.Equal(54.0, el.Text.Attributes.Font.Size);
            Assert.NotNull(el.Text.Attributes.ParagraphStyle);
            Assert.NotNull(el.Text.Attributes.TextSolidFill);

            Assert.NotNull(el.Fill);
            Assert.NotNull(el.Stroke);
            Assert.NotNull(el.Shadow);
        }

        // Lang1 should be above Lang2
        Assert.True(lang1.Bounds.Origin.Y < lang2.Bounds.Origin.Y);
    }

    [Fact]
    public void GeneratePresentation_InternalTemplate_GeneratesUniqueUuidsAcrossSlides()
    {
        var svc = new ProPresenterService();
        var project = new SongProject
        {
            Title = "Unique UUID Test",
            LanguageMode = LanguageMode.Dual,
            Slides =
            {
                new LyricSlide { SortOrder = 0, GroupName = "Verse 1", Lang1Text = "Slide 1 L1", Lang2Text = "Slide 1 L2" },
                new LyricSlide { SortOrder = 1, GroupName = "Verse 1", Lang1Text = "Slide 2 L1", Lang2Text = "Slide 2 L2" },
                new LyricSlide { SortOrder = 2, GroupName = "Chorus", Lang1Text = "Slide 3 L1", Lang2Text = "Slide 3 L2" },
                new LyricSlide { SortOrder = 3, GroupName = "Chorus", Lang1Text = "Slide 4 L1", Lang2Text = "Slide 4 L2" }
            }
        };

        string outPath = Path.Combine(Path.GetTempPath(), $"uuid_test_{Guid.NewGuid():N}.pro");
        try
        {
            svc.GeneratePresentation(null, project, outPath);
            Assert.True(File.Exists(outPath));

            using var fs = File.OpenRead(outPath);
            var presentation = Presentation.Parser.ParseFrom(fs);

            Assert.NotNull(presentation.ApplicationInfo);
            Assert.Equal(4, presentation.Cues.Count);

            var cueUuids = new List<string>();
            var actionUuids = new List<string>();
            var slideUuids = new List<string>();
            var elementUuids = new List<string>();

            foreach (var cue in presentation.Cues)
            {
                cueUuids.Add(cue.Uuid.String);
                foreach (var action in cue.Actions)
                {
                    actionUuids.Add(action.Uuid.String);
                    var baseSlide = action.Slide?.Presentation?.BaseSlide;
                    Assert.NotNull(baseSlide);
                    slideUuids.Add(baseSlide.Uuid.String);

                    // Verify slide size is non-null
                    Assert.NotNull(baseSlide.Size);
                    Assert.Equal(1920, baseSlide.Size.Width);
                    Assert.Equal(1080, baseSlide.Size.Height);

                    foreach (var el in baseSlide.Elements)
                    {
                        Assert.NotNull(el.Element_);
                        elementUuids.Add(el.Element_.Uuid.String);

                        // Verify geometry and styling sub-messages are non-null
                        Assert.NotNull(el.Element_.Bounds);
                        Assert.NotNull(el.Element_.Path);
                        Assert.Equal(Graphics.Types.Path.Types.Shape.Types.Type.Rectangle, el.Element_.Path.Shape.Type);
                        Assert.NotNull(el.Element_.Text.Attributes);
                        Assert.NotNull(el.Element_.Text.Attributes.Font);
                    }
                }
            }

            // 4 cues -> 4 unique cue UUIDs
            Assert.Equal(4, cueUuids.Count);
            Assert.Equal(4, cueUuids.Distinct().Count());

            // 4 actions -> 4 unique action UUIDs
            Assert.Equal(4, actionUuids.Count);
            Assert.Equal(4, actionUuids.Distinct().Count());

            // 4 slides -> 4 unique slide UUIDs
            Assert.Equal(4, slideUuids.Count);
            Assert.Equal(4, slideUuids.Distinct().Count());

            // 4 slides * 2 elements (Lang1 + Lang2) = 8 element UUIDs
            // None of the element UUIDs must be duplicated across slides!
            Assert.Equal(8, elementUuids.Count);
            Assert.Equal(8, elementUuids.Distinct().Count());
        }
        finally
        {
            try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
        }
    }

    [Fact]
    public void GeneratePresentation_FromTemplate_DeepClonesAndPreservesStyling_GeneratesUniqueUuids()
    {
        string tmp = Path.GetTempPath();
        string templatePath = Path.Combine(tmp, $"custom_template_{Guid.NewGuid():N}.pro");
        string outPath = Path.Combine(tmp, $"custom_out_{Guid.NewGuid():N}.pro");

        try
        {
            // Build custom template with specific geometry, styling, and metadata
            var customTmpl = new Presentation
            {
                Name = "Master Template",
                Uuid = new UUID { String = Guid.NewGuid().ToString() },
                ApplicationInfo = new ApplicationInfo
                {
                    Platform = ApplicationInfo.Types.Platform.Windows,
                    Application = ApplicationInfo.Types.Application.Propresenter,
                    ApplicationVersion = new Pro.SerializationInterop.RVProtoData.Version
                    {
                        MajorVersion = 7,
                        MinorVersion = 14,
                        PatchVersion = 2,
                        Build = "12345"
                    }
                }
            };

            var cue = new Cue
            {
                Name = "Template Slide",
                Uuid = new UUID { String = Guid.NewGuid().ToString() }
            };

            var baseSlide = new Slide
            {
                Uuid = new UUID { String = Guid.NewGuid().ToString() },
                Size = new Graphics.Types.Size { Width = 2560, Height = 1440 }
            };

            string baseRtf = @"{\rtf1\ansi\deff0{\fonttbl{\f0 Georgia;}}{\colortbl ;\red255\green255\blue0;}\f0\fs60\cf1 Master}";

            var customLang1 = new Slide.Types.Element
            {
                Element_ = new Graphics.Types.Element
                {
                    Uuid = new UUID { String = Guid.NewGuid().ToString() },
                    Name = "Lang1",
                    Bounds = new Graphics.Types.Rect
                    {
                        Origin = new Graphics.Types.Point { X = 150, Y = 100 },
                        Size = new Graphics.Types.Size { Width = 2260, Height = 550 }
                    },
                    Path = ProPresenterService.CreateRectangularPath(2260, 550),
                    Fill = new Graphics.Types.Fill
                    {
                        Enable = true,
                        Color = new Color { Red = 0.1f, Green = 0.1f, Blue = 0.1f, Alpha = 0.8f }
                    },
                    Stroke = new Graphics.Types.Stroke
                    {
                        Enable = true,
                        Width = 3.0,
                        Color = new Color { Red = 1.0f, Green = 0.0f, Blue = 0.0f, Alpha = 1.0f }
                    },
                    Shadow = new Graphics.Types.Shadow
                    {
                        Enable = true,
                        Radius = 10.0,
                        Color = new Color { Red = 0f, Green = 0f, Blue = 0f, Alpha = 0.5f }
                    },
                    Text = new Graphics.Types.Text
                    {
                        RtfData = ByteString.CopyFromUtf8(baseRtf),
                        Attributes = new Graphics.Types.Text.Types.Attributes
                        {
                            Font = new Font { Name = "Georgia", Size = 60.0, Family = "Georgia" },
                            TextSolidFill = new Color { Red = 1.0f, Green = 1.0f, Blue = 0.0f, Alpha = 1.0f },
                            ParagraphStyle = new Graphics.Types.Text.Types.Attributes.Types.Paragraph
                            {
                                Alignment = Graphics.Types.Text.Types.Attributes.Types.Alignment.Center
                            }
                        }
                    }
                }
            };

            baseSlide.Elements.Add(customLang1);
            baseSlide.ElementBuildOrder.Add(customLang1.Element_.Uuid);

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

            cue.Actions.Add(action);
            customTmpl.Cues.Add(cue);

            using (var fs = File.Create(templatePath))
            {
                customTmpl.WriteTo(fs);
            }

            // Generate a 3-slide Single mode presentation from this template
            var svc = new ProPresenterService();
            var project = new SongProject
            {
                Title = "Preserved Styling Song",
                LanguageMode = LanguageMode.Single,
                Slides =
                {
                    new LyricSlide { SortOrder = 0, GroupName = "Verse 1", Lang1Text = "Line One" },
                    new LyricSlide { SortOrder = 1, GroupName = "Verse 2", Lang1Text = "Line Two" },
                    new LyricSlide { SortOrder = 2, GroupName = "Verse 3", Lang1Text = "Line Three" }
                }
            };

            svc.GeneratePresentation(templatePath, project, outPath);
            Assert.True(File.Exists(outPath));

            using var outFs = File.OpenRead(outPath);
            var generated = Presentation.Parser.ParseFrom(outFs);

            // 1. Metadata preserved
            Assert.NotNull(generated.ApplicationInfo);
            Assert.Equal("12345", generated.ApplicationInfo.ApplicationVersion.Build);

            // 2. Name dynamically replaced
            Assert.Equal("Preserved Styling Song", generated.Name);
            Assert.NotEqual(customTmpl.Uuid.String, generated.Uuid.String);

            // 3. Slides preserved geometry and styling intact
            Assert.Equal(3, generated.Cues.Count);
            var elementUuids = new List<string>();

            for (int i = 0; i < generated.Cues.Count; i++)
            {
                var slideCue = generated.Cues[i];
                var slide = slideCue.Actions[0].Slide.Presentation.BaseSlide;

                // Slide size preserved
                Assert.Equal(2560, slide.Size.Width);
                Assert.Equal(1440, slide.Size.Height);

                var el = slide.Elements[0].Element_;
                elementUuids.Add(el.Uuid.String);

                // Bounds preserved
                Assert.Equal(150, el.Bounds.Origin.X);
                Assert.Equal(2260, el.Bounds.Size.Width);
                Assert.Equal(550, el.Bounds.Size.Height);

                // Fill, Stroke, Shadow preserved
                Assert.True(el.Fill.Enable);
                Assert.True(el.Stroke.Enable);
                Assert.Equal(3.0, el.Stroke.Width);
                Assert.True(el.Shadow.Enable);
                Assert.Equal(10.0, el.Shadow.Radius);

                // Font preserved
                Assert.Equal("Georgia", el.Text.Attributes.Font.Name);
                Assert.Equal(60.0, el.Text.Attributes.Font.Size);

                // RTF payload dynamically updated
                string rtf = el.Text.RtfData.ToStringUtf8();
                Assert.Contains($"Line {((i == 0) ? "One" : (i == 1) ? "Two" : "Three")}", rtf);

                // Element build order mapped to new element UUID
                Assert.Equal(el.Uuid.String, slide.ElementBuildOrder[0].String);
            }

            // Every element UUID must be unique across all slides
            Assert.Equal(3, elementUuids.Distinct().Count());
            Assert.DoesNotContain(customLang1.Element_.Uuid.String, elementUuids);
        }
        finally
        {
            try { if (File.Exists(templatePath)) File.Delete(templatePath); } catch { }
            try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
        }
    }

    [Fact]
    public void GeneratePresentation_FromIncompleteTemplate_SafelyEnrichesMissingGeometryAndStyling()
    {
        string tmp = Path.GetTempPath();
        string templatePath = Path.Combine(tmp, $"incomplete_tmpl_{Guid.NewGuid():N}.pro");
        string outPath = Path.Combine(tmp, $"incomplete_out_{Guid.NewGuid():N}.pro");

        try
        {
            // Template intentionally missing bounds, path, text.attributes, slide size, and application info
            var incompleteTmpl = new Presentation
            {
                Name = "Bare Template",
                Uuid = new UUID { String = Guid.NewGuid().ToString() }
            };

            var cue = new Cue
            {
                Name = "Bare Cue",
                Uuid = new UUID { String = Guid.NewGuid().ToString() }
            };

            var baseSlide = new Slide
            {
                Uuid = new UUID { String = Guid.NewGuid().ToString() }
            };

            var bareEl = new Slide.Types.Element
            {
                Element_ = new Graphics.Types.Element
                {
                    Uuid = new UUID { String = Guid.NewGuid().ToString() },
                    Name = "Lang1",
                    Text = new Graphics.Types.Text
                    {
                        RtfData = ByteString.CopyFromUtf8(@"{\rtf1\ansi\deff0 Bare}")
                    }
                }
            };
            baseSlide.Elements.Add(bareEl);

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

            cue.Actions.Add(action);
            incompleteTmpl.Cues.Add(cue);

            using (var fs = File.Create(templatePath))
            {
                incompleteTmpl.WriteTo(fs);
            }

            var svc = new ProPresenterService();
            var project = new SongProject
            {
                Title = "Enriched Song",
                LanguageMode = LanguageMode.Single,
                Slides =
                {
                    new LyricSlide { SortOrder = 0, GroupName = "Verse 1", Lang1Text = "Safe Text" }
                }
            };

            svc.GeneratePresentation(templatePath, project, outPath);
            Assert.True(File.Exists(outPath));

            using var outFs = File.OpenRead(outPath);
            var generated = Presentation.Parser.ParseFrom(outFs);

            // Successfully enriched without crashing
            Assert.NotNull(generated.ApplicationInfo);
            var generatedSlide = generated.Cues[0].Actions[0].Slide.Presentation.BaseSlide;
            Assert.NotNull(generatedSlide.Size);

            var generatedEl = generatedSlide.Elements[0].Element_;
            Assert.NotNull(generatedEl.Bounds);
            Assert.NotNull(generatedEl.Path);
            Assert.Equal(Graphics.Types.Path.Types.Shape.Types.Type.Rectangle, generatedEl.Path.Shape.Type);
            Assert.NotNull(generatedEl.Text.Attributes);
            Assert.NotNull(generatedEl.Text.Attributes.Font);
        }
        finally
        {
            try { if (File.Exists(templatePath)) File.Delete(templatePath); } catch { }
            try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
        }
    }
}
