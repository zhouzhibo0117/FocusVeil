using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FocusVeil
{
    // Native overlays and WinEvents run on their own STA message pump. Window
    // motion never waits for WPF or for the maintenance/animation timers.
    internal sealed class FocusRenderer : IDisposable
    {
        private const int UpdateMessage = 0x8001, SceneMessage = 0x8002, StopMessage = 0x8003;
        private sealed class DispatchWindow : NativeWindow, IDisposable
        {
            private readonly Action<int> receive;
            internal DispatchWindow(Action<int> receive)
            {
                this.receive = receive;
                CreateHandle(new CreateParams { Caption = "FocusVeil.RenderDispatcher", Parent = new IntPtr(-3) });
            }
            protected override void WndProc(ref Message message)
            {
                if (message.Msg == UpdateMessage || message.Msg == SceneMessage || message.Msg == StopMessage)
                { receive(message.Msg); return; }
                base.WndProc(ref message);
            }
            public void Dispose() { DestroyHandle(); }
        }
        private sealed class TrackedWindow
        {
            internal HighlightWindow Geometry;
            internal WindowFrame Frame;
            internal Size Size;
            internal uint Dpi;
        }
        private struct WindowEvent
        {
            internal uint Kind;
            internal IntPtr Window;
            internal int ObjectId, ChildId;
        }
        private List<WindowEvent> pendingEvents = new List<WindowEvent>();
        private readonly HashSet<IntPtr> pendingMotion = new HashSet<IntPtr>();
        private bool eventsOverflowed;
        private AppSettings settings;
        private AppSettings pendingSettings;
        private readonly Action<string> publishStatus;
        private readonly DispatchWindow dispatcher;
        private readonly RenderWork work = new RenderWork();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer maintenance;
        private readonly System.Windows.Forms.Timer animation;
        private readonly List<OverlayWindow> overlays = new List<OverlayWindow>();
        private readonly HashSet<IntPtr> overlayHandles = new HashSet<IntPtr>();
        private readonly List<MonitorArea> monitors = new List<MonitorArea>();
        private readonly ApplicationIdentityReader applications = new ApplicationIdentityReader();
        private readonly Dictionary<IntPtr, TrackedWindow> tracked = new Dictionary<IntPtr, TrackedWindow>();
        private readonly HashSet<IntPtr> movedWindows = new HashSet<IntPtr>();
        private readonly HashSet<IntPtr> taskbars = new HashSet<IntPtr>();
        private readonly HashSet<IntPtr> flyouts = new HashSet<IntPtr>();
        private readonly HashSet<IntPtr> taskbarHoverSurfaces = new HashSet<IntPtr>();
        private readonly List<Rectangle> hardCutouts = new List<Rectangle>();
        private List<HighlightWindow> scene = new List<HighlightWindow>();
        private readonly NativeMethods.WinEventDelegate callback;
        private readonly List<IntPtr> hooks = new List<IntPtr>();
        private IntPtr foreground, movingWindow;
        private ApplicationIdentity foregroundApplication;
        private bool applicationPaused;
        private WindowFrame foregroundFrame;
        private WindowOutline foregroundOutline;
        private Rectangle outer, active;
        private bool foregroundShell = true, eligible, moving, sceneDirty = true, sceneReady, sceneQueued, collectingScene;
        private int displaysDirty = 1, sessionUnavailable, suspended, transientUi;
        private bool foregroundMaximized;
        private Size outlineSize;
        private uint outlineDpi;
        private long recalibrateUntil;
        private long lastScene;
        private long moveStarted;
        private string statusKey;
        private volatile bool disposed;
        private volatile bool stopping;
        private IntPtr[] nativeOverlays = new IntPtr[0];
        internal readonly ApplicationContext Context = new ApplicationContext();

        internal FocusRenderer(AppSettings settings, Action<string> publishStatus)
        {
            this.settings = settings;
            this.publishStatus = publishStatus;
            callback = OnWinEvent;
            try
            {
                dispatcher = new DispatchWindow(Receive);
                maintenance = new System.Windows.Forms.Timer { Interval = 100 };
                maintenance.Tick += OnMaintenance;
                animation = new System.Windows.Forms.Timer { Interval = 16 };
                animation.Tick += delegate { Animate(); };
                AddHook(NativeMethods.EVENT_SYSTEM_FOREGROUND, NativeMethods.EVENT_SYSTEM_FOREGROUND);
                AddHook(NativeMethods.EVENT_SYSTEM_MOVESIZESTART, NativeMethods.EVENT_SYSTEM_MOVESIZEEND);
                AddHook(NativeMethods.EVENT_OBJECT_LOCATIONCHANGE, NativeMethods.EVENT_OBJECT_LOCATIONCHANGE);
                AddHook(NativeMethods.EVENT_OBJECT_DESTROY, NativeMethods.EVENT_OBJECT_HIDE);
                AddHook(NativeMethods.EVENT_SYSTEM_MINIMIZESTART, NativeMethods.EVENT_SYSTEM_MINIMIZEEND);
                SystemEvents.DisplaySettingsChanged += OnDisplaysChanged;
                SystemEvents.SessionSwitch += OnSessionSwitch;
                SystemEvents.PowerModeChanged += OnPowerModeChanged;
                maintenance.Start();
                QueueUpdate();
            }
            catch { Dispose(); throw; }
        }
        private void AddHook(uint first, uint last)
        {
            IntPtr hook = NativeMethods.SetWinEventHook(first, last, IntPtr.Zero, callback, 0, 0, 0);
            if (hook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error(), "Window tracking could not be initialized.");
            hooks.Add(hook);
        }
        internal void RequestSettings(AppSettings value)
        { Interlocked.Exchange(ref pendingSettings, value); QueueUpdate(); }
        internal void RequestStop()
        {
            stopping = true;
            foreach (IntPtr handle in Interlocked.CompareExchange(ref nativeOverlays, null, null)) NativeMethods.ShowWindowAsync(handle, 0);
            if (!disposed) NativeMethods.PostMessage(dispatcher.Handle, StopMessage, IntPtr.Zero, IntPtr.Zero);
        }
        internal void RequestTransientUi(bool shown)
        { Interlocked.Exchange(ref transientUi, shown ? 1 : 0); QueueUpdate(); }
        private void QueueUpdate()
        {
            if (!disposed && work.TryQueue() && !NativeMethods.PostMessage(dispatcher.Handle, UpdateMessage, IntPtr.Zero, IntPtr.Zero)) work.BeginUpdate();
        }
        private void QueueScene()
        {
            sceneDirty = true;
            if ((moving && sceneReady) || sceneQueued || collectingScene || disposed) return;
            sceneQueued = true;
            if (!NativeMethods.PostMessage(dispatcher.Handle, SceneMessage, IntPtr.Zero, IntPtr.Zero)) sceneQueued = false;
        }
        private void Receive(int message)
        {
            if (disposed) return;
            if (message == StopMessage) { Context.ExitThread(); return; }
            if (stopping) return;
            if (message == UpdateMessage)
            {
                work.BeginUpdate();
                DrainEvents();
                ApplyPendingSettings();
                if (Interlocked.Exchange(ref displaysDirty, 0) != 0) RebuildDisplays();
                UpdateFlyouts();
                UpdateGeometry();
                Render(false);
                if (sceneDirty) QueueScene();
            }
            else if (message == SceneMessage)
            {
                sceneQueued = false;
                collectingScene = true;
                try
                {
                    ApplyPendingSettings();
                    DrainEvents();
                    if (Interlocked.Exchange(ref displaysDirty, 0) != 0) RebuildDisplays();
                    if (moving && sceneReady) { sceneDirty = true; return; }
                    UpdateGeometry(); CollectScene(); sceneDirty = false; sceneReady = true;
                    lastScene = clock.ElapsedMilliseconds;
                    Render(true);
                }
                finally { collectingScene = false; }
            }
        }
        private void ApplyPendingSettings()
        {
            AppSettings next = Interlocked.Exchange(ref pendingSettings, null);
            if (next == null) return;
            bool changedScene = next.HighlightAllAppWindows != settings.HighlightAllAppWindows || next.KeepTaskbarClear != settings.KeepTaskbarClear ||
                !ApplicationRule.SameRules(next.ApplicationRules, settings.ApplicationRules);
            settings = next;
            if (changedScene) { ClearScene(); QueueScene(); }
        }
        private void OnWinEvent(IntPtr hook, uint kind, IntPtr window, int objectId, int childId, uint eventThread, uint eventTime)
        {
            if (disposed || window == IntPtr.Zero || overlayHandles.Contains(window) || window == dispatcher.Handle) return;
            // OUTOFCONTEXT callbacks may reenter native calls on this thread.
            // Capture notifications only; mutate scene state on posted updates.
            if (kind == NativeMethods.EVENT_OBJECT_LOCATIONCHANGE)
            {
                if (objectId != 0 || childId != 0 || !pendingMotion.Add(window)) return;
            }
            if (pendingEvents.Count < 512)
                pendingEvents.Add(new WindowEvent { Kind = kind, Window = window, ObjectId = objectId, ChildId = childId });
            else eventsOverflowed = true;
            QueueUpdate();
        }
        private void DrainEvents()
        {
            List<WindowEvent> events = pendingEvents;
            pendingEvents = new List<WindowEvent>(); pendingMotion.Clear();
            bool overflowed = eventsOverflowed; eventsOverflowed = false;
            foreach (WindowEvent notification in events)
                ProcessEvent(notification.Kind, notification.Window, notification.ObjectId, notification.ChildId);
            if (overflowed)
            {
                moving = false; movingWindow = IntPtr.Zero; foregroundFrame = null;
                recalibrateUntil = clock.ElapsedMilliseconds + 300;
                QueueScene();
            }
        }
        private void ProcessEvent(uint kind, IntPtr window, int objectId, int childId)
        {
            if (IgnoreTaskbarHoverEvent(kind, window)) return;
            if (kind == NativeMethods.EVENT_SYSTEM_MOVESIZESTART)
            {
                if (window == NativeMethods.GetForegroundWindow())
                { moving = true; movingWindow = window; moveStarted = clock.ElapsedMilliseconds; maintenance.Interval = 16; }
                QueueUpdate(); return;
            }
            if (kind == NativeMethods.EVENT_SYSTEM_MOVESIZEEND)
            {
                if (window == movingWindow) { moving = false; movingWindow = IntPtr.Zero; maintenance.Interval = 16; foregroundFrame = null; recalibrateUntil = clock.ElapsedMilliseconds + 300; }
                QueueUpdate(); QueueScene(); return;
            }
            if (kind == NativeMethods.EVENT_SYSTEM_FOREGROUND)
            {
                foregroundFrame = null; recalibrateUntil = clock.ElapsedMilliseconds + 600; maintenance.Interval = 16;
                QueueUpdate(); QueueScene(); return;
            }
            if (kind == NativeMethods.EVENT_SYSTEM_MINIMIZESTART || kind == NativeMethods.EVENT_SYSTEM_MINIMIZEEND)
            {
                if (window == foreground) { foregroundFrame = null; foregroundOutline = null; recalibrateUntil = clock.ElapsedMilliseconds + 600; maintenance.Interval = 16; }
                QueueUpdate(); QueueScene(); return;
            }
            if (objectId != 0 || childId != 0)
            {
                // Non-activating XAML flyouts can announce their content rather
                // than their top-level host. Track that host, never a child rect.
                if (kind == NativeMethods.EVENT_OBJECT_SHOW || kind == NativeMethods.EVENT_OBJECT_HIDE)
                {
                    IntPtr root = NativeMethods.GetAncestor(window, 2); // GA_ROOT
                    if (root != IntPtr.Zero && IsFlyout(root))
                    {
                        if (NativeMethods.IsWindowVisible(root)) flyouts.Add(root); else flyouts.Remove(root);
                        QueueUpdate(); QueueScene();
                    }
                }
                return;
            }
            if (kind == NativeMethods.EVENT_OBJECT_LOCATIONCHANGE)
            {
                if (window == foreground) QueueUpdate();
                else if (tracked.ContainsKey(window)) { movedWindows.Add(window); QueueUpdate(); }
                else if (taskbars.Contains(window)) QueueScene();
                else if (flyouts.Contains(window)) QueueUpdate();
            }
            else
            {
                if (kind == NativeMethods.EVENT_OBJECT_DESTROY || kind == NativeMethods.EVENT_OBJECT_HIDE)
                {
                    bool wasFlyout = flyouts.Remove(window);
                    if (wasFlyout) { foregroundFrame = null; recalibrateUntil = clock.ElapsedMilliseconds + 300; maintenance.Interval = 16; }
                    if (window == foreground) { foregroundFrame = null; foregroundOutline = null; }
                }
                else if (IsFlyout(window)) flyouts.Add(window);
                QueueUpdate(); QueueScene();
            }
        }
        private void OnMaintenance(object sender, EventArgs args)
        {
            IntPtr current = NativeMethods.GetForegroundWindow();
            if (moving)
            {
                NativeMethods.GUITHREADINFO info;
                if (current != movingWindow || !NativeMethods.IsWindow(movingWindow) ||
                    (clock.ElapsedMilliseconds - moveStarted > 100 && NativeMethods.TryGetGuiThreadInfo(current, out info) && (info.Flags & 2) == 0))
                {
                    moving = false; movingWindow = IntPtr.Zero; foregroundFrame = null;
                    recalibrateUntil = clock.ElapsedMilliseconds + 300; QueueUpdate(); QueueScene();
                }
            }
            int interval = moving || clock.ElapsedMilliseconds < recalibrateUntil ? 16 : 100;
            if (maintenance.Interval != interval) maintenance.Interval = interval;
            NativeMethods.RECT rectangle;
            if (current != foreground || (current != IntPtr.Zero && NativeMethods.GetWindowRect(current, out rectangle) && rectangle.ToRectangle() != outer)) QueueUpdate();
            if (flyouts.Count != 0 || clock.ElapsedMilliseconds < recalibrateUntil) QueueUpdate();
            if (!moving && clock.ElapsedMilliseconds - lastScene >= 500) { foregroundFrame = null; QueueUpdate(); QueueScene(); }
        }
        private void OnDisplaysChanged(object sender, EventArgs args)
        { Interlocked.Exchange(ref displaysDirty, 1); QueueUpdate(); }
        private void OnSessionSwitch(object sender, SessionSwitchEventArgs args)
        {
            if (args.Reason == SessionSwitchReason.SessionLock || args.Reason == SessionSwitchReason.ConsoleDisconnect || args.Reason == SessionSwitchReason.RemoteDisconnect)
                Interlocked.Exchange(ref sessionUnavailable, 1);
            else if (args.Reason == SessionSwitchReason.SessionUnlock || args.Reason == SessionSwitchReason.ConsoleConnect || args.Reason == SessionSwitchReason.RemoteConnect)
                Interlocked.Exchange(ref sessionUnavailable, 0);
            QueueUpdate();
        }
        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs args)
        {
            if (args.Mode == PowerModes.Suspend) Interlocked.Exchange(ref suspended, 1);
            else if (args.Mode == PowerModes.Resume) { Interlocked.Exchange(ref suspended, 0); Interlocked.Exchange(ref displaysDirty, 1); }
            QueueUpdate();
        }
        private void ClearScene()
        { scene.Clear(); tracked.Clear(); taskbars.Clear(); hardCutouts.Clear(); movedWindows.Clear(); sceneDirty = true; sceneReady = false; }
        private void RebuildDisplays()
        {
            foreach (OverlayWindow overlay in overlays) overlay.Dispose();
            overlays.Clear(); overlayHandles.Clear(); monitors.Clear(); ClearScene();
            Interlocked.Exchange(ref nativeOverlays, new IntPtr[0]);
            foreach (Screen screen in Screen.AllScreens)
            {
                MonitorArea monitor = new MonitorArea(screen.DeviceName, screen.Bounds);
                OverlayWindow overlay = new OverlayWindow(monitor);
                monitors.Add(monitor); overlays.Add(overlay); overlayHandles.Add(overlay.Handle);
                IntPtr[] handles = new IntPtr[overlayHandles.Count]; overlayHandles.CopyTo(handles);
                Interlocked.Exchange(ref nativeOverlays, handles);
            }
        }
        private bool IsShell(IntPtr window)
        {
            if (WindowHighlighting.IsShellSurface(NativeMethods.ClassName(window))) return true;
            string executable = applications.ForWindow(window).ExecutablePath;
            return ShellSurfaces.IsShellProcess(executable) || ShellSurfaces.IsFlyout(NativeMethods.ClassName(window), executable);
        }
        private bool IsFlyout(IntPtr window)
        {
            string name = NativeMethods.ClassName(window);
            if (IsTaskbarTooltip(window, name)) return false;
            if (ShellSurfaces.IsFlyoutClass(name)) return true;
            if (ShellSurfaces.IsDesktopOrTaskbar(name)) return false;
            return ShellSurfaces.IsFlyout(name, applications.ForWindow(window).ExecutablePath);
        }
        private static bool IsTaskbarTooltip(IntPtr window)
        {
            return IsTaskbarTooltip(window, NativeMethods.ClassName(window));
        }
        private bool IgnoreTaskbarHoverEvent(uint kind, IntPtr window)
        {
            if (kind == NativeMethods.EVENT_OBJECT_SHOW)
            {
                if (IsTaskbarTooltip(window)) { taskbarHoverSurfaces.Add(window); return true; }
                taskbarHoverSurfaces.Remove(window);
                return false;
            }
            if (kind == NativeMethods.EVENT_OBJECT_HIDE)
            {
                if (taskbarHoverSurfaces.Contains(window) || IsTaskbarTooltip(window))
                { taskbarHoverSurfaces.Add(window); return true; }
                return false;
            }
            if (kind == NativeMethods.EVENT_OBJECT_DESTROY)
            {
                if (taskbarHoverSurfaces.Remove(window)) return true;
                return IsTaskbarTooltip(window);
            }
            return false;
        }
        private static bool IsTaskbarTooltip(IntPtr window, string className)
        {
            if (className != "tooltips_class32" && className != "Xaml_WindowedPopupClass" &&
                className != "Windows.UI.Core.CoreWindow" && className != "NativeHWNDHost" &&
                className != "TopLevelWindowForOverflowXamlIsland") return false;
            NativeMethods.RECT bounds;
            if (!NativeMethods.GetWindowRect(window, out bounds)) return false;
            long style = NativeMethods.ExtendedStyle(window);
            bool noActivate = (style & NativeMethods.WS_EX_NOACTIVATE) != 0;
            IntPtr owner = window;
            for (int depth = 0; depth < 8 && owner != IntPtr.Zero; depth++)
            {
                owner = NativeMethods.GetWindow(owner, 4); // GW_OWNER
                if (owner == IntPtr.Zero) break;
                if (IsTaskbarTooltipOwner(className, owner, bounds, noActivate)) return true;
            }
            owner = NativeMethods.GetAncestor(window, 2); // GA_ROOT
            return owner != IntPtr.Zero && IsTaskbarTooltipOwner(className, owner, bounds, noActivate);
        }
        private static bool IsTaskbarTooltipOwner(string className, IntPtr owner, NativeMethods.RECT bounds, bool noActivate)
        {
            int width = bounds.Right - bounds.Left, height = bounds.Bottom - bounds.Top;
            if (ShellSurfaces.IsTaskbarHoverSurface(className, NativeMethods.ClassName(owner), width, height, noActivate)) return true;
            IntPtr root = NativeMethods.GetAncestor(owner, 2); // GA_ROOT
            return root != IntPtr.Zero && ShellSurfaces.IsTaskbarHoverSurface(className, NativeMethods.ClassName(root), width, height, noActivate);
        }
        private void UpdateFlyouts()
        {
            if (flyouts.Count == 0) return;
            List<IntPtr> closed = new List<IntPtr>(); Rectangle bounds;
            IntPtr[] snapshot = new IntPtr[flyouts.Count]; flyouts.CopyTo(snapshot);
            foreach (IntPtr window in snapshot)
                if (!NativeMethods.IsWindow(window) || !IsFlyout(window) || !NativeMethods.TryGetVisibleBounds(window, out bounds)) closed.Add(window);
            foreach (IntPtr window in closed) flyouts.Remove(window);
            if (closed.Count != 0) { foregroundFrame = null; recalibrateUntil = clock.ElapsedMilliseconds + 300; }
        }
        private void UpdateGeometry()
        {
            bool wasEligible = eligible;
            IntPtr current = NativeMethods.GetForegroundWindow();
            if (current != foreground)
            {
                foreground = current; foregroundFrame = null; foregroundOutline = null;
                recalibrateUntil = clock.ElapsedMilliseconds + 600;
                if (moving && movingWindow != current) { moving = false; movingWindow = IntPtr.Zero; maintenance.Interval = 100; }
                foregroundShell = current == IntPtr.Zero || overlayHandles.Contains(current) || IsShell(current);
                foregroundApplication = foregroundShell ? null : applications.ForWindow(current);
                ClearScene();
            }
            active = Rectangle.Empty;
            ApplicationRule activeRule = ApplicationRule.Find(settings.ApplicationRules, foregroundApplication);
            applicationPaused = activeRule != null && activeRule.Mode == ApplicationRuleMode.Pause;
            eligible = settings.Enabled && Interlocked.CompareExchange(ref sessionUnavailable, 0, 0) == 0 &&
                Interlocked.CompareExchange(ref suspended, 0, 0) == 0 && !foregroundShell && !applicationPaused;
            NativeMethods.RECT nativeOuter;
            if (eligible && NativeMethods.IsWindowVisible(foreground) && !NativeMethods.IsIconic(foreground) && NativeMethods.GetWindowRect(foreground, out nativeOuter))
            {
                Rectangle nextOuter = nativeOuter.ToRectangle();
                if (!moving && nextOuter.Size != outer.Size)
                { foregroundFrame = null; recalibrateUntil = clock.ElapsedMilliseconds + 300; }
                outer = nextOuter;
                uint dpi = NativeMethods.WindowDpi(foreground);
                bool maximized = NativeMethods.IsZoomed(foreground);
                if (maximized != foregroundMaximized)
                { foregroundMaximized = maximized; foregroundFrame = null; foregroundOutline = null; recalibrateUntil = clock.ElapsedMilliseconds + 600; }
                WindowFrame currentFrame = foregroundFrame;
                if (currentFrame == null)
                {
                    WindowFrame measured; Rectangle measuredOuter;
                    if (NativeMethods.TryReadFrame(foreground, out measured, out measuredOuter, moving))
                    {
                        currentFrame = measured; foregroundFrame = measured; outer = measuredOuter;
                        foregroundOutline = NativeMethods.ReadOutline(foreground, outer, measured.VisibleBounds(outer, dpi));
                        outlineSize = outer.Size; outlineDpi = dpi;
                    }
                    else { eligible = false; recalibrateUntil = clock.ElapsedMilliseconds + 600; }
                }
                if (eligible)
                {
                    active = currentFrame.VisibleBounds(outer, dpi);
                    if (outlineSize != outer.Size || outlineDpi != dpi)
                    { foregroundOutline = NativeMethods.ReadOutline(foreground, outer, active); outlineSize = outer.Size; outlineDpi = dpi; }
                }
                if (!moving && clock.ElapsedMilliseconds < recalibrateUntil) foregroundFrame = null;
            }
            else eligible = false;
            eligible &= active.Width > 1 && active.Height > 1;
            if (eligible != wasEligible) sceneDirty = true;
            TrackedWindow entry;
            if (tracked.TryGetValue(foreground, out entry)) { entry.Geometry.Bounds = active; entry.Geometry.Outline = foregroundOutline; }
            IntPtr[] moved = new IntPtr[movedWindows.Count];
            movedWindows.CopyTo(moved); movedWindows.Clear();
            foreach (IntPtr window in moved)
            {
                if (window == foreground || !tracked.TryGetValue(window, out entry)) continue;
                NativeMethods.RECT bounds;
                if (NativeMethods.IsWindowVisible(window) && !NativeMethods.IsIconic(window) && NativeMethods.GetWindowRect(window, out bounds))
                {
                    Rectangle nextOuter = bounds.ToRectangle(); uint dpi = NativeMethods.WindowDpi(window);
                    entry.Geometry.Bounds = entry.Frame.VisibleBounds(nextOuter, dpi);
                    if (entry.Size != nextOuter.Size || entry.Dpi != dpi)
                    {
                        WindowFrame measured; Rectangle measuredOuter;
                        if (!NativeMethods.TryReadFrame(window, out measured, out measuredOuter)) { entry.Geometry.Bounds = Rectangle.Empty; continue; }
                        entry.Frame = measured; nextOuter = measuredOuter; entry.Geometry.Bounds = measured.VisibleBounds(nextOuter, dpi);
                        entry.Geometry.Outline = NativeMethods.ReadOutline(window, nextOuter, entry.Geometry.Bounds); entry.Size = nextOuter.Size; entry.Dpi = dpi;
                    }
                }
                else entry.Geometry.Bounds = Rectangle.Empty;
            }
        }
        private void CollectScene()
        {
            ClearScene();
            flyouts.Clear();
            uint foregroundProcess; NativeMethods.GetWindowThreadProcessId(foreground, out foregroundProcess);
            ApplicationIdentity foregroundApp = foregroundApplication;
            bool allAppWindows = WindowHighlighting.UseAllAppWindows(settings.HighlightAllAppWindows,
                ApplicationRule.Find(settings.ApplicationRules, foregroundApp));
            bool hasAlwaysClearRules = false;
            foreach (ApplicationRule rule in settings.ApplicationRules)
                if (rule.Mode == ApplicationRuleMode.Highlight) { hasAlwaysClearRules = true; break; }
            NativeMethods.EnumWindows(delegate(IntPtr window, IntPtr parameter)
            {
                if (overlayHandles.Contains(window) || window == dispatcher.Handle) return true;
                string name = NativeMethods.ClassName(window);
                if (IsTaskbarTooltip(window, name)) return true;
                if (NativeMethods.IsWindowVisible(window) && IsFlyout(window))
                {
                    Rectangle flyoutBounds;
                    if (NativeMethods.TryGetVisibleBounds(window, out flyoutBounds)) flyouts.Add(window);
                    return true;
                }
                if (!eligible) return true;
                if (name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd")
                {
                    taskbars.Add(window);
                    NativeMethods.RECT bounds;
                    if (settings.KeepTaskbarClear && NativeMethods.IsWindowVisible(window) && NativeMethods.GetWindowRect(window, out bounds))
                        foreach (MonitorArea monitor in monitors)
                        {
                            Rectangle area = WindowHighlighting.TaskbarArea(bounds.ToRectangle(), monitor.Bounds);
                            if (!area.IsEmpty) hardCutouts.Add(area);
                        }
                    return true;
                }
                if (WindowHighlighting.IsShellSurface(name)) return true;
                if (!NativeMethods.IsWindowVisible(window) || NativeMethods.IsIconic(window)) return true;
                uint process; NativeMethods.GetWindowThreadProcessId(window, out process);
                long style = NativeMethods.ExtendedStyle(window);
                bool popup = name == "#32768" || name == "ComboLBox" || name == "tooltips_class32";
                bool transient = popup && process == foregroundProcess;
                if (!transient && process == foregroundProcess && (style & (NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE)) != 0)
                {
                    // WPF and custom app popups do not use the native menu
                    // class. Accept owned popups without including unrelated
                    // non-activating windows from the same process.
                    IntPtr owner = NativeMethods.GetWindow(window, 4); // GW_OWNER
                    transient = owner != IntPtr.Zero && (owner == foreground ||
                        NativeMethods.GetAncestor(window, 3) == NativeMethods.GetAncestor(foreground, 3));
                }
                bool highlight = window == foreground || transient;
                if (!highlight && !allAppWindows && !hasAlwaysClearRules) return true;
                if (!highlight)
                {
                    if (!WindowHighlighting.IsApplicationWindow(name, (style & NativeMethods.WS_EX_TRANSPARENT) != 0, (style & NativeMethods.WS_EX_NOACTIVATE) != 0)) return true;
                    ApplicationIdentity candidate = applications.ForWindow(window);
                    highlight = WindowHighlighting.ShouldHighlight(allAppWindows, false, false, foregroundApp, candidate,
                        ApplicationRule.Find(settings.ApplicationRules, candidate));
                }
                Rectangle windowOuter; WindowFrame measured;
                if (!NativeMethods.TryReadFrame(window, out measured, out windowOuter)) return true;
                uint dpi = NativeMethods.WindowDpi(window);
                Rectangle visible = measured.VisibleBounds(windowOuter, dpi);
                WindowOutline outline = window == foreground ? foregroundOutline : NativeMethods.ReadOutline(window, windowOuter, visible);
                HighlightWindow geometry = new HighlightWindow(window == foreground ? active : visible, highlight, outline);
                scene.Add(geometry);
                tracked[window] = new TrackedWindow { Geometry = geometry, Frame = measured, Size = windowOuter.Size, Dpi = dpi };
                return true;
            }, IntPtr.Zero);
        }
        private void Render(bool raise)
        {
            if (stopping) { foreach (OverlayWindow overlay in overlays) overlay.HideImmediately(); return; }
            long now = clock.ElapsedMilliseconds;
            bool shellUi = flyouts.Count != 0 || Interlocked.CompareExchange(ref transientUi, 0, 0) != 0;
            List<MonitorPlan> plans = FocusRules.PlanWindows(monitors, active, scene, settings, eligible && !shellUi, foregroundOutline, hardCutouts);
            bool visible = false, animating = false;
            for (int index = 0; index < plans.Count; index++)
            {
                if (stopping) { foreach (OverlayWindow overlay in overlays) overlay.HideImmediately(); return; }
                bool smooth = settings.SmoothTransitions && (plans[index].Visible || !settings.Enabled);
                overlays[index].Apply(plans[index], settings.DimPercent, smooth, now, raise, settings.EdgeSoftness);
                bool addedHandles = false;
                foreach (IntPtr handle in overlays[index].EdgeHandles) addedHandles |= overlayHandles.Add(handle);
                if (addedHandles)
                {
                    IntPtr[] handles = new IntPtr[overlayHandles.Count]; overlayHandles.CopyTo(handles);
                    Interlocked.Exchange(ref nativeOverlays, handles);
                }
                if (stopping) { foreach (OverlayWindow overlay in overlays) overlay.HideImmediately(); return; }
                visible |= plans[index].Visible; animating |= overlays[index].IsAnimating;
            }
            if (animating) animation.Start(); else animation.Stop();
            string next = !settings.Enabled ? "StatusPaused" : shellUi || foregroundShell ? "StatusSystem" : applicationPaused ? "StatusApplication" : visible ? "StatusActive" : eligible ? "StatusFullscreen" : "StatusWaiting";
            if (statusKey != next) { statusKey = next; publishStatus(next); }
        }
        private void Animate()
        {
            if (stopping) return;
            bool animating = false;
            foreach (OverlayWindow overlay in overlays) { overlay.Animate(settings.SmoothTransitions, clock.ElapsedMilliseconds); animating |= overlay.IsAnimating; }
            if (!animating) animation.Stop();
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (IntPtr hook in hooks) NativeMethods.UnhookWinEvent(hook);
            Release(delegate { SystemEvents.DisplaySettingsChanged -= OnDisplaysChanged; });
            Release(delegate { SystemEvents.SessionSwitch -= OnSessionSwitch; });
            Release(delegate { SystemEvents.PowerModeChanged -= OnPowerModeChanged; });
            Release(delegate { if (maintenance != null) maintenance.Dispose(); });
            Release(delegate { if (animation != null) animation.Dispose(); });
            foreach (OverlayWindow overlay in overlays) Release(overlay.Dispose);
            overlays.Clear();
            Interlocked.Exchange(ref nativeOverlays, new IntPtr[0]);
            Release(delegate { if (dispatcher != null) dispatcher.Dispose(); });
            Release(Context.Dispose);
        }
        private static void Release(Action action)
        { try { action(); } catch (Exception error) { ErrorLog.Write(error); } }
    }
}
