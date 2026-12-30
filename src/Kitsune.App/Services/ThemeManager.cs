using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace Kitsune.App.Services;

public sealed record ThemeTonePreset(
    string Id,
    string Name,
    string PrimaryBgHex,
    string SecondarySurfaceHex,
    string SelectedRowHex);

public sealed record ButtonAccentPreset(
    string Id,
    string Name,
    string PrimaryFillHex,
    string PrimaryHoverHex,
    string PrimaryForegroundHex);

public static class ThemeManager
{
    public const string CustomId = "custom";

    // Swiss Editorial Dark Monochrome flat solid tone presets (zero gradients, zero translucency).
    public static IReadOnlyList<ThemeTonePreset> TonePresets { get; } = new[]
    {
        new ThemeTonePreset("swiss",    "瑞士極簡黑", "#0A0A0A", "#121216", "#202028"),
        new ThemeTonePreset("ink",      "純黑深墨",   "#050505", "#0E0E10", "#1A1A1F"),
        new ThemeTonePreset("graphite", "石墨鉛灰",   "#0E0E11", "#16161B", "#25252E"),
        new ThemeTonePreset("paper",    "暖調紙墨",   "#0C0B0A", "#151412", "#24221F"),
        new ThemeTonePreset("zinc",     "冷調鋅黑",   "#090A0C", "#111317", "#1E2128")
    };

    // High-contrast flat editorial CTA presets (zero gradients, zero neon glow).
    public static IReadOnlyList<ButtonAccentPreset> AccentPresets { get; } = new[]
    {
        new ButtonAccentPreset("monochrome", "純白反白", "#FAFAFA", "#D4D4D8", "#0A0A0A"),
        new ButtonAccentPreset("silver",     "銀灰鉛字", "#E4E4E7", "#D4D4D8", "#0A0A0A"),
        new ButtonAccentPreset("ivory",      "象牙紙白", "#F5F5F0", "#E2E2DC", "#0A0A0A"),
        new ButtonAccentPreset("platinum",   "冷白鉑金", "#F1F5F9", "#CBD5E1", "#0A0A0A")
    };

