using System;
using System.Threading.Tasks;

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public partial class WorkingCopyWindow : ChromelessWindow
    {
        public WorkingCopyWindow()
        {
            InitializeComponent();
            AddHandler(KeyDownEvent, OnLocalChangesShortcut, RoutingStrategies.Tunnel);
            AddHandler(KeyDownEvent, OnEscape, RoutingStrategies.Bubble, handledEventsToo: true);
        }

        public static Task ShowAsync(Control source)
        {
            if (TopLevel.GetTopLevel(source) is Launcher owner &&
                source.FindAncestorOfType<LauncherPage>() is { DataContext: ViewModels.LauncherPage page })
            {
                return ShowAsync(owner, page);
            }

            return Task.CompletedTask;
        }

        public static async Task ShowAsync(Launcher owner, ViewModels.LauncherPage page)
        {
            if (!owner.IsVisible || owner.DataContext is not ViewModels.Launcher launcher || launcher.ActivePage != page ||
                page.Data is not ViewModels.Repository { IsBare: false } repo || page.IsWorkingCopyOpen || page.Popup != null)
                return;

            var previousFocus = owner.FocusManager?.GetFocusedElement() as Control;
            var window = new WorkingCopyWindow();
            var workingCopy = repo.WorkingCopy;
            // Set the panel's context before it can inherit the window's LauncherPage context.
            window.WorkingCopyContent.DataContext = workingCopy;
            window.DataContext = page;
            page.IsWorkingCopyOpen = true;
            workingCopy.RequestCloseAfterCommit += window.CloseAfterCommit;

            try
            {
                await window.ShowDialog(owner);
            }
            finally
            {
                workingCopy.RequestCloseAfterCommit -= window.CloseAfterCommit;
                page.IsWorkingCopyOpen = false;
                if (previousFocus is { IsEffectivelyVisible: true } && TopLevel.GetTopLevel(previousFocus) == owner)
                    previousFocus.Focus();
            }
        }

        private void CloseAfterCommit()
        {
            if (IsVisible && DataContext is ViewModels.LauncherPage { Popup: null })
                Close();
        }

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            Dispatcher.UIThread.Post(() =>
            {
                if (IsVisible)
                    WorkingCopyContent.FocusFirstFile();
            }, DispatcherPriority.Loaded);
        }

        private void OnLocalChangesShortcut(object sender, KeyEventArgs e)
        {
            if (e is { Key: Key.Space, KeyModifiers: KeyModifiers.Control })
            {
                e.Handled = true;
                return;
            }

            var cmdKey = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
            if (e.KeyModifiers == cmdKey &&
                DataContext is ViewModels.LauncherPage { Popup: null })
                e.Handled = WorkingCopyContent.TryFocusPane(e.Key);
        }

        private void OnEscape(object sender, KeyEventArgs e)
        {
            if (e is not { Key: Key.Escape, KeyModifiers: KeyModifiers.None })
                return;

            if (DataContext is ViewModels.LauncherPage { Popup: not null } page)
                page.CancelPopup();
            else
                Close();

            e.Handled = true;
        }

        protected override void OnClosing(WindowClosingEventArgs e)
        {
            base.OnClosing(e);

            if (DataContext is not ViewModels.LauncherPage page)
                return;

            if (e.CloseReason is WindowCloseReason.WindowClosing or WindowCloseReason.Undefined &&
                (page.Popup is { InProgress: true } || WorkingCopyContent.DataContext is ViewModels.WorkingCopy { IsCommitting: true }))
            {
                e.Cancel = true;
            }

            if (!e.Cancel)
                page.CancelPopup();
        }
    }
}
