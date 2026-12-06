using System;

using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public partial class CommitDetailStandalone : ChromelessWindow
    {
        public CommitDetailStandalone()
        {
            CloseOnESC = true;
            InitializeComponent();
        }

        protected override void OnOpened(EventArgs e)
        {
            base.OnOpened(e);

            if (DataContext is not ViewModels.CommitDetail { ActiveTabIndex: 1 })
                return;

            Dispatcher.UIThread.Post(() =>
            {
                if (!IsVisible)
                    return;

                LayoutUpdated += OnInitialChangesLayout;
                OnInitialChangesLayout(this, EventArgs.Empty);
            }, DispatcherPriority.Loaded);
        }

        protected override void OnClosed(EventArgs e)
        {
            LayoutUpdated -= OnInitialChangesLayout;
            base.OnClosed(e);
        }

        private void OnInitialChangesLayout(object sender, EventArgs e)
        {
            if (!IsVisible || DataContext is not ViewModels.CommitDetail { ActiveTabIndex: 1 } ||
                FocusManager?.GetFocusedElement() is TextBox)
            {
                LayoutUpdated -= OnInitialChangesLayout;
                return;
            }

            var list = this.FindDescendantOfType<CommitChanges>()?.FindDescendantOfType<ChangeCollectionView>();
            if (list == null)
                return;

            // The async load and the virtualized rows can become ready on different layout passes.
            if (list.IsKeyboardFocusWithin || (list.TryFocusFirstFile() && list.IsKeyboardFocusWithin))
                LayoutUpdated -= OnInitialChangesLayout;
        }
    }
}
