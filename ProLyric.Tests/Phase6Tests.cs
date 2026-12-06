using System.IO;
using Pro.SerializationInterop.RVProtoData;
using ProLyric.Models;
using ProLyric.Services;
using ProLyric.ViewModels;

namespace ProLyric.Tests;

public class Phase6Tests
{
    [Fact]
    public void SlideViewModel_ModelConversion_PreservesAllProperties()
    {
        var model = new LyricSlide
        {
            Id = 42,
            SortOrder = 3,
            GroupName = "Bridge",
            Lang1Text = "Holy Spirit fall on us",
            Lang2Text = "Parishuddhathmaave"
        };

        var vm = SlideViewModel.FromModel(model);

        Assert.Equal(42, vm.Id);
        Assert.Equal(3, vm.SortOrder);
        Assert.Equal(4, vm.SlideNumber);
        Assert.Equal("Bridge", vm.GroupName);
        Assert.Equal("Bridge (Slide 4)", vm.DisplayName);
        Assert.Equal("Holy Spirit fall on us", vm.DisplayPreview);
        Assert.Equal("Holy Spirit fall on us", vm.Lang1Text);
        Assert.Equal("Parishuddhathmaave", vm.Lang2Text);

        var roundTrip = vm.ToModel();
        Assert.Equal(model.Id, roundTrip.Id);
        Assert.Equal(model.SortOrder, roundTrip.SortOrder);
        Assert.Equal(model.GroupName, roundTrip.GroupName);
        Assert.Equal(model.Lang1Text, roundTrip.Lang1Text);
        Assert.Equal(model.Lang2Text, roundTrip.Lang2Text);
    }

    [Fact]
    public void SlideViewModel_EmptySlide_DisplayPreviewFallback()
    {
        var vm = new SlideViewModel();
        Assert.Equal("(Empty slide)", vm.DisplayPreview);
        Assert.Equal("Slide 1", vm.DisplayName);
    }

    [Fact]
    public async Task MainViewModel_Initialization_StartsCleanWithOneSlide()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                Assert.Single(vm.Slides);
                Assert.NotNull(vm.SelectedSlide);
                Assert.Equal(LanguageMode.Dual, vm.LanguageMode);
                Assert.True(vm.IsDualMode);
                Assert.True(vm.IsTemplateValid);
                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public async Task MainViewModel_AddRemoveReorderSlides_UpdatesSortOrders()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.AddSlideCommand.Execute(null);
                vm.AddSlideCommand.Execute(null);
                Assert.Equal(3, vm.Slides.Count);

                Assert.Equal(0, vm.Slides[0].SortOrder);
                Assert.Equal(1, vm.Slides[1].SortOrder);
                Assert.Equal(2, vm.Slides[2].SortOrder);

                // Move slide 2 up
                vm.SelectedSlide = vm.Slides[2];
                vm.MoveUpCommand.Execute(null);
                Assert.Equal(1, vm.SelectedSlide.SortOrder);

                // Remove slide
                vm.RemoveSlideCommand.Execute(null);
                Assert.Equal(2, vm.Slides.Count);
                Assert.Equal(0, vm.Slides[0].SortOrder);
                Assert.Equal(1, vm.Slides[1].SortOrder);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public async Task MainViewModel_TransliterateAllSlides_ConvertsAllSlidesFromMalayalamToManglish()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                // Slide 0
                vm.Slides[0].Lang1Text = "ദൈവം വലിയവൻ";
                vm.Slides[0].Lang2Text = "";

                // Slide 1
                vm.AddSlideCommand.Execute(null);
                vm.Slides[1].Lang1Text = "യേശു ജീവിക്കുന്നു";
                vm.Slides[1].Lang2Text = "";

                // Slide 2
                vm.AddSlideCommand.Execute(null);
                vm.Slides[2].Lang1Text = "നന്ദി ദൈവമേ";
                vm.Slides[2].Lang2Text = "";

                // Transliterate every slide
                vm.TransliterateAllSlidesCommand.Execute(null);