    public static void ApplyTheme(AppSettings settings)
    {
        if (Application.Current is null) return;
        var res = Application.Current.Resources;

        // 1. Resolve Flat Solid Base Surfaces (no gradients, no glass alpha)
        Color bgPrimary, surfaceSecondary, surfaceSelected;
        if (settings.ThemeToneId == CustomId && TryParseHexColor(settings.CustomBaseHex, out var baseCol))
        {
            bgPrimary = Color.FromRgb(baseCol.R, baseCol.G, baseCol.B);
            surfaceSecondary = OffsetLuminance(bgPrimary, 9);
            surfaceSelected = OffsetLuminance(bgPrimary, 23);
        }
        else
        {
            var tone = TonePresets.FirstOrDefault(p => p.Id == settings.ThemeToneId) ?? TonePresets[0];
            bgPrimary = ParseOrDefault(tone.PrimaryBgHex, Color.FromRgb(0x0A, 0x0A, 0x0A));
            surfaceSecondary = ParseOrDefault(tone.SecondarySurfaceHex, Color.FromRgb(0x12, 0x12, 0x16));
            surfaceSelected = ParseOrDefault(tone.SelectedRowHex, Color.FromRgb(0x20, 0x20, 0x28));
        }

        // 2. Resolve Flat High-Contrast Primary CTA Colors
        Color ctaFill, ctaHover, ctaFg;
        if (settings.ButtonAccentId == CustomId && TryParseHexColor(settings.CustomButtonStartHex, out var customCta))
        {
            ctaFill = Color.FromRgb(customCta.R, customCta.G, customCta.B);
            double luma = 0.2126 * ctaFill.R + 0.7152 * ctaFill.G + 0.0722 * ctaFill.B;
            ctaFg = luma >= 140 ? Color.FromRgb(0x0A, 0x0A, 0x0A) : Color.FromRgb(0xFA, 0xFA, 0xFA);
            ctaHover = luma >= 140 ? Blend(ctaFill, Color.FromRgb(0x0A, 0x0A, 0x0A), 0.16) : Blend(ctaFill, Colors.White, 0.16);
        }
        else
        {
            var accent = AccentPresets.FirstOrDefault(p => p.Id == settings.ButtonAccentId) ?? AccentPresets[0];
            ctaFill = ParseOrDefault(accent.PrimaryFillHex, Color.FromRgb(0xFA, 0xFA, 0xFA));
            ctaHover = ParseOrDefault(accent.PrimaryHoverHex, Color.FromRgb(0xD4, 0xD4, 0xD8));
            ctaFg = ParseOrDefault(accent.PrimaryForegroundHex, Color.FromRgb(0x0A, 0x0A, 0x0A));
        }

        var bgBrush = FreezeBrush(bgPrimary);
        var surfaceBrush = FreezeBrush(surfaceSecondary);
        var selectedBrush = FreezeBrush(surfaceSelected);
        var ctaFillBrush = FreezeBrush(ctaFill);
        var ctaHoverBrush = FreezeBrush(ctaHover);
        var ctaFgBrush = FreezeBrush(ctaFg);

        res["WindowBackgroundBrush"] = bgBrush;
        res["BgObsidianBrush"] = bgBrush;
        res["BgPrimaryBrush"] = bgBrush;

        res["AmbientGlowTopLeft"] = Brushes.Transparent;
        res["AmbientGlowBottomRight"] = Brushes.Transparent;

        res["SurfaceSecondaryBrush"] = surfaceBrush;
        res["GlassPanelBrush"] = surfaceBrush;
        res["GlassPanelElevatedBrush"] = surfaceBrush;
        res["GlassCardBrush"] = surfaceBrush;
        res["CardSurfaceBrush"] = surfaceBrush;

        res["SurfaceSelectedBrush"] = selectedBrush;
        res["GlassCardHoverBrush"] = selectedBrush;

        res["PrimaryCtaBgBrush"] = ctaFillBrush;
        res["PrimaryCtaFgBrush"] = ctaFgBrush;
        res["PrimaryGradientBrush"] = ctaFillBrush;
        res["PrimaryGradientHoverBrush"] = ctaHoverBrush;
        res["SliderActiveFillBrush"] = ctaFillBrush;

        res["AccentCyanBrush"] = ctaFillBrush;
        res["AccentVioletBrush"] = FreezeBrush(Color.FromRgb(0xD4, 0xD4, 0xD8));
        res["AccentGlow"] = null;
    }

    public static bool TryParseHexColor(string? hex, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(hex)) return false;

        var clean = hex.Trim().TrimStart('#');
        if (clean.Length == 6 &&
            byte.TryParse(clean.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) &&
            byte.TryParse(clean.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) &&
            byte.TryParse(clean.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
        {
            color = Color.FromRgb(r, g, b);
            return true;
        }

        if (clean.Length == 8 &&
            byte.TryParse(clean.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var a) &&
            byte.TryParse(clean.AsSpan(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r8) &&
            byte.TryParse(clean.AsSpan(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g8) &&
            byte.TryParse(clean.AsSpan(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b8))
        {
            color = Color.FromArgb(a, r8, g8, b8);
            return true;
        }

        return false;
    }

    public static string ColorToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    private static Color ParseOrDefault(string hex, Color fallback) =>
        TryParseHexColor(hex, out var c) ? c : fallback;

    private static SolidColorBrush FreezeBrush(Color c)
    {
        var brush = new SolidColorBrush(c);
        brush.Freeze();
        return brush;
    }

    private static Color OffsetLuminance(Color c, int delta)
    {
        byte r = (byte)Math.Clamp(c.R + delta, 0, 255);
        byte g = (byte)Math.Clamp(c.G + delta, 0, 255);
        byte b = (byte)Math.Clamp(c.B + Math.Min(255, delta + 2), 0, 255);
        return Color.FromRgb(r, g, b);
    }

    private static Color Blend(Color a, Color b, double t)
    {
        byte r = (byte)Math.Clamp(Math.Round(a.R + (b.R - a.R) * t), 0, 255);
        byte g = (byte)Math.Clamp(Math.Round(a.G + (b.G - a.G) * t), 0, 255);
        byte bl = (byte)Math.Clamp(Math.Round(a.B + (b.B - a.B) * t), 0, 255);
        return Color.FromRgb(r, g, bl);
    }
}
