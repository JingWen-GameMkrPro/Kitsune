using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Kitsune.App.Helpers;
using Kitsune.App.Services;

namespace Kitsune.App.Views;

public partial class ThemeSettingsWindow : Window
{
    private readonly AppSettings _settings;
    private bool _suppressEvents;

    public ThemeSettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        WindowBackdropHelper.ApplyDarkGlassFrame(this, isDialog: true);
        _settings = settings;

        BuildPresetButtons();
        SyncControlsFromSettings();
    }

    private void BuildPresetButtons()
    {
        TonePresetsPanel.Children.Clear();
        foreach (var preset in ThemeManager.TonePresets)
        {
            var swatchColor = ThemeManager.TryParseHexColor(preset.PrimaryBgHex, out var c) ? c : Colors.Black;
            var btn = CreatePresetChip(
                preset.Id,
                preset.Name,
                new SolidColorBrush(swatchColor),
                () =>
                {
                    _settings.ThemeToneId = preset.Id;
                    _settings.CustomBaseHex = preset.PrimaryBgHex;
                    ApplyAndPersist(refreshControls: true);
                });
            TonePresetsPanel.Children.Add(btn);
        }

        AccentPresetsPanel.Children.Clear();
        foreach (var preset in ThemeManager.AccentPresets)
        {
            var fillCol = ThemeManager.TryParseHexColor(preset.PrimaryFillHex, out var sc) ? sc : Colors.White;
            var btn = CreatePresetChip(
                preset.Id,
                preset.Name,
                new SolidColorBrush(fillCol),
                () =>
                {
                    _settings.ButtonAccentId = preset.Id;
                    _settings.CustomButtonStartHex = preset.PrimaryFillHex;
                    _settings.CustomButtonEndHex = preset.PrimaryFillHex;
                    ApplyAndPersist(refreshControls: true);
                });
            AccentPresetsPanel.Children.Add(btn);
        }
    }

    private Button CreatePresetChip(string presetId, string label, Brush swatch, Action onClick)
    {
        var activeBar = new Rectangle
        {
            Width = 3,
            Fill = Brushes.Transparent,
            Margin = new Thickness(0, 0, 8, 0)
        };

        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        panel.Children.Add(activeBar);
        panel.Children.Add(new Border
        {
            Width = 14,
            Height = 14,
            CornerRadius = new CornerRadius(0),
            Background = swatch,
            BorderBrush = (Brush)FindResource("BorderFloatingBrush"),
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 7, 0),
            VerticalAlignment = VerticalAlignment.Center
        });
        panel.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center
        });

        var btn = new Button
        {
            Style = (Style)FindResource("GlassButtonStyle"),
            Content = panel,
            Tag = presetId,
            Margin = new Thickness(0, 0, 7, 7),
            Padding = new Thickness(0, 6, 10, 6)
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private void SyncControlsFromSettings()
    {
        _suppressEvents = true;
        try
        {
            if (ThemeManager.TryParseHexColor(_settings.CustomBaseHex, out var baseCol))
            {
                BaseRSlider.Value = Math.Min(baseCol.R, (byte)64);
                BaseGSlider.Value = Math.Min(baseCol.G, (byte)64);
                BaseBSlider.Value = Math.Min(baseCol.B, (byte)64);
                CustomBaseHexBox.Text = ThemeManager.ColorToHex(baseCol);
                BaseSwatch.Background = new SolidColorBrush(baseCol);
            }

            if (ThemeManager.TryParseHexColor(_settings.CustomButtonStartHex, out var startCol))
            {
                StartRSlider.Value = startCol.R;
                StartGSlider.Value = startCol.G;
                StartBSlider.Value = startCol.B;
                CustomStartHexBox.Text = ThemeManager.ColorToHex(startCol);
                StartSwatch.Background = new SolidColorBrush(startCol);
            }

            HighlightActivePresetChips();
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private void HighlightActivePresetChips()
    {
        var activeBorder = (Brush)FindResource("TextPrimaryBrush");
        var normalBorder = (Brush)FindResource("BorderStandardBrush");
        var selectedBg = (Brush)FindResource("SurfaceSelectedBrush");
        var normalBg = (Brush)FindResource("GlassPanelBrush");

        UpdateChipGroup(TonePresetsPanel, _settings.ThemeToneId, activeBorder, normalBorder, selectedBg, normalBg);
        UpdateChipGroup(AccentPresetsPanel, _settings.ButtonAccentId, activeBorder, normalBorder, selectedBg, normalBg);
    }

    private static void UpdateChipGroup(
        Panel container,
        string activeId,
        Brush activeBorder,
        Brush normalBorder,
        Brush selectedBg,
        Brush normalBg)
    {
        foreach (var child in container.Children.OfType<Button>())
        {
            bool active = string.Equals(child.Tag as string, activeId, StringComparison.Ordinal);
            child.BorderBrush = active ? activeBorder : normalBorder;
            child.Background = active ? selectedBg : normalBg;
            if (child.Content is StackPanel { Children.Count: > 0 } sp && sp.Children[0] is Rectangle bar)
            {
                bar.Fill = active ? activeBorder : Brushes.Transparent;
            }
        }
    }

    private void OnBaseRgbChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressEvents) return;
        var c = Color.FromRgb((byte)BaseRSlider.Value, (byte)BaseGSlider.Value, (byte)BaseBSlider.Value);
        _settings.ThemeToneId = ThemeManager.CustomId;
        _settings.CustomBaseHex = ThemeManager.ColorToHex(c);
        ApplyAndPersist(refreshControls: true);
    }

    private void OnStartRgbChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressEvents) return;
        var c = Color.FromRgb((byte)StartRSlider.Value, (byte)StartGSlider.Value, (byte)StartBSlider.Value);
        _settings.ButtonAccentId = ThemeManager.CustomId;
        _settings.CustomButtonStartHex = ThemeManager.ColorToHex(c);
        _settings.CustomButtonEndHex = _settings.CustomButtonStartHex;
        ApplyAndPersist(refreshControls: true);
    }

    private void OnCustomHexChanged(object sender, TextChangedEventArgs e)
    {
        if (_suppressEvents) return;
        if (sender is not TextBox box) return;
        if (!ThemeManager.TryParseHexColor(box.Text, out var col)) return;

        _suppressEvents = true;
        try
        {
            if (box == CustomBaseHexBox)
            {
                _settings.ThemeToneId = ThemeManager.CustomId;
                _settings.CustomBaseHex = ThemeManager.ColorToHex(col);
                BaseRSlider.Value = Math.Min(col.R, (byte)64);
                BaseGSlider.Value = Math.Min(col.G, (byte)64);
                BaseBSlider.Value = Math.Min(col.B, (byte)64);
                BaseSwatch.Background = new SolidColorBrush(col);
            }
            else if (box == CustomStartHexBox)
            {
                _settings.ButtonAccentId = ThemeManager.CustomId;
                _settings.CustomButtonStartHex = ThemeManager.ColorToHex(col);
                _settings.CustomButtonEndHex = _settings.CustomButtonStartHex;
                StartRSlider.Value = col.R;
                StartGSlider.Value = col.G;
                StartBSlider.Value = col.B;
                StartSwatch.Background = new SolidColorBrush(col);
            }

            ThemeManager.ApplyTheme(_settings);
            AppSettingsService.Save(_settings);
            HighlightActivePresetChips();
        }
        finally
        {
            _suppressEvents = false;
        }
    }

    private void OnResetDefaultClick(object sender, RoutedEventArgs e)
    {
        _settings.ThemeToneId = "swiss";
        _settings.CustomBaseHex = "#0A0A0A";
        _settings.ButtonAccentId = "monochrome";
        _settings.CustomButtonStartHex = "#FAFAFA";
        _settings.CustomButtonEndHex = "#FAFAFA";
        ApplyAndPersist(refreshControls: true);
    }

    private void ApplyAndPersist(bool refreshControls)
    {
        ThemeManager.ApplyTheme(_settings);
        AppSettingsService.Save(_settings);
        if (refreshControls)
        {
            SyncControlsFromSettings();
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
