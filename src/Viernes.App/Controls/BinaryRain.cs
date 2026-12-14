using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Viernes.App.Presentation;

namespace Viernes.App.Controls;

/// <summary>
/// Decorative background of falling 0s and 1s in the accent color. Meant to be drawn very faint (low Opacity) so it
/// never competes with the content. It ignores the mouse, follows the theme, pauses while hidden and stays still when
/// Windows "show animations" is off.
/// </summary>
public sealed class BinaryRain : FrameworkElement
{
    private const double Cell = 20;
    private const double FontSize = 22;
    private const int TrailLength = 14;
    private const int Levels = 7;
    private const double MinSpeed = 0.25, MaxSpeed = 0.9;
    private const double FlipChance = 0.02;

    private readonly DispatcherTimer timer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(90) };
    private readonly Random random = new();
    private readonly FormattedText[,] glyphs = new FormattedText[2, Levels];

    private double[] heads = [];
    private double[] speeds = [];
    private bool[,] digits = new bool[0, 0];
    private int columns, rows;
    private bool hasGlyphs;

    public BinaryRain()
    {
        IsHitTestVisible = false;
        Focusable = false;
        timer.Tick += (_, _) => Step();
        Loaded += (_, _) => { ThemeManager.Changed += OnThemeChanged; BuildGlyphs(); UpdateTimer(); };
        Unloaded += (_, _) => { ThemeManager.Changed -= OnThemeChanged; timer.Stop(); };
        IsVisibleChanged += (_, _) => UpdateTimer();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        columns = (int)Math.Ceiling(sizeInfo.NewSize.Width / Cell);
        rows = (int)Math.Ceiling(sizeInfo.NewSize.Height / Cell);
        digits = new bool[columns, rows];
        heads = new double[columns];
        speeds = new double[columns];

        for (var column = 0; column < columns; column++)
        {
            for (var row = 0; row < rows; row++)
            {
                digits[column, row] = random.Next(2) == 1;
            }

            // Spread the start over the whole height so the rain is already falling when the window opens.
            heads[column] = random.Next(-rows, rows);
            speeds[column] = MinSpeed + random.NextDouble() * (MaxSpeed - MinSpeed);
        }

        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        if (!hasGlyphs)
        {
            return;
        }

        for (var column = 0; column < columns; column++)
        {
            var head = (int)heads[column];

            for (var step = 0; step < TrailLength; step++)
            {
                var row = head - step;

                if (row >= 0 && row < rows)
                {
                    var glyph = glyphs[digits[column, row] ? 1 : 0, step * Levels / TrailLength];
                    drawingContext.DrawText(glyph, new Point(column * Cell, row * Cell));
                }
            }
        }
    }

    private void Step()
    {
        for (var column = 0; column < columns; column++)
        {
            heads[column] += speeds[column];

            if (heads[column] - TrailLength > rows)
            {
                heads[column] = -random.Next(0, rows / 2 + 1);
                speeds[column] = MinSpeed + random.NextDouble() * (MaxSpeed - MinSpeed);
            }

            for (var row = 0; row < rows; row++)
            {
                if (random.NextDouble() < FlipChance)
                {
                    digits[column, row] = !digits[column, row];
                }
            }
        }

        InvalidateVisual();
    }

    private void UpdateTimer()
    {
        if (IsLoaded && IsVisible && SystemParameters.ClientAreaAnimation)
        {
            timer.Start();
        }
        else
        {
            timer.Stop();
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        BuildGlyphs();
        InvalidateVisual();
    }

    /// <summary>One cached text per digit and trail level: the head is brightest and the tail fades out.</summary>
    private void BuildGlyphs()
    {
        var color = TryFindResource("AccentColor") is Color accent ? accent : Colors.Cyan;
        var font = TryFindResource("RainFont") as FontFamily ?? new FontFamily("Consolas");
        var typeface = new Typeface(font, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;

        for (var level = 0; level < Levels; level++)
        {
            var brush = new SolidColorBrush(Color.FromArgb((byte)(255 * (Levels - level) / Levels), color.R, color.G, color.B));
            brush.Freeze();

            for (var digit = 0; digit < 2; digit++)
            {
                glyphs[digit, level] = new FormattedText(
                    digit.ToString(CultureInfo.InvariantCulture),
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    typeface,
                    FontSize,
                    brush,
                    pixelsPerDip);
            }
        }

        hasGlyphs = true;
    }
}
