using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Viernes.App.Presentation;
using Viernes.Core.Assistant;

namespace Viernes.App.Controls;

/// <summary>
/// Always happy pixel-matrix face from the app logo that shows the assistant state: it breathes and blinks
/// at random, moves its mouth while responding, twinkles its sparkles while thinking and changes color
/// with the state, and while the microphone picks up speech. Honors the Windows "show animations" setting.
/// </summary>
public partial class AssistantFace
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State),
        typeof(AssistantState),
        typeof(AssistantFace),
        new PropertyMetadata(AssistantState.Idle, (face, _) => ((AssistantFace)face).ApplyState()));

    public static readonly DependencyProperty IsHearingVoiceProperty = DependencyProperty.Register(
        nameof(IsHearingVoice),
        typeof(bool),
        typeof(AssistantFace),
        new PropertyMetadata(false, (face, _) => ((AssistantFace)face).ApplyColor()));

    private const double Cell = 10, PixelSize = 8.5, PixelCornerRadius = 1;
    private const double LitOpacity = 1, UnlitOpacity = 0;
    private const double DoubleBlinkChance = 0.2;
    private const int SparkleTicks = 4;
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan BlinkLength = TimeSpan.FromMilliseconds(130), DoubleBlinkGap = TimeSpan.FromMilliseconds(260);
    private static readonly Duration ColorTransition = new(TimeSpan.FromMilliseconds(350));

    private readonly Storyboard breathe;
    private readonly Rectangle[,] pixels = new Rectangle[FaceFrames.Rows, FaceFrames.Columns];
    private readonly DispatcherTimer timer = new() { Interval = Tick };

    private DateTime nextBlinkAt, blinkEndsAt;
    private bool pendingSecondBlink;
    private int mouthFrame, tickCount;

    public AssistantFace()
    {
        InitializeComponent();
        breathe = (Storyboard)Resources["BreatheStoryboard"];
        BuildMatrix();
        timer.Tick += (_, _) => Animate();
        Loaded += (_, _) => { ApplyState(); ThemeManager.Changed += OnThemeChanged; };
        Unloaded += (_, _) => { StopAll(); ThemeManager.Changed -= OnThemeChanged; };
    }

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyColor();

    public AssistantState State
    {
        get => (AssistantState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    /// <summary>Current face color, animated with the state, so the text around the face can match it.</summary>
    public SolidColorBrush FaceBrush { get; } = new(Colors.Transparent);

    /// <summary>True while the microphone picks up speech; the face then takes the "hearing" color.</summary>
    public bool IsHearingVoice
    {
        get => (bool)GetValue(IsHearingVoiceProperty);
        set => SetValue(IsHearingVoiceProperty, value);
    }

    private void BuildMatrix()
    {
        var offset = (Cell - PixelSize) / 2;

        for (var row = 0; row < FaceFrames.Rows; row++)
        {
            for (var column = 0; column < FaceFrames.Columns; column++)
            {
                var pixel = new Rectangle
                {
                    Width = PixelSize,
                    Height = PixelSize,
                    RadiusX = PixelCornerRadius,
                    RadiusY = PixelCornerRadius,
                    Fill = FaceBrush,
                    Opacity = UnlitOpacity,
                };
                Canvas.SetLeft(pixel, column * Cell + offset);
                Canvas.SetTop(pixel, row * Cell + offset);
                Matrix.Children.Add(pixel);
                pixels[row, column] = pixel;
            }
        }

        Render(eyesClosed: false, mouth: 0, sparkPhase: null);
    }

    private void ApplyState()
    {
        if (!IsLoaded)
        {
            return;
        }

        ApplyColor();
        StopAll();
        mouthFrame = 0;
        Render(eyesClosed: false, mouth: 0, sparkPhase: null);

        if (!SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        breathe.Begin(this, isControllable: true);
        ScheduleBlink(DateTime.UtcNow);
        timer.Start();
    }

    private void Animate()
    {
        var now = DateTime.UtcNow;
        tickCount++;

        if (now >= nextBlinkAt && now >= blinkEndsAt)
        {
            blinkEndsAt = now + BlinkLength;

            if (!pendingSecondBlink && Random.Shared.NextDouble() < DoubleBlinkChance)
            {
                pendingSecondBlink = true;
                nextBlinkAt = now + DoubleBlinkGap;
            }
            else
            {
                ScheduleBlink(now);
            }
        }

        if (State == AssistantState.Responding)
        {
            // Never repeat a frame twice in a row so the mouth keeps visibly moving.
            mouthFrame = (mouthFrame + Random.Shared.Next(1, FaceFrames.MouthCount)) % FaceFrames.MouthCount;
        }

        bool? sparkPhase = State == AssistantState.Thinking ? tickCount / SparkleTicks % 2 == 0 : null;
        Render(eyesClosed: now < blinkEndsAt, mouth: mouthFrame, sparkPhase);
    }

    private void ScheduleBlink(DateTime now)
    {
        pendingSecondBlink = false;
        nextBlinkAt = now + TimeSpan.FromMilliseconds(Random.Shared.Next(2500, 6000));
    }

    /// <summary>Lights the pixels of one frame; <paramref name="sparkPhase"/> null shows both sparkles.</summary>
    private void Render(bool eyesClosed, int mouth, bool? sparkPhase)
    {
        var lit = FaceFrames.Compose(eyesClosed, mouth, sparkPhase);

        for (var row = 0; row < FaceFrames.Rows; row++)
        {
            for (var column = 0; column < FaceFrames.Columns; column++)
            {
                pixels[row, column].Opacity = lit[row, column] ? LitOpacity : UnlitOpacity;
            }
        }
    }

    private void StopAll()
    {
        timer.Stop();
        breathe.Stop(this);
    }

    private void ApplyColor()
    {
        if (!IsLoaded)
        {
            return;
        }

        var key = IsHearingVoice && State is AssistantState.Idle or AssistantState.Listening ? "HearingColor" : State switch
        {
            AssistantState.Thinking => "ThinkingColor",
            AssistantState.Responding => "RespondingColor",
            AssistantState.Error => "DangerColor",
            _ => "AccentColor",
        };
        var color = (Color)FindResource(key);
        FaceBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, ColorTransition));
        PixelGlow.BeginAnimation(DropShadowEffect.ColorProperty, new ColorAnimation(color, ColorTransition));
    }
}
