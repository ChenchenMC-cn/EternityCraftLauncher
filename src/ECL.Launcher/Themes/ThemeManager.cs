// SPDX-License-Identifier: MPL-2.0
// Copyright (c) 2026 ChenchenMC <https://github.com/ChenchenMC-cn/EternityCraftLauncher>
using System.Windows;
using System.Windows.Media;

namespace ECL.Themes;

public enum ThemeFamily
{
    Original = 0,   // 原版风：当前深色
    Acrylic = 1,    // 亚克力 + 毛玻璃 + 半透明（Win10 1803+）
    Windows = 2,    // Windows 风浅色（设置页那种）
    Glass = 3       // 实验：液态玻璃（白玻璃卡片 + 顶部高光 + 更透的窗口）
}

public enum ThemeAccent
{
    Green = 0,
    Blue = 1,
    Red = 2,
    White = 3,
    Purple = 4
}

/// <summary>
/// Builds the palette half of the theme. Styles live in Theme.xaml and reference
/// these brushes by key with StaticResource, which is why App.OnStartup merges
/// this dictionary BEFORE Theme.xaml: parse order decides what the styles bind to.
///
/// <para>Three families x five accents, all defined here in one table so a new
/// colour scheme is a data change, not a XAML archaeology trip.</para>
/// </summary>
public static class ThemeManager
{
    public static readonly string[] FamilyLabels = { "原版风", "毛玻璃", "Windows 风", "实验：液态玻璃" };
    public static readonly string[] AccentLabels = { "绿色", "蓝色", "红色", "白色", "紫色" };
    public static readonly string[] FamilyIds = { "original", "acrylic", "windows", "glass" };
    public static readonly string[] AccentIds = { "green", "blue", "red", "white", "purple" };

    /// <summary>True for the acrylic family: the window itself becomes translucent.</summary>
    public static bool IsTranslucent(ThemeFamily family) =>
        family is ThemeFamily.Acrylic or ThemeFamily.Glass;

    // ------------------------------------------------------------ parsing ---

    public static ThemeFamily ParseFamily(string? id)
    {
        for (int i = 0; i < FamilyIds.Length; i++)
            if (string.Equals(FamilyIds[i], id, StringComparison.OrdinalIgnoreCase))
                return (ThemeFamily)i;
        // also accept the raw enum names
        return Enum.TryParse(id, ignoreCase: true, out ThemeFamily f) ? f : ThemeFamily.Original;
    }

    public static ThemeAccent ParseAccent(string? id)
    {
        for (int i = 0; i < AccentIds.Length; i++)
            if (string.Equals(AccentIds[i], id, StringComparison.OrdinalIgnoreCase))
                return (ThemeAccent)i;
        return Enum.TryParse(id, ignoreCase: true, out ThemeAccent a) ? a : ThemeAccent.Green;
    }

    /// <summary>Preview colours for the settings page swatches (depend on family).</summary>
    public static string[] AccentSwatches(string family) =>
        AccentSwatches(ParseFamily(family));

    public static string[] AccentSwatches(ThemeFamily family)
    {
        var accents = Accents[family];
        var result = new string[accents.Length];
        for (int i = 0; i < accents.Length; i++)
            result[i] = accents[i].Accent;
        return result;
    }

    // -------------------------------------------------------------- apply ---

    public static void Apply(Application app, string familyId, string accentId, double acrylicOpacity = DefaultAcrylicOpacity) =>
        Apply(app, ParseFamily(familyId), ParseAccent(accentId), acrylicOpacity);

    public static void Apply(Application app, ThemeFamily family, ThemeAccent accent,
        double acrylicOpacity = DefaultAcrylicOpacity, Addons.ThemeSpec? themePack = null)
    {
        // A theme pack always wins over the user's family/accent choice: picking the pack
        // IS the choice. Its colours are applied on top of a complete base palette, so a
        // pack that names three keys still gets sane values for the other forty.
        if (themePack != null)
        {
            family = ParseFamily(themePack.BaseFamily);
            accent = ParseAccent(themePack.BaseAccent);
            acrylicOpacity = themePack.Opacity > 0 ? themePack.Opacity : acrylicOpacity;
        }

        var dict = BuildPalette(family, accent, acrylicOpacity, themePack);
        app.Resources.MergedDictionaries.Insert(0, dict);
    }

