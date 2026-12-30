using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Kitsune.App.Controls;

/// <summary>
/// Renders sharp editorial text with explicit CSS-like letter-spacing (em units) and optional uppercase conversion.
/// </summary>
public sealed class TrackedText : FrameworkElement
{
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            string.Empty,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty UppercaseProperty = DependencyProperty.Register(
        nameof(Uppercase),
        typeof(bool),
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            true,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty LetterSpacingEmProperty = DependencyProperty.Register(
        nameof(LetterSpacingEm),
        typeof(double),
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            0.08,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontFamilyProperty = TextElement.FontFamilyProperty.AddOwner(
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            new FontFamily("Segoe UI Variable Text, Microsoft JhengHei UI, Segoe UI"),
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontSizeProperty = TextElement.FontSizeProperty.AddOwner(
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            10.0,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FontWeightProperty = TextElement.FontWeightProperty.AddOwner(
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            FontWeights.SemiBold,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(TrackedText),
        new FrameworkPropertyMetadata(
            Brushes.White,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public TrackedText()
    {
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool Uppercase
    {
        get => (bool)GetValue(UppercaseProperty);
        set => SetValue(UppercaseProperty, value);
    }

    public double LetterSpacingEm
    {
        get => (double)GetValue(LetterSpacingEmProperty);
        set => SetValue(LetterSpacingEmProperty, value);
    }

    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }

    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var glyphs = BuildGlyphs();
        if (glyphs.Count == 0)
        {
            return new Size(0, Math.Ceiling(FontSize * 1.25));
        }

        double tracking = FontSize * LetterSpacingEm;
        double width = 0;
        double height = 0;

        for (int i = 0; i < glyphs.Count; i++)
        {
            width += glyphs[i].WidthIncludingTrailingWhitespace;
            if (i < glyphs.Count - 1)
            {
                width += tracking;
            }
            if (glyphs[i].Height > height)
            {
                height = glyphs[i].Height;
            }
        }

        return new Size(Math.Ceiling(width), Math.Ceiling(height));
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        var glyphs = BuildGlyphs();
        if (glyphs.Count == 0) return;

        double tracking = FontSize * LetterSpacingEm;
        double x = 0;

        for (int i = 0; i < glyphs.Count; i++)
        {
            var ft = glyphs[i];
            double y = Math.Max(0, (ActualHeight - ft.Height) * 0.5);
            drawingContext.DrawText(ft, new Point(x, y));
            x += ft.WidthIncludingTrailingWhitespace + tracking;
        }
    }

    private List<FormattedText> BuildGlyphs()
    {
        var raw = Text;
        if (string.IsNullOrEmpty(raw))
        {
            return new List<FormattedText>(0);
        }

        string display = Uppercase ? raw.ToUpperInvariant() : raw;
        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double fontSize = Math.Max(1.0, FontSize);
        var typeface = new Typeface(FontFamily, FontStyles.Normal, FontWeight, FontStretches.Normal);
        var brush = Foreground ?? Brushes.White;

        var result = new List<FormattedText>(display.Length);
        var enumerator = StringInfo.GetTextElementEnumerator(display);
        while (enumerator.MoveNext())
        {
            string element = enumerator.GetTextElement();
            var ft = new FormattedText(
                element,
                CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight,
                typeface,
                fontSize,
                brush,
                pixelsPerDip);
            result.Add(ft);
        }

        return result;
    }
}
