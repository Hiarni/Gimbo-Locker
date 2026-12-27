using System.Windows.Threading;

namespace GimboLocker;

static class Program
{
    /// <summary>The setup checks for it too (AppMutex in GimboLocker.iss).</summary>
    public const string InstanceName = "GimboLocker.Instance";

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Contains("--selftest")) { Environment.ExitCode = SelfTest.Run(); return; }   // run by the build before every release
        // one instance only: a second start shows the running window
        var mutex = new Mutex(true, InstanceName, out bool first);
        // after an update the old EXE may still be closing: wait for it
        if (!first && args.Contains("--updated")) { try { first = mutex.WaitOne(15000); } catch (AbandonedMutexException) { first = true; } }
        using var show = new EventWaitHandle(false, EventResetMode.AutoReset, "GimboLocker.Show");
        if (!first) { show.Set(); return; }

        var app = new App();
        app.InitializeComponent();
        app.Startup += (_, _) =>
        {
            app.Begin(new BitLockerDrives(), new Store(Store.DefaultFolder), mutex, args);
            ThreadPool.RegisterWaitForSingleObject(show, (_, _) => app.Dispatcher.BeginInvoke(DispatcherPriority.Normal, () => app.Open(null, null)), null, -1, false);
        };
        app.Run();
    }
}