    /// <summary>Master opacity of the acrylic family: 1.0 = solid, 0.7 = very glassy.</summary>
    public const double DefaultAcrylicOpacity = 0.95;

    internal static ResourceDictionary BuildPalette(ThemeFamily family, ThemeAccent accent,
        double acrylicOpacity = DefaultAcrylicOpacity, Addons.ThemeSpec? themePack = null)
    {
        // Acrylic surfaces are generated, not tabulated: one master opacity drives every
        // layer, so "还是太透" is a slider instead of another hard-coded guess.
        var surfaces = family switch
        {
            ThemeFamily.Acrylic => AcrylicSurfaces(acrylicOpacity),
            ThemeFamily.Glass => GlassSurfaces(acrylicOpacity),
            _ => Surfaces[family]
        };
        var a = Accents[family][(int)accent];

        var dict = new ResourceDictionary();

        void Brush(string key, string hex)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            dict[key] = new SolidColorBrush(color);
            if (!key.EndsWith("Color", StringComparison.Ordinal))
                dict[key + "Color"] = color;    // some templates want the Color itself
        }

        foreach (var (key, hex) in surfaces)
            Brush(key, key == "BgWindow" ? WindowTint(family, accent, acrylicOpacity) : hex);

        if (family == ThemeFamily.Glass)
        {
            // Glass needs its edges to catch light: a hairline that is bright at the top
            // and fades down is what makes a translucent panel read as a solid object
            // rather than a rectangle of tint.
            // Cards carry a diagonal sheen of their own: the page layer underneath is
            // opaque, so a glow behind it would never be seen. Two stops of white at
            // different alphas is enough to read as a pane of glass.
            // Dark tint, not white: white-at-low-alpha over a dark UI washes the text out
            // (verified on screen). Glass here means "dark pane with a lit edge".
            // Opaque enough that a light wallpaper cannot wash the text out: at ~60% the
            // worst case composite is still a dark surface, so #F4F7FF keeps its contrast.
            // Thin enough that the desktop colour survives (measured against two different
            // backdrops), thick enough that #F4F7FF keeps ~7:1 contrast on the darkest one.
            // Two layers, like a real liquid-glass UI: the window and the page are thin
            // (the desktop shows through), while the panes that carry text stay dark enough
            // for light text. Making everything thin is what washed the subtitles out.
            dict["BgCard"] = GlassFill(0x9B, 0x78);
            dict["BgPanel"] = GlassFill(0x42, 0x26);
            dict["BgCardHover"] = GlassFill(0xA8, 0x88);

            dict["BorderSubtle"] = GlassEdge(0x6E, 0x18);
            dict["BorderStrong"] = GlassEdge(0x8C, 0x28);
            dict["GlassSheen"] = new SolidColorBrush(Color.FromArgb(0x59, 0xFF, 0xFF, 0xFF));
        }

        Brush("Accent", a.Accent);
        Brush("AccentDim", a.Dim);
        Brush("AccentAlt", a.Alt);
        Brush("OnAccent", a.On);
        Brush("AccentTint", a.Tint);
        Brush("Danger", family == ThemeFamily.Windows ? "#C42B1C" : "#FF6B6B");
        Brush("Warn", family == ThemeFamily.Windows ? "#9A6700" : "#F5B942");

        // Accent-tinted halo for the slider thumb (accent at 20%).
        Brush("AccentHalo", WithAlpha(a.Accent, 0x33));

        // WPF interpolates gradient stops in premultiplied alpha, so fading "accent" into
        // "transparent white" produces a white haze. Radial glows need the SAME RGB at
        // alpha 0 — that is what this key is for.
        dict["AccentFadeColor"] = (Color)ColorConverter.ConvertFromString(WithAlpha(a.Accent, 0x00));

