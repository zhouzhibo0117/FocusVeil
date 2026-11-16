using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Forms.Integration;
using Forms = System.Windows.Forms;

namespace FocusVeil
{
    internal sealed class FocusApplication : Forms.ApplicationContext
    {
        private readonly AppSettings settings;
        private readonly SettingsStore store;
        private readonly SettingsViewModel model;
        private readonly FocusEngine engine;
        private readonly SettingsWindow window;
        private readonly MessageWindow messages;
        private readonly Forms.NotifyIcon tray;
        private readonly Forms.ContextMenuStrip menu;
        private readonly Forms.ToolStripMenuItem toggle;
        private readonly Forms.ToolStripMenuItem open, intensity, highlightMode, singleWindow, allAppWindows, quit;
        private readonly Forms.Timer saveTimer;
        private readonly Forms.Timer activationTimer;
        private readonly EventWaitHandle showSignal;
        private readonly Icon icon;
        private readonly System.Windows.Application wpfApplication;
        private bool disposed;
        private bool settingsDirty;

        internal FocusApplication(bool background, EventWaitHandle showSignal)
        {
            try
            {
                this.showSignal = showSignal;
                wpfApplication = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                store = new SettingsStore(AppPaths.SettingsFile);
                settings = store.Load();
                string loadNotice = store.LastError;
                model = new SettingsViewModel(settings, OnSettingsChanged);
                if (store.IsReadOnly) model.SetSaveState("SaveReadOnly");
                else if (loadNotice != null || !System.IO.File.Exists(store.FilePath)) model.SetSaveState("SaveDefaults");
                if (!string.IsNullOrEmpty(loadNotice)) model.ShowNotice(loadNotice);
                window = new SettingsWindow(model);
                window.QuitRequested += delegate { ExitThread(); };
                icon = AppIcon.Load();
                window.Icon = Imaging.CreateBitmapSourceFromHIcon(icon.Handle, Int32Rect.Empty,
                    System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                ElementHost.EnableModelessKeyboardInterop(window);

                saveTimer = new Forms.Timer { Interval = 400 };
                saveTimer.Tick += delegate { saveTimer.Stop(); SaveSettings(); };
                engine = new FocusEngine(settings, delegate(Action action)
                {
                    if (!window.Dispatcher.HasShutdownStarted) window.Dispatcher.BeginInvoke(action);
                });
                engine.StatusChanged += delegate { model.SetStatus(engine.StatusKey); UpdateTray(); };
                engine.Failed += delegate(Exception error)
                {
                    ErrorLog.Write(error);
                    model.SetRendererFailed();
                    model.ShowNotice("RendererError", error.Message);
                    UpdateTray();
                };
                messages = new MessageWindow();
                messages.HotkeyPressed += OnHotkey;
                messages.DisplayChanged += delegate { model.RefreshDisplays(); engine.Refresh(); };
                RegisterHotkeys();

                menu = new Forms.ContextMenuStrip
                {
                    BackColor = Color.White, ForeColor = Color.FromArgb(37, 51, 70),
                    ShowImageMargin = false, ShowCheckMargin = true, Font = new Font("Segoe UI", 10)
                };
                open = new Forms.ToolStripMenuItem("", null, delegate { window.Open(); });
                menu.Items.Add(open);
                menu.Items.Add(new Forms.ToolStripSeparator());
                toggle = new Forms.ToolStripMenuItem("", null, delegate { model.Enabled = !model.Enabled; });
                menu.Items.Add(toggle);
                intensity = new Forms.ToolStripMenuItem();
                foreach (int percent in new int[] { 25, 40, 55, 70, 85 })
                {
                    int value = percent;
                    Forms.ToolStripMenuItem item = new Forms.ToolStripMenuItem(percent + "%", null,
                        delegate { model.DimPercent = value; });
                    item.Tag = percent;
                    intensity.DropDownItems.Add(item);
                }
                menu.Items.Add(intensity);
                singleWindow = new Forms.ToolStripMenuItem("", null,
                    delegate { model.HighlightAllAppWindows = false; });
                allAppWindows = new Forms.ToolStripMenuItem("", null,
                    delegate { model.HighlightAllAppWindows = true; });
                highlightMode = new Forms.ToolStripMenuItem();
                highlightMode.DropDownItems.Add(singleWindow);
                highlightMode.DropDownItems.Add(allAppWindows);
                menu.Items.Add(highlightMode);
                menu.Opening += delegate
                {
                    engine.SetTransientUi(true);
                    UpdateTray();
                    singleWindow.Checked = !settings.HighlightAllAppWindows;
                    allAppWindows.Checked = settings.HighlightAllAppWindows;
                    foreach (Forms.ToolStripMenuItem item in intensity.DropDownItems)
                        item.Checked = (int)item.Tag == settings.DimPercent;
                };
                menu.Closed += delegate { if (!disposed) { engine.SetTransientUi(false); engine.Refresh(); } };
                menu.Items.Add(new Forms.ToolStripSeparator());
                quit = new Forms.ToolStripMenuItem("", null, delegate { ExitThread(); });
                menu.Items.Add(quit);
                tray = new Forms.NotifyIcon { Icon = icon, ContextMenuStrip = menu, Text = model.Text["AppTitle"], Visible = true };
                tray.MouseClick += delegate(object sender, Forms.MouseEventArgs args)
                {
                    if (args.Button == Forms.MouseButtons.Left) window.Open();
                    else if (args.Button == Forms.MouseButtons.Middle) model.Enabled = !model.Enabled;
                };
                model.LanguageChanged += delegate { UpdateTrayTypography(); UpdateTray(); };
                model.AppearanceChanged += delegate { UpdateTrayAppearance(); };
                UpdateTrayAppearance();
                UpdateTrayTypography();
                UpdateTray();
                activationTimer = new Forms.Timer { Interval = 400 };
                activationTimer.Tick += delegate { if (this.showSignal.WaitOne(0)) window.Open(); };
                activationTimer.Start();
                engine.Start();
                if (!background) window.Open();
            }
            catch { DisposeResources(); throw; }
        }

        private void RegisterHotkeys()
        {
            List<string> failed = new List<string>();
            if (!messages.Register(1, Forms.Keys.D)) failed.Add("Ctrl+Alt+D");
            if (!messages.Register(2, Forms.Keys.Up)) failed.Add("Ctrl+Alt+↑");
            if (!messages.Register(3, Forms.Keys.Down)) failed.Add("Ctrl+Alt+↓");
            if (failed.Count > 0)
            {
                model.SetHotkeyConflicts(failed.ToArray());
                model.ShowNotice("HotkeyConflict", string.Join(" / ", failed.ToArray()));
            }
        }

        private void OnHotkey(int id)
        {
            if (id == 1) model.Enabled = !model.Enabled;
            else if (id == 2) model.DimPercent += 5;
            else if (id == 3) model.DimPercent -= 5;
        }

        private void OnSettingsChanged()
        {
            if (disposed) return;
            settingsDirty = true;
            model.SetSaveState(store.IsReadOnly ? "SaveReadOnly" : "SavePending");
            if (engine != null) engine.Refresh();
            if (saveTimer != null) { saveTimer.Stop(); saveTimer.Start(); }
            UpdateTray();
        }

        private void UpdateTray()
        {
            if (tray == null) return;
            tray.Text = model.Text["AppName"] + " · " + model.Status + " · " + settings.DimPercent + "%";
            open.Text = model.Text["TrayOpen"];
            toggle.Text = model.Text[settings.Enabled ? "TrayPause" : "TrayResume"] + "    Ctrl+Alt+D";
            toggle.Enabled = model.RendererAvailable;
            intensity.Text = model.Text["Intensity"];
            highlightMode.Text = model.Text["FocusScope"];
            singleWindow.Text = model.Text["SingleWindow"];
            allAppWindows.Text = model.Text["WholeApp"];
            quit.Text = model.Text["Quit"];
        }
        private void UpdateTrayAppearance()
        {
            var colors = ThemePalette.Colors(model.IsDarkAppearance);
            menu.BackColor = ColorTranslator.FromHtml(colors["Surface"]);
            menu.ForeColor = ColorTranslator.FromHtml(colors["PrimaryText"]);
            menu.Renderer = new Forms.ToolStripProfessionalRenderer(new TrayColors(model.IsDarkAppearance));
            ApplyMenuColors(menu.Items, menu.ForeColor, menu.BackColor);
        }
        private void UpdateTrayTypography()
        {
            Font previous = menu.Font;
            menu.Font = new Font(WindowAppearance.SelectInstalledTypographyFamily(InstalledGdiFontNames()), 10.5f);
            previous.Dispose();
        }
        private static IEnumerable<string> InstalledGdiFontNames()
        {
            foreach (System.Drawing.FontFamily family in System.Drawing.FontFamily.Families) yield return family.Name;
        }
        private static void ApplyMenuColors(Forms.ToolStripItemCollection items, Color foreground, Color background)
        {
            foreach (Forms.ToolStripItem item in items)
            {
                item.ForeColor = foreground; item.BackColor = background;
                Forms.ToolStripMenuItem submenu = item as Forms.ToolStripMenuItem;
                if (submenu != null) ApplyMenuColors(submenu.DropDownItems, foreground, background);
            }
        }

        private void SaveSettings()
        {
            if (!settingsDirty) return;
            if (store.Save(settings))
            {
                settingsDirty = false; model.SetSaveState("SaveSaved");
                model.ClearNotice("SettingsSaveError"); model.ClearNotice("SettingsReadError");
            }
            else { model.SetSaveState(store.IsReadOnly ? "SaveReadOnly" : "SaveFailed"); model.ShowNotice(store.LastError); }
        }

        protected override void ExitThreadCore()
        {
            DisposeResources();
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) DisposeResources();
            base.Dispose(disposing);
        }

        private void DisposeResources()
        {
            if (disposed) return;
            disposed = true;
            Cleanup(delegate { if (engine != null) engine.Dispose(); });
            Cleanup(delegate { if (model != null && store != null) SaveSettings(); });
            Cleanup(delegate { if (activationTimer != null) activationTimer.Dispose(); });
            Cleanup(delegate { if (saveTimer != null) saveTimer.Dispose(); });
            Cleanup(delegate { if (messages != null) messages.Dispose(); });
            Cleanup(delegate { if (tray != null) { tray.Visible = false; tray.Dispose(); } });
            Cleanup(delegate { if (menu != null) { Font font = menu.Font; menu.Dispose(); font.Dispose(); } });
            Cleanup(delegate { if (window != null) window.CloseForExit(); });
            Cleanup(delegate { if (wpfApplication != null) wpfApplication.Shutdown(); });
            Cleanup(delegate { if (icon != null) icon.Dispose(); });
        }
        private static void Cleanup(Action action)
        { try { action(); } catch (Exception error) { ErrorLog.Write(error); } }
    }
}
