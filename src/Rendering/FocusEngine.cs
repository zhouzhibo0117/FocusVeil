using System;
using System.Threading;
using System.Windows.Forms;

namespace FocusVeil
{
    internal sealed class FocusEngine : IDisposable
    {
        private readonly object gate = new object();
        private readonly AppSettings settings;
        private readonly Action<Action> dispatch;
        private readonly Thread thread;
        private AppSettings latest;
        private FocusRenderer renderer;
        private bool transientUi;
        private volatile bool disposed;
        private bool started;
        internal string StatusKey { get; private set; }
        internal event EventHandler StatusChanged;
        internal event Action<Exception> Failed;

        internal FocusEngine(AppSettings settings, Action<Action> dispatch)
        {
            this.settings = settings;
            this.dispatch = dispatch;
            latest = settings.Copy();
            StatusKey = settings.Enabled ? "StatusWaiting" : "StatusPaused";
            thread = new Thread(Run) { IsBackground = true, Name = "FocusVeil.Renderer" };
            thread.SetApartmentState(ApartmentState.STA);
        }
        internal void Start()
        {
            lock (gate)
            {
                if (disposed) throw new ObjectDisposedException("FocusEngine");
                if (started) return;
                started = true; thread.Start();
            }
        }
        internal void Refresh()
        {
            lock (gate)
            {
                if (disposed) return;
                latest = settings.Copy();
                if (renderer != null) renderer.RequestSettings(latest);
            }
        }
        internal void SetTransientUi(bool visible)
        { lock (gate) { transientUi = visible; if (!disposed && renderer != null) renderer.RequestTransientUi(visible); } }
        private void Run()
        {
            FocusRenderer worker = null;
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                AppSettings initial;
                lock (gate) { if (disposed) return; initial = latest; }
                worker = new FocusRenderer(initial, PublishStatus);
                lock (gate)
                {
                    if (disposed) return;
                    renderer = worker;
                    worker.RequestSettings(latest);
                    worker.RequestTransientUi(transientUi);
                }
                Application.Run(worker.Context);
            }
            catch (Exception error)
            {
                DisposeWorker(worker); worker = null;
                if (!disposed) dispatch(delegate { if (!disposed && Failed != null) Failed(error); });
            }
            finally
            {
                DisposeWorker(worker);
                lock (gate) { renderer = null; }
            }
        }
        private static void DisposeWorker(FocusRenderer worker)
        {
            try { if (worker != null) worker.Dispose(); }
            catch (Exception error) { ErrorLog.Write(error); }
        }
        private void PublishStatus(string key)
        {
            if (disposed) return;
            dispatch(delegate
            {
                if (disposed || StatusKey == key) return;
                StatusKey = key;
                if (StatusChanged != null) StatusChanged(this, EventArgs.Empty);
            });
        }
        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                if (renderer != null) renderer.RequestStop();
            }
            if (started && thread.IsAlive && Thread.CurrentThread != thread && !thread.Join(2000))
                ErrorLog.Write(new TimeoutException("The renderer did not stop within two seconds."));
        }
    }
}