        var gradient = new LinearGradientBrush(new GradientStopCollection
        {
            new GradientStop((Color)ColorConverter.ConvertFromString(a.Accent), 0),
            new GradientStop((Color)ColorConverter.ConvertFromString(a.Alt), 1)
        })
        { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        dict["AccentGradient"] = gradient;

        var gradientHover = new LinearGradientBrush(new GradientStopCollection
        {
            new GradientStop((Color)ColorConverter.ConvertFromString(a.HoverA), 0),
            new GradientStop((Color)ColorConverter.ConvertFromString(a.HoverB), 1)
        })
        { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        dict["AccentGradientHover"] = gradientHover;

        // Theme pack last: it overrides whatever it names and leaves the rest intact.
        // Keys are validated as #RRGGBB / #AARRGGBB by the manifest loader.
        if (themePack != null)
        {
            foreach (var (key, hex) in themePack.Colors)
                Brush(key, hex);
        }

        return dict;
    }

    private static string WithAlpha(string hex, byte alpha) =>
        $"#{alpha:X2}{hex.TrimStart('#')}";

    // -------------------------------------------------------------- table ---

    private sealed record AccentSet(string Accent, string Alt, string HoverA, string HoverB,
        string Dim, string Tint, string On);

    /// <summary>Family-independent per-accent sets for the dark families.</summary>
    private static readonly AccentSet[] DarkAccents =
    {
        new("#3DDC97", "#2BB8FF", "#54E8A6", "#54C8FF", "#1F5B45", "#14211C", "#04140D"),
        new("#2BB8FF", "#6E7CFF", "#54C8FF", "#9AA8FF", "#1C4D6E", "#12202B", "#041019"),
        new("#FF6B6B", "#FF9E64", "#FF8585", "#FFB08A", "#6E2525", "#241416", "#1A0505"),
        new("#E9EEF7", "#8A94A8", "#FFFFFF", "#D6DEEB", "#5A6478", "#1C222E", "#0B0E14"),
        new("#B98CFF", "#FF8AD8", "#C9A3FF", "#FFA1E0", "#4E3378", "#1C1629", "#12071F")
    };

    private static readonly AccentSet[] LightAccents =
    {
        new("#0E8A5F", "#37B87F", "#12A06D", "#5BC896", "#B7E4D2", "#E2F3EA", "#FFFFFF"),
        new("#0067C0", "#2E8AE6", "#1B7BD3", "#5FA9E8", "#BFD9F2", "#E3EEF9", "#FFFFFF"),
        new("#D13438", "#F2755F", "#E04A4E", "#F2948A", "#F5C9C9", "#FAE7E7", "#FFFFFF"),
        new("#6E7681", "#9AA2AC", "#7E8791", "#A8B0BA", "#D8DCE1", "#EEF0F2", "#FFFFFF"),
        new("#6B3FBF", "#9B6BE0", "#7C50D0", "#A985E8", "#DCCDF3", "#EEE7F9", "#FFFFFF")
    };

    private static readonly Dictionary<ThemeFamily, AccentSet[]> Accents = new()
    {
        [ThemeFamily.Original] = DarkAccents,
        [ThemeFamily.Acrylic] = DarkAccents,
        [ThemeFamily.Glass] = DarkAccents,
        [ThemeFamily.Windows] = LightAccents
    };

    /// <summary>
    /// Builds the acrylic palette from one master opacity.
    ///
    /// <para>Every layer is "master + offset", so raising the slider lifts the whole
    /// stack together and the cards stay slightly more solid than the window behind
    /// them. Text stays white: the surface is what carries the contrast.</para>
    /// </summary>
    public static (string, string)[] AcrylicSurfaces(double opacity)
    {
        double master = Math.Clamp(opacity, 0.70, 1.00);

        static string Hex(double alpha, string rgb)
        {
            int a = (int)Math.Round(Math.Clamp(alpha, 0.05, 1.00) * 255);
            return "#" + a.ToString("X2") + rgb;
        }

        string A(double offset, string rgb) => Hex(master + offset, rgb);

        return new (string, string)[]
        {
            ("BgWindow", A(0.00, "0B0E14")), ("BgSidebar", A(-0.01, "0E1219")),
            ("BgPanel", A(0.02, "11161F")), ("BgCard", A(0.05, "151A24")),
            ("BgCardHover", A(0.08, "1B2130")), ("BgInput", A(0.06, "0D1119")),
            // Borders keep their own translucency: they read as hairlines, not surfaces.
            ("BorderSubtle", Hex(0.42 + master * 0.18, "262E3C")),
            ("BorderStrong", Hex(0.52 + master * 0.18, "323D52")),
            ("TextPrimary", "#E9EEF7"), ("TextSecondary", "#8A94A8"), ("TextMuted", "#5B6478"),
            ("HoverBg", A(0.08, "1B2230")), ("HoverBgStrong", A(0.10, "232C3C")),
            ("SelectedBg", A(0.06, "16202B")),
            ("BorderHover", Hex(0.55 + master * 0.20, "3A4A63")),
            ("BadgeBg", A(0.06, "1D2431")), ("AvatarBg", A(0.06, "25303F")),
            ("ErrorCardBg", A(0.04, "2A1519")), ("ErrorCardBorder", Hex(0.55 + master * 0.18, "5A2A31")),
            ("ErrorText", "#FFB4B4"),
            ("WarnCardBg", A(0.04, "2A2416")), ("WarnCardBorder", Hex(0.55 + master * 0.18, "5A4A22")),
            ("WarnText", "#F5C877"),
            ("ThumbDot", "#F2F6FC")
        };
    }

    /// <summary>
    /// "Liquid glass": the window goes much more transparent than acrylic so the OS blur
    /// shows through, while surfaces become white-tinted glass instead of dark panels.
    /// Text stays light because the tint is dark at the bottom of every card.
    /// </summary>
    public static (string, string)[] GlassSurfaces(double opacity)
    {
        double master = Math.Clamp(opacity, 0.70, 1.00);

        // The window itself is deliberately below the acrylic floor: glass is the point.
        static string Hex(double alpha, string rgb)
        {
            int a = (int)Math.Round(Math.Clamp(alpha, 0.04, 1.00) * 255);
            return "#" + a.ToString("X2") + rgb;
        }

        // The window is almost clear: acrylic already blurs the desktop, so tint is only
        // needed to keep white text from sitting on white pixels.
        string Win(double offset) => Hex(0.13 + (master - 0.70) * 0.22 + offset, "0B0E14");
        string Glass(double offset) => Hex(0.055 + (master - 0.70) * 0.12 + offset, "FFFFFF");
        string DarkGlass(double offset) => Hex(0.24 + (master - 0.70) * 0.30 + offset, "0D1119");

        return new (string, string)[]
        {
            // The sidebar carries icons with no pane behind them, so it needs more tint than
            // the window itself.
            ("BgWindow", Win(0.00)), ("BgSidebar", Win(0.32)),
            ("BgPanel", DarkGlass(-0.10)), ("BgCard", DarkGlass(-0.06)),
            ("BgCardHover", DarkGlass(0.02)), ("BgInput", DarkGlass(0.02)),
            ("BorderSubtle", Hex(0.30, "FFFFFF")), ("BorderStrong", Hex(0.42, "FFFFFF")),
            // Secondary text has to survive sitting on a translucent pane: the acrylic
            // backdrop varies, so these are brighter than the acrylic family's equivalents.
            ("TextPrimary", "#F7FAFF"), ("TextSecondary", "#D8DEEB"), ("TextMuted", "#B9C2D4"),
            ("HoverBg", Glass(0.08)), ("HoverBgStrong", Glass(0.12)),
            ("SelectedBg", Glass(0.07)),
            ("BorderHover", Hex(0.50, "FFFFFF")),
            ("BadgeBg", Glass(0.08)), ("AvatarBg", Glass(0.10)),
            ("ErrorCardBg", Hex(0.16, "FF6B6B")), ("ErrorCardBorder", Hex(0.42, "FF8F8F")),
            ("ErrorText", "#FFC9C9"),
            ("WarnCardBg", Hex(0.14, "F5B942")), ("WarnCardBorder", Hex(0.40, "F5C877")),
            ("WarnText", "#FFDFA0"),
            ("ThumbDot", "#FFFFFF")
        };
    }

    /// <summary>
    /// Diagonal sheen for glass panels: a dark pane that lightens toward its top-left,
    /// which is what makes a translucent surface read as physical. The bright hairline
    /// comes from <see cref="GlassEdge"/>; this is the pane itself.
    /// </summary>
    private static LinearGradientBrush GlassFill(byte topLeft, byte bottomRight)
    {
        static Color Tint(byte a) => Color.FromArgb(a, 0x16, 0x1B, 0x26);

        var brush = new LinearGradientBrush(new GradientStopCollection
        {
            new GradientStop(Tint(topLeft), 0),
            new GradientStop(Tint(bottomRight), 1)
        }, new Point(0, 0), new Point(0.65, 1));

        brush.Freeze();
        return brush;
    }

    /// <summary>Vertical white gradient used as a glass hairline: bright top, faded bottom.</summary>
    private static LinearGradientBrush GlassEdge(byte top, byte bottom)
    {
        var brush = new LinearGradientBrush(new GradientStopCollection
        {
            new GradientStop(Color.FromArgb(top, 0xFF, 0xFF, 0xFF), 0),
            new GradientStop(Color.FromArgb(bottom, 0xFF, 0xFF, 0xFF), 1)
        }, new Point(0, 0), new Point(0, 1));

        brush.Freeze();
        return brush;
    }

    private static readonly Dictionary<ThemeFamily, (string Key, string Hex)[]> Surfaces = new()
    {
        [ThemeFamily.Original] = new (string, string)[]
        {
            ("BgWindow", "#0B0E14"), ("BgSidebar", "#0E1219"), ("BgPanel", "#11161F"),
            ("BgCard", "#151A24"), ("BgCardHover", "#1B2130"), ("BgInput", "#0D1119"),
            ("BorderSubtle", "#1E2532"), ("BorderStrong", "#2A3446"),
            ("TextPrimary", "#E9EEF7"), ("TextSecondary", "#8A94A8"), ("TextMuted", "#5B6478"),
            ("HoverBg", "#1B2230"), ("HoverBgStrong", "#232C3C"), ("SelectedBg", "#16202B"),
            ("BorderHover", "#33415A"), ("BadgeBg", "#1D2431"), ("AvatarBg", "#25303F"),
            ("ErrorCardBg", "#2A1519"), ("ErrorCardBorder", "#5A2A31"), ("ErrorText", "#FFB4B4"),
            ("WarnCardBg", "#2A2416"), ("WarnCardBorder", "#5A4A22"), ("WarnText", "#F5C877"),
            ("ThumbDot", "#F2F6FC")
        },

        // The acrylic family is generated by AcrylicSurfaces() so the user's opacity
        // setting can drive it; nothing reads this entry.
        [ThemeFamily.Acrylic] = Array.Empty<(string, string)>(),
        [ThemeFamily.Glass] = Array.Empty<(string, string)>(),

        [ThemeFamily.Windows] = new (string, string)[]
        {
            // Filled per-accent below for BgWindow: the Win11 settings look has a
            // faint accent tint on the desktop-level background.
            ("BgWindow", "#F3F3F3"), ("BgSidebar", "#F8F9FA"), ("BgPanel", "#FFFFFF"),
            ("BgCard", "#FFFFFF"), ("BgCardHover", "#F4F6F8"), ("BgInput", "#FFFFFF"),
            ("BorderSubtle", "#E4E6EA"), ("BorderStrong", "#D3D6DC"),
            ("TextPrimary", "#1B1F24"), ("TextSecondary", "#5D6570"), ("TextMuted", "#8B929C"),
            ("HoverBg", "#F1F2F4"), ("HoverBgStrong", "#E9EAEE"), ("SelectedBg", "#ECEDEF"),
            ("BorderHover", "#C4C9D0"), ("BadgeBg", "#EFF1F4"), ("AvatarBg", "#E9EDF3"),
            ("ErrorCardBg", "#FDEDED"), ("ErrorCardBorder", "#F3C8C8"), ("ErrorText", "#B3261E"),
            ("WarnCardBg", "#FDF5E4"), ("WarnCardBorder", "#EFDDB0"), ("WarnText", "#8A6116"),
            ("ThumbDot", "#FFFFFF")
        }
    };

    /// <summary>
    /// Window background for a family. Acrylic is generated from the opacity setting, so
    /// it cannot be read out of the static table -- asking for it used to throw
    /// "Sequence contains no matching element" at start-up.
    /// </summary>
    public static string WindowTint(ThemeFamily family, ThemeAccent accent,
        double acrylicOpacity = DefaultAcrylicOpacity) => family switch
    {
        ThemeFamily.Windows => accent switch
        {
            ThemeAccent.Green => "#EDF5F0",
            ThemeAccent.Blue => "#ECF2F8",
            ThemeAccent.Red => "#F8F0EE",
            ThemeAccent.White => "#F5F5F6",
            _ => "#F2EFF8"
        },
        ThemeFamily.Acrylic => AcrylicSurfaces(acrylicOpacity).First(s => s.Item1 == "BgWindow").Item2,
        ThemeFamily.Glass => GlassSurfaces(acrylicOpacity).First(s => s.Item1 == "BgWindow").Item2,
        _ => Surfaces[family].First(s => s.Key == "BgWindow").Hex
    };
}
