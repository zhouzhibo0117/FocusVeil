using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Shell;
using System.Windows.Interop;
using Microsoft.Win32;

namespace FocusVeil
{
    internal sealed class SettingsWindow : Window
    {
        private readonly FrameworkElement view;
        private readonly SettingsViewModel model;
        private bool allowClose;
        private bool closed;
        private ToolTip activeHelp;
        internal event EventHandler QuitRequested;

        internal SettingsWindow(SettingsViewModel model)
        {
            this.model = model;
            Title = model.Text["AppTitle"];
            MinWidth = Math.Min(780, Math.Max(600, SystemParameters.WorkArea.Width - 32));
            MinHeight = Math.Min(560, Math.Max(360, SystemParameters.WorkArea.Height - 32));
            Width = MinWidth;
            Height = MinHeight;
            ResizeMode = ResizeMode.CanResize;
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(245, 247, 251));
            WindowChrome.SetWindowChrome(this, new WindowChrome
            {
                CaptionHeight = 64,
                ResizeBorderThickness = new Thickness(6),
                CornerRadius = new CornerRadius(10),
                GlassFrameThickness = new Thickness(0),
                UseAeroCaptionButtons = false
            });
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("FocusVeil.MainView.xaml"))
            {
                if (stream == null) throw new InvalidOperationException("The embedded interface was not found.");
                view = (FrameworkElement)XamlReader.Load(stream);
            }
            Content = view;
            DataContext = model;
            view.AddHandler(Button.ClickEvent, new RoutedEventHandler(OnHelpClick));
            IsVisibleChanged += delegate { if (activeHelp != null) activeHelp.IsOpen = false; };
            model.SetSystemAppearance(WindowAppearance.SystemUsesDarkTheme());
            ApplyAppearance();
            WindowAppearance.ApplyTypography(view, model.Language);
            model.AppearanceChanged += delegate { ApplyAppearance(); };
            SourceInitialized += delegate { ApplyAppearance(); };
            ((Button)view.FindName("CloseButton")).Click += delegate { Hide(); };
            ((Button)view.FindName("MinimizeButton")).Click += delegate { WindowState = WindowState.Minimized; };
            ((Button)view.FindName("MaximizeButton")).Click += delegate { WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; };
            ((Button)view.FindName("ThemeButton")).Click += delegate { model.Theme = model.IsDarkAppearance ? "light" : "dark"; };
            ((Button)view.FindName("QuitButton")).Click += delegate
            { if (QuitRequested != null) QuitRequested(this, EventArgs.Empty); };
            ((RadioButton)view.FindName("FocusTab")).Checked += delegate { SelectPage(0); };
            ((RadioButton)view.FindName("SettingsTab")).Checked += delegate { SelectPage(1); };
            ((RadioButton)view.FindName("ShortcutsTab")).Checked += delegate { SelectPage(2); };
            ((RadioButton)view.FindName("RulesTab")).Checked += delegate { SelectPage(3); RefreshApplications(); };
            ((Button)view.FindName("RefreshAppsButton")).Click += delegate { RefreshApplications(); };
            ((Button)view.FindName("AddAppRuleButton")).Click += delegate { model.AddSelectedApplication(); };
            ((Button)view.FindName("BrowseAppButton")).Click += delegate
            {
                OpenFileDialog dialog = new OpenFileDialog { Filter = model.Text["ExeFilter"], CheckFileExists = true, Multiselect = false };
                if (dialog.ShowDialog(this) == true) model.AddApplicationRule(new ApplicationIdentity { ExecutablePath = dialog.FileName });
            };
            model.NoticeChanged += delegate { UpdateNotice(model.Notice); };
            model.LanguageChanged += delegate { Title = model.Text["AppTitle"]; WindowAppearance.ApplyTypography(view, model.Language); };
            UpdateNotice(model.Notice);
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs args)
            {
                if (!allowClose) { args.Cancel = true; Hide(); }
            };
            PreviewKeyDown += delegate(object sender, System.Windows.Input.KeyEventArgs args)
            { if (args.Key == System.Windows.Input.Key.Escape) { Hide(); args.Handled = true; } };
            // Subscribe only once construction has completed successfully.
            SystemEvents.UserPreferenceChanged += OnSystemAppearanceChanged;
            Closed += delegate { closed = true; SystemEvents.UserPreferenceChanged -= OnSystemAppearanceChanged; };
        }

        private void UpdateNotice(string notice)
        { ((Border)view.FindName("NoticePanel")).Visibility = string.IsNullOrEmpty(notice) ? Visibility.Collapsed : Visibility.Visible; }
        private void OnHelpClick(object sender, RoutedEventArgs args)
        {
            Button button = args.Source as Button;
            if (button == null) return;
            if (Equals(button.Tag, "RemoveAppRule"))
            { model.RemoveApplicationRule(button.DataContext as ApplicationRuleItem); args.Handled = true; return; }
            if (!Equals(button.Tag, "Help")) return;
            if (activeHelp != null) activeHelp.IsOpen = false;
            activeHelp = new ToolTip { Content = button.ToolTip, PlacementTarget = button, StaysOpen = false };
            activeHelp.Style = (Style)view.FindResource(typeof(ToolTip));
            activeHelp.IsOpen = true;
            args.Handled = true;
        }
        private void ApplyAppearance()
        {
            WindowAppearance.Apply(view, this, model.IsDarkAppearance);
            IntPtr handle = new WindowInteropHelper(this).Handle;
            if (handle != IntPtr.Zero) NativeMethods.SetDarkFrame(handle, model.IsDarkAppearance);
        }
        private void OnSystemAppearanceChanged(object sender, UserPreferenceChangedEventArgs args)
        {
            if (closed || Dispatcher.HasShutdownStarted) return;
            Dispatcher.BeginInvoke(new Action(delegate { if (!closed) model.SetSystemAppearance(WindowAppearance.SystemUsesDarkTheme()); }));
        }

        private void SelectPage(int page)
        {
            model.SetPage(page);
            ((StackPanel)view.FindName("FocusPage")).Visibility = page == 0 ? Visibility.Visible : Visibility.Collapsed;
            ((StackPanel)view.FindName("SettingsPage")).Visibility = page == 1 ? Visibility.Visible : Visibility.Collapsed;
            ((StackPanel)view.FindName("ShortcutsPage")).Visibility = page == 2 ? Visibility.Visible : Visibility.Collapsed;
            ((StackPanel)view.FindName("RulesPage")).Visibility = page == 3 ? Visibility.Visible : Visibility.Collapsed;
            ((ScrollViewer)view.FindName("ContentScroll")).ScrollToTop();
        }

        private void RefreshApplications()
        { model.SetAvailableApplications(RunningApplications.Read()); }

        internal void Open()
        {
            if (!IsVisible) Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        }

        internal void CloseForExit() { allowClose = true; Close(); }
    }
}
