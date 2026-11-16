using System.Threading;

namespace FocusVeil
{
    // A burst of WinEvents needs one posted update, which reads the latest geometry.
    // Never queue one render for each old mouse position.
    public sealed class RenderWork
    {
        private int queued;
        public bool TryQueue() { return Interlocked.CompareExchange(ref queued, 1, 0) == 0; }
        public void BeginUpdate() { Interlocked.Exchange(ref queued, 0); }
    }
}
