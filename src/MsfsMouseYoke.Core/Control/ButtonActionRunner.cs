using MsfsMouseYoke.Core.Settings;
using MsfsMouseYoke.Core.Sim;

namespace MsfsMouseYoke.Core.Control;

/// <summary>Runs button actions and repeats the ones marked repeat-while-held.</summary>
public sealed class ButtonActionRunner
{
    /// <summary>Time between repeats while a button is held.</summary>
    public const double RepeatIntervalSeconds = 0.1;

    private readonly ISimLink _sim;
    private readonly Action<string> _runAppAction;
    private readonly List<HeldAction> _held = new();

    public ButtonActionRunner(ISimLink sim, Action<string> runAppAction)
    {
        _sim = sim;
        _runAppAction = runAppAction;
    }

    public int HeldCount => _held.Count;

    public void Press(ButtonAction action)
    {
        Run(action);
        if (action.RepeatWhileHeld && !AppActions.IsAppAction(action.Action))
            _held.Add(new HeldAction(action));
    }

    public void Release(ButtonAction action) => _held.RemoveAll(h => ReferenceEquals(h.Action, action));

    public void ReleaseAll() => _held.Clear();

    public void Tick(double seconds)
    {
        foreach (var held in _held)
        {
            held.UntilNext -= seconds;
            // Catch up if a tick came late, but never fire more than a few at once.
            int fired = 0;
            while (held.UntilNext <= 0 && fired < 3)
            {
                Run(held.Action);
                held.UntilNext += RepeatIntervalSeconds;
                fired++;
            }
            if (held.UntilNext <= 0)
                held.UntilNext = RepeatIntervalSeconds;
        }
    }

    private void Run(ButtonAction action)
    {
        if (AppActions.IsAppAction(action.Action))
            _runAppAction(action.Action);
        else
            _sim.SendEvent(action.Action, action.Parameter);
    }

    private sealed class HeldAction(ButtonAction action)
    {
        public ButtonAction Action { get; } = action;
        public double UntilNext { get; set; } = RepeatIntervalSeconds;
    }
}
