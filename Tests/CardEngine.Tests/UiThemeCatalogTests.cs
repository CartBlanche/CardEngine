namespace CardEngine.Tests
{
    [Collection("UiThemeCatalog")] // the catalog is static, so these tests must not run in parallel with each other
    public class UiThemeCatalogTests
    {
        [Fact]
        public void VelvetNoir_BuiltIn_HasIdAndTableArt()
        {
            Assert.Equal(UiTheme.VelvetNoirId, UiTheme.VelvetNoir.Id);
            Assert.Equal("Images/Themes/VelvetNoir/table", UiTheme.VelvetNoir.TableTexture);
        }

        private static UiTheme Make(string id) => new UiTheme(id, "Name_" + id, UiPalette.Classic);

        [Fact]
        public void Classic_IsAlwaysThere_AndIsTheDefault()
        {
            Assert.True(UiThemeCatalog.Contains(UiTheme.ClassicId));
            Assert.Same(UiTheme.Classic, UiThemeCatalog.Get(UiTheme.ClassicId));
            Assert.Null(UiTheme.Classic.FontSet);
            Assert.Null(UiTheme.Classic.TableTexture);
            Assert.Null(UiTheme.Classic.RingTexture);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("NoSuchTheme")]
        public void UnknownIds_FallBackToClassic(string id)
        {
            Assert.Same(UiTheme.Classic, UiThemeCatalog.Get(id));
        }

        [Fact]
        public void Register_AddsAThemeAfterClassic_AndLookupIgnoresCase()
        {
            var t = Make("TestVelvet");
            UiThemeCatalog.Register(t);
            Assert.Same(t, UiThemeCatalog.Get("testvelvet"));
            Assert.Same(UiTheme.Classic, UiThemeCatalog.All[0]);
            Assert.Contains(t, UiThemeCatalog.All);
        }

        [Fact]
        public void ResolveTableTexture_UsesTheThemesOwn_OrTheFallback()
        {
            Assert.Equal("Images/UI/table", UiTheme.Classic.ResolveTableTexture("Images/UI/table"));
            var t = new UiTheme("TestTable", "k", UiPalette.Classic, tableTexture: "Images/Themes/X/table");
            Assert.Equal("Images/Themes/X/table", t.ResolveTableTexture("Images/UI/table"));
        }

        [Fact]
        public void Register_SameIdReplaces_WithoutDuplicating()
        {
            UiThemeCatalog.Register(Make("TestDup"));
            var second = Make("TestDup");
            UiThemeCatalog.Register(second);
            Assert.Same(second, UiThemeCatalog.Get("TestDup"));
            Assert.Single(UiThemeCatalog.All, x => x.Id == "TestDup");
        }

        [Fact]
        public void Register_CannotReplaceClassic()
        {
            UiThemeCatalog.Register(Make("Classic"));
            Assert.Same(UiTheme.Classic, UiThemeCatalog.Get("Classic"));
        }

        [Fact]
        public void Select_SetsCurrent_AndUnknownGoesBackToClassic()
        {
            var t = Make("TestSelect");
            UiThemeCatalog.Register(t);
            Assert.Same(t, UiThemeCatalog.Select("TestSelect"));
            Assert.Same(t, UiThemeCatalog.Current);
            Assert.Same(UiTheme.Classic, UiThemeCatalog.Select("gone"));
            Assert.Same(UiTheme.Classic, UiThemeCatalog.Current);
        }
    }
}

namespace CardEngine.Tests
{
    /// <summary>The Classic palette must equal the colors the games used before themes, so adopting it changes nothing on screen.</summary>
    public class UiPaletteClassicTests
    {
        [Fact]
        public void Classic_MatchesTheOriginalHardCodedColors()
        {
            UiPalette p = UiPalette.Classic;
            Assert.Equal(Color.Yellow, p.Accent);       // lobby and browser headings
            Assert.Equal(Color.LightGreen, p.Good);     // browser status line
            Assert.Equal(Color.Gray, p.Muted);          // browser refresh timer
            Assert.Equal(Color.Gold, p.Highlight);      // menu selection border, settings headings, text backgrounds
            Assert.Equal(Color.Red, p.Active);          // active player's hand value
            Assert.Equal(Color.Yellow, p.NpcName);      // seat caption of an NPC
            Assert.Equal(Color.Cyan, p.HumanName);      // seat caption of a human
            Assert.Equal(Color.LightGreen, p.HostName); // seat caption of the host
            Assert.Equal(Color.White, p.Ring);          // bet ring tint
        }
    }
}

namespace CardEngine.Tests
{
    [Collection("UiThemeCatalog")]
    public class UiThemeCatalogDefaultTests
    {
        [Fact]
        public void SetDefault_ChangesTheFallback_AndRetiresClassicFromThePicker()
        {
            try
            {
                var velvet = new UiTheme("TestDefaultVelvet", "k", UiPalette.Classic);
                UiThemeCatalog.Register(velvet);
                Assert.Contains(UiTheme.Classic, UiThemeCatalog.Selectable);

                UiThemeCatalog.SetDefault("TestDefaultVelvet");

                Assert.Same(velvet, UiThemeCatalog.Get("NoSuchTheme"));
                Assert.Same(velvet, UiThemeCatalog.Get(null));
                Assert.DoesNotContain(UiTheme.Classic, UiThemeCatalog.Selectable);
                Assert.Contains(velvet, UiThemeCatalog.Selectable);
                Assert.True(UiThemeCatalog.Contains(UiTheme.ClassicId), "Classic stays registered for games that still use it");
            }
            finally
            {
                UiThemeCatalog.SetDefault(UiTheme.ClassicId);
            }
        }

        [Fact]
        public void SetDefault_IgnoresAnUnregisteredId()
        {
            UiThemeCatalog.SetDefault("NotRegisteredAnywhere");
            Assert.Same(UiTheme.Classic, UiThemeCatalog.Get("NoSuchTheme"));
        }
    }
}
