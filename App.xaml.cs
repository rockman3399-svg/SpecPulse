using System.Threading;
using System.Windows;

namespace SpecPulse;

public partial class App : Application
{
    private const string MutexName = @"Local\SpecPulse_SingleInstance_Mutex";
    private const string ActivateEventName = @"Local\SpecPulse_Activate_Event";

    private Mutex? _instanceMutex;
    private EventWaitHandle? _activateEvent;
    private CancellationTokenSource? _listenerCts;

    protected override void OnStartup(StartupEventArgs e)
    {
        _instanceMutex = new Mutex(true, MutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            // Signal the running instance to restore and focus its window
            try
            {
                using var evt = EventWaitHandle.OpenExisting(ActivateEventName);
                evt.Set();
            }
            catch { }

            Shutdown();
            return;
        }

        _activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName);
        _listenerCts = new CancellationTokenSource();
        var token = _listenerCts.Token;

        Task.Run(() =>
        {
            while (!token.IsCancellationRequested)
            {
                if (_activateEvent.WaitOne(500))
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (MainWindow is MainWindow mw)
                        {
                            mw.RestoreFromTray();
                        }
                    });
                }
            }
        }, token);

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _listenerCts?.Cancel();
        _activateEvent?.Dispose();
        if (_instanceMutex is not null)
        {
            try { _instanceMutex.ReleaseMutex(); } catch { }
            _instanceMutex.Dispose();
        }
        base.OnExit(e);
    }
}