                Assert.Equal("Daivam Valiyavan", vm.Slides[0].Lang2Text);
                Assert.Equal("Yeshu Jeevikkunnu", vm.Slides[1].Lang2Text);
                Assert.Equal("Nandi Daivame", vm.Slides[2].Lang2Text);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public async Task MainViewModel_TransliterateCurrentSlide_ConvertsMalayalamToManglish()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.SelectedSlide!.Lang1Text = "യേശു കർത്താവ്";
                vm.TransliterateCurrentSlideCommand.Execute(null);

                Assert.Equal("Yeshu Karthavu", vm.SelectedSlide.Lang2Text);
                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public async Task MainViewModel_ModeToggle_SwitchesState()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.SetSingleModeCommand.Execute(null);
                Assert.Equal(LanguageMode.Single, vm.LanguageMode);
                Assert.False(vm.IsDualMode);

                vm.SetDualModeCommand.Execute(null);
                Assert.Equal(LanguageMode.Dual, vm.LanguageMode);
                Assert.True(vm.IsDualMode);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public void ProPresenterService_CreateInternalTemplate_HasRequiredElements()
    {
        var singleTmpl = ProPresenterService.CreateInternalTemplate(LanguageMode.Single);
        Assert.NotNull(singleTmpl);
        var slide1 = singleTmpl.Cues[0].Actions[0].Slide.Presentation.BaseSlide;
        Assert.Contains(slide1.Elements, e => e.Element_.Name == "Lang1");
        Assert.DoesNotContain(slide1.Elements, e => e.Element_.Name == "Lang2");

        var dualTmpl = ProPresenterService.CreateInternalTemplate(LanguageMode.Dual);
        Assert.NotNull(dualTmpl);
        var slide2 = dualTmpl.Cues[0].Actions[0].Slide.Presentation.BaseSlide;
        Assert.Contains(slide2.Elements, e => e.Element_.Name == "Lang1");
        Assert.Contains(slide2.Elements, e => e.Element_.Name == "Lang2");
    }

    [Fact]
    public void ProPresenterService_InternalTemplate_GeneratesValidPresentationWithoutExternalFile()
    {
        var svc = new ProPresenterService();
        var project = new SongProject
        {
            Title = "Internal Template Test",
            LanguageMode = LanguageMode.Dual,
            Slides =
            {
                new LyricSlide { SortOrder = 0, GroupName = "Verse 1", Lang1Text = "ദൈവം സ്നേഹമാകുന്നു", Lang2Text = "Daivam Snehamakunnu" },
                new LyricSlide { SortOrder = 1, GroupName = "Chorus", Lang1Text = "ഹല്ലേലൂയ്യാ", Lang2Text = "Hallelooyya" }
            }
        };

        string outPath = Path.Combine(Path.GetTempPath(), $"internal_test_{Guid.NewGuid():N}.pro");
        try
        {
            // Pass null for templatePath to use internal template structure
            svc.GeneratePresentation(null, project, outPath);
            Assert.True(File.Exists(outPath));

            using var stream = File.OpenRead(outPath);
            var presentation = Presentation.Parser.ParseFrom(stream);

            Assert.Equal("Internal Template Test", presentation.Name);
            Assert.Equal(2, presentation.Cues.Count);

            var firstSlide = presentation.Cues[0].Actions[0].Slide.Presentation.BaseSlide;
            var lang1El = firstSlide.Elements.First(e => e.Element_.Name == "Lang1");
            var lang2El = firstSlide.Elements.First(e => e.Element_.Name == "Lang2");

            string rtf1 = lang1El.Element_.Text.RtfData.ToStringUtf8();
            string rtf2 = lang2El.Element_.Text.RtfData.ToStringUtf8();

            Assert.Contains(@"\u", rtf1); // Contains escaped Malayalam Unicode
            Assert.Contains("Daivam Snehamakunnu", rtf2);
        }
        finally
        {
            try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
        }
    }

    [Fact]
    public async Task MainViewModel_SplitSlide_AtClickPosition_SplitsIntoTwoSlides()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.SelectedSlide!.GroupName = "Chorus";
                vm.SelectedSlide.Lang1Text = "Line 1\nLine 2\nLine 3\nLine 4";

