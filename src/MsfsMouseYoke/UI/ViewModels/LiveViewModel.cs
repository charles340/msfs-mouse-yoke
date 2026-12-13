using System.Globalization;
using System.Windows;
using System.Windows.Media;
using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Engine;

namespace MsfsMouseYoke.UI.ViewModels;

/// <summary>What the engine is doing right now, refreshed about 30 times a second.</summary>
public sealed class LiveViewModel : ObservableObject
{
    private readonly ControlEngine _engine;
    private bool _yokeActive;
    private bool _rudderHeld;
    private double _roll;
    private double _pitch;
    private double _rudder;
    private double _throttle;
    private bool _testMode;
    private bool _connected;
    private string _headline = "";
    private string _hint = "";
    private string _connectionText = "Starting";
    private Brush _statusBrush = Brushes.Gray;
    private Brush _connectionBrush = Brushes.Gray;

    internal LiveViewModel(ControlEngine engine)
    {
        _engine = engine;
    }

    public bool YokeActive { get => _yokeActive; private set => SetField(ref _yokeActive, value); }

    public bool RudderHeld { get => _rudderHeld; private set => SetField(ref _rudderHeld, value); }

    public double Roll { get => _roll; private set => SetField(ref _roll, value); }

    public double Pitch { get => _pitch; private set => SetField(ref _pitch, value); }

    public double Rudder { get => _rudder; private set => SetField(ref _rudder, value); }

    public double Throttle { get => _throttle; private set => SetField(ref _throttle, value); }

    public string RollText => Side(_roll, "Left", "Right");

    /// <summary>Pitch is positive when the yoke is pulled back, which raises the nose.</summary>
    public string PitchText => Side(_pitch, "Down", "Up");

    public string RudderText => Side(_rudder, "Left", "Right");

    public string ThrottleText => Math.Round(_throttle * 100).ToString(CultureInfo.InvariantCulture) + " %";

    public bool Connected { get => _connected; private set => SetField(ref _connected, value); }

    public string Headline { get => _headline; private set => SetField(ref _headline, value); }

    public string Hint { get => _hint; private set => SetField(ref _hint, value); }

    public Brush StatusBrush { get => _statusBrush; private set => SetField(ref _statusBrush, value); }

    public string ConnectionText { get => _connectionText; private set => SetField(ref _connectionText, value); }

    public Brush ConnectionBrush { get => _connectionBrush; private set => SetField(ref _connectionBrush, value); }

    /// <summary>
    /// Two-way: the switch on the home page turns test mode on and off.
    /// Nothing else changes it, so it is never read back from the engine.
    /// </summary>
    public bool TestMode
    {
        get => _testMode;
        set
        {
            if (SetField(ref _testMode, value))
                _engine.SetTestMode(value);
        }
    }

    internal void Update(EngineSnapshot snap, AppSettings settings)
    {
        YokeActive = snap.YokeActive;
        RudderHeld = snap.RudderHeld;
        if (SetAxis(ref _roll, snap.Roll, nameof(Roll)))
            OnPropertyChanged(nameof(RollText));
        if (SetAxis(ref _pitch, snap.Pitch, nameof(Pitch)))
            OnPropertyChanged(nameof(PitchText));
        if (SetAxis(ref _rudder, snap.Rudder, nameof(Rudder)))
            OnPropertyChanged(nameof(RudderText));
        if (SetAxis(ref _throttle, snap.Throttle, nameof(Throttle)))
            OnPropertyChanged(nameof(ThrottleText));
        Connected = snap.Connected;

        string press = Phrases.Binding(settings.Activation);
        bool hold = settings.ActivationMode == ActivationMode.Hold;
        if (snap.YokeActive)
        {
            Headline = snap.RudderHeld ? "Steering the rudder" : "Mouse yoke is on";
            string release = hold ? $"Let go of {press}" : $"Press {press} again";
            string rudder = settings.Rudder.Enabled
                ? $" Hold {Phrases.Button(settings.Rudder.Button)} and move sideways for the rudder."
                : "";
            Hint = $"Move the mouse to fly.{rudder} {release} or Esc to get the cursor back.";
            StatusBrush = Brush("GoodBrush");
        }
        else
        {
            Headline = "Mouse yoke is off";
            string action = hold ? $"Hold {press}" : $"Press {press}";
            Hint = snap.TestMode
                ? $"Test mode is on. {action} anywhere to try the controls. Nothing is sent to a simulator."
                : snap.Connected
                    ? $"{action} in the simulator to fly with the mouse."
                    : $"Start MSFS 2020 or 2024 and this app connects by itself. Then {char.ToLowerInvariant(action[0])}{action[1..]} in the simulator.";
            StatusBrush = Brush("FaintBrush");
        }

        if (snap.TestMode)
        {
            ConnectionText = "Test mode";
            ConnectionBrush = Brush("AccentBrush");
        }
        else
        {
            ConnectionText = snap.SimStatus;
            ConnectionBrush = snap.Connected ? Brush("GoodBrush")
                : snap.SimStatus.Contains("SimConnect", StringComparison.Ordinal) ? Brush("BadBrush")
                : Brush("WarnBrush");
        }
    }

    private bool SetAxis(ref double field, double value, string name)
    {
        // Ignore changes too small to see, so idle frames do not redraw.
        if (Math.Abs(field - value) < 0.0005)
            return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private static string Side(double value, string negative, string positive)
    {
        int percent = (int)Math.Round(Math.Abs(value) * 100);
        if (percent == 0)
            return "Center";
        return $"{(value < 0 ? negative : positive)} {percent} %";
    }

    private static Brush Brush(string key) => (Brush)Application.Current.FindResource(key);
}
