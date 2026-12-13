using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Viernes.Core.Assistant;

namespace Viernes.App.Controls;

/// <summary>
/// Animated orb that shows the assistant state: breathing when idle, rings when listening or answering,
/// an orbiting arc while thinking and red on error. Honors the Windows "show animations" setting.
/// </summary>
public partial class StatusOrb
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State),
        typeof(AssistantState),
        typeof(StatusOrb),
        new PropertyMetadata(AssistantState.Idle, (orb, _) => ((StatusOrb)orb).ApplyState()));

    private const byte GlowAlpha = 0x80;
    private static readonly Duration ColorTransition = new(TimeSpan.FromMilliseconds(350));

    private readonly Storyboard breathe;
    private readonly Storyboard pulse;
    private readonly Storyboard spin;

    public StatusOrb()
    {
        InitializeComponent();
        breathe = (Storyboard)Resources["BreatheStoryboard"];
        pulse = (Storyboard)Resources["PulseStoryboard"];
        spin = (Storyboard)Resources["SpinStoryboard"];
        Loaded += (_, _) => ApplyState();
        Unloaded += (_, _) => StopAll();
    }

    public AssistantState State
    {
        get => (AssistantState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    private void ApplyState()
    {
        if (!IsLoaded)
        {
            return;
        }

        AnimateColor(ColorFor(State));
        StopAll();
        Arc.Visibility = State == AssistantState.Thinking ? Visibility.Visible : Visibility.Hidden;

        if (!SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        breathe.Begin(this, isControllable: true);

        if (State is AssistantState.Listening or AssistantState.Responding)
        {
            pulse.Begin(this, isControllable: true);
        }
        else if (State == AssistantState.Thinking)
        {
            spin.Begin(this, isControllable: true);
        }
    }

    private void StopAll()
    {
        breathe.Stop(this);
        pulse.Stop(this);
        spin.Stop(this);
    }

    private void AnimateColor(Color color)
    {
        var glow = Color.FromArgb(GlowAlpha, color.R, color.G, color.B);
        GlowStop.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(glow, ColorTransition));
        CoreStop.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(color, ColorTransition));
        RingOneBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, ColorTransition));
        RingTwoBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(color, ColorTransition));
    }

    private Color ColorFor(AssistantState state) => (Color)FindResource(state switch
    {
        AssistantState.Thinking => "ThinkingColor",
        AssistantState.Responding => "RespondingColor",
        AssistantState.Error => "DangerColor",
        _ => "AccentColor",
    });
}