                // Simulate Ctrl+Click after "Line 1\nLine 2"
                int clickPosition = "Line 1\nLine 2".Length;
                vm.SplitSlide(clickPosition, isLang1: true);

                Assert.Equal(2, vm.Slides.Count);
                Assert.Equal("Line 1\nLine 2", vm.Slides[0].Lang1Text);
                Assert.Equal("Line 3\nLine 4", vm.Slides[1].Lang1Text);
                Assert.Equal("Chorus", vm.Slides[1].GroupName);
                Assert.Equal(1, vm.Slides[1].SortOrder);
                Assert.Same(vm.Slides[1], vm.SelectedSlide);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public async Task MainViewModel_SplitSlide_DualMode_SplitsLang2Proportionally()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.SelectedSlide!.GroupName = "Verse 1";
                vm.SelectedSlide.Lang1Text = "L1_A\nL1_B\nL1_C\nL1_D";
                vm.SelectedSlide.Lang2Text = "L2_A\nL2_B\nL2_C\nL2_D";

                // Split at line 2 of Lang1
                int clickPosition = "L1_A\nL1_B".Length;
                vm.SplitSlide(clickPosition, isLang1: true);

                Assert.Equal(2, vm.Slides.Count);
                Assert.Equal("L1_A\nL1_B", vm.Slides[0].Lang1Text);
                Assert.Equal("L2_A\nL2_B", vm.Slides[0].Lang2Text);
                Assert.Equal("L1_C\nL1_D", vm.Slides[1].Lang1Text);
                Assert.Equal("L2_C\nL2_D", vm.Slides[1].Lang2Text);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public void SongSectionCatalog_ContainsStandardProPresenterSections()
    {
        var names = SongSectionCatalog.AllSections.Select(s => s.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        Assert.Contains("Verse", names);
        for (int i = 1; i <= 6; i++)
            Assert.Contains($"Verse {i}", names);

        Assert.Contains("Chorus", names);
        for (int i = 1; i <= 5; i++)
            Assert.Contains($"Chorus {i}", names);

        Assert.Contains("Pre-Chorus", names);
        Assert.Contains("Bridge", names);
        Assert.Contains("Intro", names);
        Assert.Contains("Outro", names);
        Assert.Contains("Ending", names);
        Assert.Contains("Tag", names);
        Assert.Contains("Interlude", names);
        Assert.Contains("Instrumental", names);
        Assert.Contains("Vamp", names);
        Assert.Contains("Title", names);
        Assert.Contains("Blank", names);
    }

    [Fact]
    public void SongSectionCatalog_ColorLookup_HandlesExactPrefixAndCustomNames()
    {
        Assert.Equal("#3B82F6", SongSectionCatalog.GetColorHex("Verse 3"));
        Assert.Equal("#3B82F6", SongSectionCatalog.GetColorHex("verse 9"));
        Assert.Equal("#EF4444", SongSectionCatalog.GetColorHex("Chorus 5"));
        Assert.Equal("#22C55E", SongSectionCatalog.GetColorHex("Intro"));
        Assert.Equal("#F97316", SongSectionCatalog.GetColorHex("Outro"));
        Assert.Equal("#71717A", SongSectionCatalog.GetColorHex("Custom Part"));
    }

    [Fact]
    public async Task MainViewModel_SelectSection_UpdatesSelectedSlideAndClosesPicker()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                Assert.NotEmpty(vm.SectionCategories);

                vm.IsSectionPickerOpen = true;
                vm.SelectSectionCommand.Execute("Chorus 2");

                Assert.Equal("Chorus 2", vm.SelectedSlide!.GroupName);
                Assert.True(vm.SelectedSlide.HasGroupName);
                Assert.Equal("#EF4444", vm.SelectedSlide.SectionColorHex);
                Assert.False(vm.IsSectionPickerOpen);

                vm.SelectSectionCommand.Execute("");
                Assert.Equal(string.Empty, vm.SelectedSlide.GroupName);
                Assert.False(vm.SelectedSlide.HasGroupName);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public void ProPresenterService_GeneratePresentation_AssignsSectionGroupColors()
    {
        var svc = new ProPresenterService();
        var project = new SongProject
        {
            Title = "Section Colors Test",
            LanguageMode = LanguageMode.Single,
            Slides =
            {
                new LyricSlide { SortOrder = 0, GroupName = "Intro", Lang1Text = "Intro Line" },
                new LyricSlide { SortOrder = 1, GroupName = "Verse 1", Lang1Text = "Verse Line" },
                new LyricSlide { SortOrder = 2, GroupName = "Chorus 1", Lang1Text = "Chorus Line" },
                new LyricSlide { SortOrder = 3, GroupName = "Outro", Lang1Text = "Outro Line" }
            }
        };

        string outPath = Path.Combine(Path.GetTempPath(), $"section_colors_{Guid.NewGuid():N}.pro");
        try
        {
            svc.GeneratePresentation(null, project, outPath);
            using var fs = File.OpenRead(outPath);
            var generated = Presentation.Parser.ParseFrom(fs);

            Assert.Equal(4, generated.CueGroups.Count);

            var introColor = SongSectionCatalog.GetProColor("Intro");
            var chorusColor = SongSectionCatalog.GetProColor("Chorus 1");
            Assert.Equal(introColor.Green, generated.CueGroups[0].Group.Color.Green, precision: 3);
            Assert.Equal(chorusColor.Red, generated.CueGroups[2].Group.Color.Red, precision: 3);
            Assert.Equal(1.0f, generated.CueGroups[2].Group.Color.Alpha);
        }
        finally
        {
            try { if (File.Exists(outPath)) File.Delete(outPath); } catch { }
        }
    }

    [Fact]
    public void LyricParserService_DetectsExtendedProPresenterSectionHeaders()
    {
        var parser = new LyricParserService();
        string lyrics = "Intro:\nInstrumental lead\n\nPre-Chorus 1\nBuild up line\n\nChorus 2:\nMain chorus line\n\nOutro:\nFinal line";

        var byPara = parser.ParseByParagraph(lyrics);
        Assert.Equal(4, byPara.Count);
        Assert.Equal("Intro", byPara[0].GroupName);
        Assert.Equal("Pre-Chorus 1", byPara[1].GroupName);
        Assert.Equal("Chorus 2", byPara[2].GroupName);
        Assert.Equal("Outro", byPara[3].GroupName);

        var byLine = parser.ParseByLineCount(lyrics, 2);
        Assert.Equal(4, byLine.Count);
        Assert.Equal("Intro", byLine[0].GroupName);
        Assert.Equal("Pre-Chorus 1", byLine[1].GroupName);
        Assert.Equal("Chorus 2", byLine[2].GroupName);
        Assert.Equal("Outro", byLine[3].GroupName);
    }

    [Fact]
    public void GroupMatchAndHexConverters_ReturnExpectedValues()
    {
        Assert.True((bool)GroupMatchConverter.Instance.Convert(
            new object[] { "verse 1", "Verse 1" }, typeof(bool), null!, System.Globalization.CultureInfo.InvariantCulture));
        Assert.False((bool)GroupMatchConverter.Instance.Convert(
            new object[] { "Verse 1", "Chorus" }, typeof(bool), null!, System.Globalization.CultureInfo.InvariantCulture));

        var brush = HexToBrushConverter.Instance.Convert(
            "#3B82F6", typeof(System.Windows.Media.Brush), null!, System.Globalization.CultureInfo.InvariantCulture);
        var solid = Assert.IsType<System.Windows.Media.SolidColorBrush>(brush);
        Assert.Equal(0x3B, solid.Color.R);
        Assert.Equal(0x82, solid.Color.G);
        Assert.Equal(0xF6, solid.Color.B);
    }

    [Fact]
    public async Task MainViewModel_MergeSlideIntoPrevious_MergesTextAndRemovesCurrentSlide()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.SelectedSlide!.GroupName = "Verse 1";
                vm.SelectedSlide.Lang1Text = "Line 1\nLine 2\nLine 3\nLine 4";
                vm.SelectedSlide.Lang2Text = "L2_1\nL2_2\nL2_3\nL2_4";

                // Split with Ctrl+Enter equivalent, then merge back with Ctrl+Backspace equivalent
                int splitPos = "Line 1\nLine 2".Length;
                vm.SplitSlide(splitPos, isLang1: true);
                Assert.Equal(2, vm.Slides.Count);
                Assert.Same(vm.Slides[1], vm.SelectedSlide);

                int? joinCaret = vm.MergeSlideIntoPrevious(isLang1: true);
                Assert.NotNull(joinCaret);
                Assert.Single(vm.Slides);
                Assert.Same(vm.Slides[0], vm.SelectedSlide);
                Assert.Equal("Line 1\nLine 2\nLine 3\nLine 4", vm.SelectedSlide.Lang1Text);
                Assert.Equal("L2_1\nL2_2\nL2_3\nL2_4", vm.SelectedSlide.Lang2Text);
                Assert.Equal("Line 1\nLine 2\n".Length, joinCaret.Value);

                // First slide cannot be merged into an earlier slide
                Assert.Null(vm.MergeSlideIntoPrevious(isLang1: true));
                Assert.Single(vm.Slides);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public async Task MainViewModel_MergeSlideIntoPrevious_HandlesEmptyPreviousAndEmptyCurrentSlide()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.Slides[0].Lang1Text = "";
                vm.AddSlideCommand.Execute(null);
                vm.Slides[1].Lang1Text = "Moved from second";
                vm.SelectedSlide = vm.Slides[1];

                int? caretFromEmptyPrev = vm.MergeSlideIntoPrevious(isLang1: true);
                Assert.Equal(0, caretFromEmptyPrev);
                Assert.Single(vm.Slides);
                Assert.Equal("Moved from second", vm.Slides[0].Lang1Text);

                vm.AddSlideCommand.Execute(null);
                vm.Slides[1].Lang1Text = "";
                vm.SelectedSlide = vm.Slides[1];

                int? caretFromEmptyCur = vm.MergeSlideIntoPrevious(isLang1: true);
                Assert.Equal("Moved from second".Length, caretFromEmptyCur);
                Assert.Single(vm.Slides);
                Assert.Equal("Moved from second", vm.Slides[0].Lang1Text);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public void SettingsService_BulkPasteSplitPreferences_RoundTrips()
    {
        var svc = new SettingsService();
        var origMode = svc.Current.BulkPasteSplitMode;
        int origLines = svc.Current.BulkPasteLinesPerSlide;

        try
        {
            svc.Update(s =>
            {
                s.BulkPasteSplitMode = SplitMode.ByLineCount;
                s.BulkPasteLinesPerSlide = 2;
            });

            var reloaded = new SettingsService();
            Assert.Equal(SplitMode.ByLineCount, reloaded.Current.BulkPasteSplitMode);
            Assert.Equal(2, reloaded.Current.BulkPasteLinesPerSlide);
        }
        finally
        {
            svc.Update(s =>
            {
                s.BulkPasteSplitMode = origMode;
                s.BulkPasteLinesPerSlide = origLines;
            });
        }
    }

    [Fact]
    public void ResolveExportFileName_IncludesSongNumberAndManglishTitleWhenAvailable()
    {
        var both = new SongProject
        {
            Title = "ദൈവം നല്ലവൻ",
            SongNumber = "42",
            ManglishTitle = "Daivam Nallavan",
            LanguageMode = LanguageMode.Dual
        };
        Assert.Equal("42 - ദൈവം നല്ലവൻ - Daivam Nallavan", LyricParserService.ResolveExportFileName(both));

        var onlyNumber = new SongProject
        {
            Title = "Amazing Grace",
            SongNumber = "#105",
            LanguageMode = LanguageMode.Single
        };
        Assert.Equal("105 - Amazing Grace", LyricParserService.ResolveExportFileName(onlyNumber));

        var dualFallback = new SongProject
        {
            Title = "ദൈവം സ്നേഹമാകുന്നു",
            LanguageMode = LanguageMode.Dual,
            Slides =
            {
                new LyricSlide { Lang1Text = "ദൈവം സ്നേഹമാകുന്നു", Lang2Text = "Daivam Snehamakunnu\nLine 2" }
            }
        };
        Assert.Equal("ദൈവം സ്നേഹമാകുന്നു - Daivam Snehamakunnu", LyricParserService.ResolveExportFileName(dualFallback));

        var noDuplicate = new SongProject
        {
            Title = "42 - Daivam Nallavan",
            SongNumber = "42",
            ManglishTitle = "Daivam Nallavan",
            LanguageMode = LanguageMode.Dual
        };
        Assert.Equal("42 - Daivam Nallavan", LyricParserService.ResolveExportFileName(noDuplicate));
    }

    [Fact]
    public void SongLibraryDbService_PersistsSongNumberAndManglishTitle()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"lib_meta_{Guid.NewGuid():N}.db");
        try
        {
            using var lib = new SongLibraryDbService(dbPath);
            var project = new SongProject
            {
                Title = "ദൈവം നല്ലവൻ",
                SongNumber = "77",
                ManglishTitle = "Daivam Nallavan",
                LanguageMode = LanguageMode.Dual,
                Slides = { new LyricSlide { SortOrder = 0, GroupName = "Chorus", Lang1Text = "ദൈവം", Lang2Text = "Daivam" } }
            };
            lib.SaveSong(project);

            var loaded = lib.LoadSong(project.Id);
            Assert.NotNull(loaded);
            Assert.Equal("77", loaded.SongNumber);
            Assert.Equal("Daivam Nallavan", loaded.ManglishTitle);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
        }
    }

    [Fact]
    public void KeyboardShortcutCatalog_ContainsAllCoreShortcuts()
    {
        var items = KeyboardShortcutCatalog.Categories.SelectMany(c => c.Items).ToList();
        Assert.Contains(items, i => i.Keys.Contains("Ctrl + Enter"));
        Assert.Contains(items, i => i.Keys.Contains("Ctrl + Backspace"));
        Assert.Contains(items, i => i.Keys.Contains("Ctrl + S"));
        Assert.Contains(items, i => i.Keys.Contains("Ctrl + E"));
        Assert.Contains(items, i => i.Keys.Contains("F1"));
    }

    [Fact]
    public void WindowThemeHelper_ToColorRefAndZeroHandle_BehavesSafely()
    {
        Assert.Equal(0x00000000, WindowThemeHelper.ToColorRef(0x00, 0x00, 0x00));
        Assert.Equal(0x00FFFFFF, WindowThemeHelper.ToColorRef(0xFF, 0xFF, 0xFF));
        Assert.Equal(0x00332211, WindowThemeHelper.ToColorRef(0x11, 0x22, 0x33));

        WindowThemeHelper.ApplyPitchBlackTitleBar(IntPtr.Zero);
    }

    [Fact]
    public void SettingsService_SongDbPreferences_RoundTrips()
    {
        var svc = new SettingsService();
        var origLang = svc.Current.SongDbLanguageChoice;
        var origMode = svc.Current.SongDbSplitMode;
        int origLines = svc.Current.SongDbLinesPerSlide;

        try
        {
            svc.Update(s =>
            {
                s.SongDbLanguageChoice = SongDbLanguageChoice.SecondaryOnly;
                s.SongDbSplitMode = SplitMode.ByLineCount;
                s.SongDbLinesPerSlide = 3;
            });

            var reloaded = new SettingsService();
            Assert.Equal(SongDbLanguageChoice.SecondaryOnly, reloaded.Current.SongDbLanguageChoice);
            Assert.Equal(SplitMode.ByLineCount, reloaded.Current.SongDbSplitMode);
            Assert.Equal(3, reloaded.Current.SongDbLinesPerSlide);
        }
        finally
        {
            svc.Update(s =>
            {
                s.SongDbLanguageChoice = origLang;
                s.SongDbSplitMode = origMode;
                s.SongDbLinesPerSlide = origLines;
            });
        }
    }

    [Fact]
    public async Task MainViewModel_MoveSlide_ReordersSlidesAndUpdatesSortOrders()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.Slides[0].Lang1Text = "First";
                vm.AddSlideCommand.Execute(null);
                vm.Slides[1].Lang1Text = "Second";
                vm.AddSlideCommand.Execute(null);
                vm.Slides[2].Lang1Text = "Third";

                // Drag first slide onto third slide
                var first = vm.Slides[0];
                var third = vm.Slides[2];
                vm.MoveSlide(first, third);

                Assert.Equal("Second", vm.Slides[0].Lang1Text);
                Assert.Equal("Third", vm.Slides[1].Lang1Text);
                Assert.Equal("First", vm.Slides[2].Lang1Text);
                Assert.Equal(0, vm.Slides[0].SortOrder);
                Assert.Equal(1, vm.Slides[1].SortOrder);
                Assert.Equal(2, vm.Slides[2].SortOrder);
                Assert.Same(first, vm.SelectedSlide);

                // Dragging onto itself is a no-op
                vm.MoveSlide(first, first);
                Assert.Equal("First", vm.Slides[2].Lang1Text);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public void LyricCleanerService_CleansLeadingNumbersAndUnwantedSymbols_PreservesHyphensAndTrailingRepetitions()
    {
        string input =
            "1. ദൈവം നല്ലവൻ;\n" +
            "2) അവൻ സ്തുതി-ക്കപ്പെടേണ്ടവൻ,\n" +
            "(3) Praise the Lord; (2)\n" +
            "4 - Word-break line: x2;\n" +
            "• അ-ത്ഭുത നാമം 2;\n" +
            "(2);\n" +
            "1.\n" +
            "10,000 reasons;";

        string expected =
            "ദൈവം നല്ലവൻ\n" +
            "അവൻ സ്തുതി-ക്കപ്പെടേണ്ടവൻ\n" +
            "Praise the Lord (2)\n" +
            "Word-break line x2\n" +
            "അ-ത്ഭുത നാമം 2\n" +
            "(2)\n" +
            "10,000 reasons";

        Assert.Equal(expected, LyricCleanerService.CleanText(input));
    }

    [Fact]
    public async Task MainViewModel_CleanAllSlides_CleansBothLanguages()
    {
        var tcs = new TaskCompletionSource<bool>();
        var thread = new Thread(() =>
        {
            try
            {
                var vm = new MainViewModel();
                vm.Slides[0].Lang1Text = "1. ദൈവം നല്ലവൻ;";
                vm.Slides[0].Lang2Text = "1. Daivam nalla-van (2);";

                vm.CleanAllSlidesCommand.Execute(null);

                Assert.Equal("ദൈവം നല്ലവൻ", vm.Slides[0].Lang1Text);
                Assert.Equal("Daivam nalla-van (2)", vm.Slides[0].Lang2Text);

                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(await tcs.Task);
    }

    [Fact]
    public void SongLibraryDbService_IsSongInLibrary_MatchesByTitleSecondaryTitleAndManglishTitle()
    {
        string dbPath = Path.Combine(Path.GetTempPath(), $"lib_match_{Guid.NewGuid():N}.db");
        try
        {
            using var lib = new SongLibraryDbService(dbPath);
            lib.SaveSong(new SongProject
            {
                Title = "ദൈവം നല്ലവൻ",
                SongNumber = "42",
                ManglishTitle = "Daivam Nallavan",
                LanguageMode = LanguageMode.Dual
            });
            lib.SaveSong(new SongProject
            {
                Title = "Amazing Grace",
                LanguageMode = LanguageMode.Single
            });

            var index = lib.BuildNormalizedTitleIndex();

            // Exact primary title match
            Assert.True(SongLibraryDbService.IsSongInLibrary(
                new SongDbSongSummary("1", "ദൈവം  നല്ലവൻ", "Daivam Nallavan", null, "42"), index));

            // Match via SecondaryTitle / ManglishTitle (case-insensitive)
            Assert.True(SongLibraryDbService.IsSongInLibrary(
                new SongDbSongSummary("2", "Different Primary", "daivam nallavan", null, "42"), index));

            // Match single-language title
            Assert.True(SongLibraryDbService.IsSongInLibrary(
                new SongDbSongSummary("3", "amazing grace"), index));

            // Non-matching song
            Assert.False(SongLibraryDbService.IsSongInLibrary(
                new SongDbSongSummary("4", "How Great Thou Art", null, null, "42"), index));
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            try { if (File.Exists(dbPath)) File.Delete(dbPath); } catch { }
        }
    }
}
