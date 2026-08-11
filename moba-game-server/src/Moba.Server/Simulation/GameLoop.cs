namespace Moba.Server.Simulation;

public sealed class GameLoop
{
    public const int DefaultTickRate = 30;

    private readonly int _tickRate;
    private readonly TimeSpan _tickInterval;
    private readonly Action<long> _tickAction;

    public GameLoop(int tickRate, Action<long> tickAction)
    {
        _tickRate = tickRate > 0 ? tickRate : DefaultTickRate;
        _tickInterval = TimeSpan.FromSeconds(1.0 / _tickRate);
        _tickAction = tickAction;
    }

    public int TickRate => _tickRate;

    public void Run(TimeSpan duration, CancellationToken cancellationToken = default)
    {
        var deadline = DateTime.UtcNow + duration;
        long tick = 0;

        while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
        {
            var start = DateTime.UtcNow;
            _tickAction(tick);
            tick++;

            var elapsed = DateTime.UtcNow - start;
            var remaining = _tickInterval - elapsed;
            if (remaining > TimeSpan.Zero)
            {
                Thread.Sleep(remaining);
            }
        }
    }
}
