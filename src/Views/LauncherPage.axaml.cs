using System;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public partial class LauncherPage : UserControl
    {
        public LauncherPage()
        {
            InitializeComponent();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            // Keep the content's requested height inside the last full pixel of the layout slot.
            if (double.IsFinite(availableSize.Height) && TopLevel.GetTopLevel(this) is { } topLevel)
            {
                var scale = topLevel.RenderScaling;
                var height = Math.Floor(availableSize.Height * scale + 1e-8) / scale;
                availableSize = availableSize.WithHeight(height);
            }

            return base.MeasureOverride(availableSize);
        }

        private void OnToolBarPointerPressed(object sender, PointerPressedEventArgs e)
        {
            this.FindAncestorOfType<ChromelessWindow>()?.BeginMoveWindow(sender, e);
        }
    }
}
