using System;
using System.Collections.Generic;
using System.Globalization;

using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public class BranchTreeNodeIcon : UserControl
    {
        public static readonly StyledProperty<bool> IsExpandedProperty =
            AvaloniaProperty.Register<BranchTreeNodeIcon, bool>(nameof(IsExpanded));

        public bool IsExpanded
        {
            get => GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            UpdateContent();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == IsExpandedProperty)
                UpdateContent();
        }

        private void UpdateContent()
        {
            if (DataContext is not ViewModels.BranchTreeNode node)
            {
                Content = null;
                return;
            }

            if (node.Backend is Models.Remote)
            {
                CreateContent(new Thickness(0, 0, 0, 0), "Icons.Remote");
            }
            else if (node.Backend is Models.Branch branch)
            {
                if (branch.IsCurrent)
                    CreateContent(new Thickness(0, 0, 0, 0), "Icons.CheckCircled", Brushes.Green);
                else if (branch.IsLocal && !string.IsNullOrEmpty(branch.WorktreePath))
                    CreateContent(new Thickness(2, 0, 0, 0), "Icons.Branch", Brushes.DarkCyan);
                else
                    CreateContent(new Thickness(2, 0, 0, 0), "Icons.Branch");
            }
            else
            {
                if (node.IsExpanded)
                    CreateContent(new Thickness(0, 2, 0, 0), "Icons.Folder.Open");
                else
                    CreateContent(new Thickness(0, 2, 0, 0), "Icons.Folder");
            }
        }

        private void CreateContent(Thickness margin, string iconKey, IBrush fill = null)
        {
            if (this.FindResource(iconKey) is not StreamGeometry geo)
                return;

            var path = new Path()
            {
                Width = 12,
                Height = 12,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = margin,
                Data = geo,
            };

            if (fill != null)
                path.Fill = fill;

            Content = path;
        }
    }

    public class BranchTreeNodeToggleButton : ToggleButton
    {
        protected override Type StyleKeyOverride => typeof(ToggleButton);

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed &&
                DataContext is ViewModels.BranchTreeNode { IsBranch: false } node)
            {
                var tree = this.FindAncestorOfType<BranchTree>();
                tree?.ToggleNodeIsExpanded(node);
            }

            e.Handled = true;
        }
    }

    public class BranchTreeNodeTrackStatusPresenter : Control
    {
        public static readonly StyledProperty<FontFamily> FontFamilyProperty =
            TextBlock.FontFamilyProperty.AddOwner<BranchTreeNodeTrackStatusPresenter>();

        public FontFamily FontFamily
        {
            get => GetValue(FontFamilyProperty);
            set => SetValue(FontFamilyProperty, value);
        }

        public static readonly StyledProperty<double> FontSizeProperty =
           TextBlock.FontSizeProperty.AddOwner<BranchTreeNodeTrackStatusPresenter>();

        public double FontSize
        {
            get => GetValue(FontSizeProperty);
            set => SetValue(FontSizeProperty, value);
        }

        public static readonly StyledProperty<IBrush> ForegroundProperty =
            AvaloniaProperty.Register<BranchTreeNodeTrackStatusPresenter, IBrush>(nameof(Foreground), Brushes.White);

        public IBrush Foreground
        {
            get => GetValue(ForegroundProperty);
            set => SetValue(ForegroundProperty, value);
        }

        public static readonly StyledProperty<IBrush> BackgroundProperty =
            AvaloniaProperty.Register<BranchTreeNodeTrackStatusPresenter, IBrush>(nameof(Background), Brushes.White);

        public IBrush Background
        {
            get => GetValue(BackgroundProperty);
            set => SetValue(BackgroundProperty, value);
        }

        public override void Render(DrawingContext context)
        {
            base.Render(context);

            if (_label != null)
            {
                context.DrawRectangle(Background, null, new RoundedRect(new Rect(8, 0, _label.Width + 18, 18), new CornerRadius(9)));
                context.DrawText(_label, new Point(17, 9 - _label.Height * 0.5));
            }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == FontSizeProperty ||
                change.Property == FontFamilyProperty ||
                change.Property == ForegroundProperty)
                InvalidateMeasure();
            else if (change.Property == BackgroundProperty)
                InvalidateVisual();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            InvalidateMeasure();
            InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _label = null;

            if (DataContext is ViewModels.BranchTreeNode { Backend: Models.Branch { IsLocal: true } branch })
            {
                var desc = branch.IsUpstreamInSync ? "=" : branch.TrackStatusDescription;
                if (!string.IsNullOrEmpty(desc))
                {
                    _label = new FormattedText(
                        desc,
                        CultureInfo.CurrentCulture,
                        FlowDirection.LeftToRight,
                        new Typeface(FontFamily),
                        FontSize,
                        Foreground);
                }
            }

            return _label != null ? new Size(_label.Width + 18 /* Padding */ + 16 /* Margin */, 18) : new Size(0, 0);
        }

        private FormattedText _label = null;
    }

    public class BranchTreeNodeTrackStatusTooltip : TextBlock
    {
        protected override Type StyleKeyOverride => typeof(TextBlock);

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            Text = string.Empty;

            if (DataContext is not Models.Branch branch || !(branch.IsUpstreamInSync || branch.IsTrackStatusVisible))
            {
                SetCurrentValue(IsVisibleProperty, false);
                return;
            }

            var ahead = branch.Ahead.Count;
            var behind = branch.Behind.Count;
            if (branch.IsUpstreamInSync)
                Text = "Up to date";
            else if (ahead > 0)
                Text = behind > 0 ? string.Format("{0} commit(s) ahead, {1} commit(s) behind", ahead, behind) : string.Format("{0} commit(s) ahead", ahead);
            else
                Text = string.Format("{0} commit(s) behind", behind);

            SetCurrentValue(IsVisibleProperty, true);
        }
    }

    public class BranchTreeNodeDescription : TextBlock
    {
        protected override Type StyleKeyOverride => typeof(TextBlock);

        public BranchTreeNodeDescription()
        {
            IsVisible = false;
        }

        protected override async void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);

            var visible = false;

            do
            {
                if (DataContext is not Models.Branch branch)
                    break;

                if (e.Root is not PopupRoot { Parent: Popup { Parent: Border owner } })
                    break;

                var tree = owner.FindAncestorOfType<BranchTree>();
                if (tree is not { DataContext: ViewModels.Repository repo })
                    break;

                var description = await new Commands.Config(repo.FullPath).GetAsync($"branch.{branch.Name}.description");
                if (string.IsNullOrEmpty(description))
                    break;

                Text = description;
                visible = true;
            } while (false);

            SetCurrentValue(IsVisibleProperty, visible);
        }
    }

    public partial class BranchTree : UserControl
    {
        public static readonly DirectProperty<BranchTree, List<ViewModels.BranchTreeNode>> NodesProperty =
            AvaloniaProperty.RegisterDirect<BranchTree, List<ViewModels.BranchTreeNode>>(
                nameof(Nodes),
                static o => o.Nodes,
                static (o, v) => o.Nodes = v);

        public List<ViewModels.BranchTreeNode> Nodes
        {
            get => _nodes;
            set => SetAndRaise(NodesProperty, ref _nodes, value);
        }

        public AvaloniaList<ViewModels.BranchTreeNode> Rows
        {
            get;
        } = [];

        public static readonly RoutedEvent<RoutedEventArgs> SelectionChangedEvent =
            RoutedEvent.Register<BranchTree, RoutedEventArgs>(nameof(SelectionChanged), RoutingStrategies.Tunnel | RoutingStrategies.Bubble);

        public event EventHandler<RoutedEventArgs> SelectionChanged
        {
            add { AddHandler(SelectionChangedEvent, value); }
            remove { RemoveHandler(SelectionChangedEvent, value); }
        }

        public static readonly RoutedEvent<RoutedEventArgs> RowsChangedEvent =
            RoutedEvent.Register<BranchTree, RoutedEventArgs>(nameof(RowsChanged), RoutingStrategies.Tunnel | RoutingStrategies.Bubble);

        public event EventHandler<RoutedEventArgs> RowsChanged
        {
            add { AddHandler(RowsChangedEvent, value); }
            remove { RemoveHandler(RowsChangedEvent, value); }
        }

        public static readonly RoutedEvent<RoutedEventArgs> SearchRequestedEvent =
            RoutedEvent.Register<BranchTree, RoutedEventArgs>(nameof(SearchRequested), RoutingStrategies.Tunnel | RoutingStrategies.Bubble);

        public event EventHandler<RoutedEventArgs> SearchRequested
        {
            add { AddHandler(SearchRequestedEvent, value); }
            remove { RemoveHandler(SearchRequestedEvent, value); }
        }

        public BranchTree()
        {
            InitializeComponent();
        }

        public void Select(Models.Branch branch, bool focus = false)
        {
            if (branch == null)
                return;

            var treePath = new List<ViewModels.BranchTreeNode>();
            FindTreePath(treePath, _nodes, branch.Name, 0);

            if (treePath.Count == 0)
                return;

            var oldRowCount = Rows.Count;
            var rows = Rows;
            for (var i = 0; i < treePath.Count - 1; i++)
            {
                var node = treePath[i];
                if (!node.IsExpanded)
                {
                    node.IsExpanded = true;

                    var idx = rows.IndexOf(node);
                    var subtree = new List<ViewModels.BranchTreeNode>();
                    MakeRows(subtree, node.Children, node.Depth + 1);
                    rows.InsertRange(idx + 1, subtree);
                }
            }

            var target = treePath[^1];
            BranchesPresenter.SelectedItem = target;

            if (oldRowCount != rows.Count)
                RaiseEvent(new RoutedEventArgs(RowsChangedEvent));

            if (focus)
                BranchesPresenter.UpdateLayout();

            BranchesPresenter.ScrollIntoView(target);
            if (focus && BranchesPresenter.ContainerFromItem(target)?.Focus() != true)
                BranchesPresenter.Focus();
        }

        public void UnselectAll()
        {
            BranchesPresenter.SelectedItem = null;
        }

        public void ToggleNodeIsExpanded(ViewModels.BranchTreeNode node)
        {
            _disableSelectionChangingEvent = true;
            node.IsExpanded = !node.IsExpanded;

            var rows = Rows;
            var depth = node.Depth;
            var idx = rows.IndexOf(node);
            if (idx == -1)
                return;

            if (node.IsExpanded)
            {
                var subtree = new List<ViewModels.BranchTreeNode>();
                MakeRows(subtree, node.Children, depth + 1);
                rows.InsertRange(idx + 1, subtree);
            }
            else
            {
                var removeCount = 0;
                for (int i = idx + 1; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (row.Depth <= depth)
                        break;

                    row.IsSelected = false;
                    removeCount++;
                }
                rows.RemoveRange(idx + 1, removeCount);
            }

            var repo = DataContext as ViewModels.Repository;
            repo?.UpdateBranchNodeIsExpanded(node);

            RaiseEvent(new RoutedEventArgs(RowsChangedEvent));
            _disableSelectionChangingEvent = false;
        }

        protected override void OnSizeChanged(SizeChangedEventArgs e)
        {
            base.OnSizeChanged(e);

            if (Bounds.Height >= 23.0)
                BranchesPresenter.Height = Bounds.Height;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == NodesProperty)
            {
                Rows.Clear();

                if (_nodes is { Count: > 0 })
                {
                    var rows = new List<ViewModels.BranchTreeNode>();
                    MakeRows(rows, _nodes, 0);
                    Rows.AddRange(rows);
                }

                RaiseEvent(new RoutedEventArgs(RowsChangedEvent));
            }
            else if (change.Property == IsVisibleProperty)
            {
                RaiseEvent(new RoutedEventArgs(RowsChangedEvent));
            }
        }

        private async void OnNodePointerPressed(object sender, PointerPressedEventArgs e)
        {
            var ctrl = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
            var compare = e.KeyModifiers == ctrl;
            if (!compare && (e.KeyModifiers.HasFlag(ctrl) || e.KeyModifiers.HasFlag(KeyModifiers.Shift)))
                return;

            var p = e.GetCurrentPoint(this);
            if (!p.Properties.IsLeftButtonPressed)
                return;

            if (DataContext is not ViewModels.Repository repo)
                return;

            if (sender is not Border { DataContext: ViewModels.BranchTreeNode node })
                return;

            if (node.Backend is not Models.Branch branch)
                return;

            if (!compare)
                repo.SelectBranch(branch);
            else if (!branch.IsDetachedHead)
                await repo.CompareBranchAsync(branch);
        }

        private void OnNodesSelectionChanged(object _, SelectionChangedEventArgs e)
        {
            if (_disableSelectionChangingEvent)
                return;

            var repo = DataContext as ViewModels.Repository;
            if (repo?.Settings == null)
                return;

            foreach (var item in e.AddedItems)
            {
                if (item is ViewModels.BranchTreeNode node)
                    node.IsSelected = true;
            }

            foreach (var item in e.RemovedItems)
            {
                if (item is ViewModels.BranchTreeNode node)
                    node.IsSelected = false;
            }

            var selected = BranchesPresenter.SelectedItems;
            if (selected == null || selected.Count == 0)
                return;

            ViewModels.BranchTreeNode prev = null;
            foreach (var row in Rows)
            {
                if (row.IsSelected)
                {
                    if (prev is { IsSelected: true })
                    {
                        var prevTop = prev.CornerRadius.TopLeft;
                        prev.CornerRadius = new CornerRadius(prevTop, 0);
                        row.CornerRadius = new CornerRadius(0, 4);
                    }
                    else
                    {
                        row.CornerRadius = new CornerRadius(4);
                    }
                }

                prev = row;
            }

            RaiseEvent(new RoutedEventArgs(SelectionChangedEvent));
        }

        private void OnTreeContextRequested(object _1, ContextRequestedEventArgs _2)
        {
            var repo = DataContext as ViewModels.Repository;
            if (repo?.Settings == null)
                return;

            var selected = BranchesPresenter.SelectedItems;
            if (selected == null || selected.Count == 0)
                return;

            if (selected.Count == 1 && selected[0] is ViewModels.BranchTreeNode { Backend: Models.Remote remote })
            {
                CreateContextMenuForRemote(repo, remote).Open(this);
                return;
            }

            var branches = new List<Models.Branch>();
            foreach (var item in selected)
            {
                if (item is ViewModels.BranchTreeNode node)
                    CollectBranchesInNode(branches, node);
            }

            if (branches.Count == 1)
            {
                var branch = branches[0];
                var menu = branch.IsLocal ? CreateContextMenuForLocalBranch(repo, branch) : CreateContextMenuForRemoteBranch(repo, branch);
                menu.Open(this);
            }
            else
            {
                var menu = new ContextMenu();

                if (branches.Count == 2)
                {
                    var compare = new MenuItem();
                    compare.Header = "Compare selected 2 branches";
                    compare.Icon = this.CreateMenuIcon("Icons.Compare");
                    compare.Click += (_, ev) =>
                    {
                        this.ShowWindow(new ViewModels.Compare(repo, branches[0], branches[1]));
                        ev.Handled = true;
                    };
                    menu.Items.Add(compare);
                }

                if (branches.Find(x => x.IsCurrent) == null)
                {
                    var mergeMulti = new MenuItem();
                    mergeMulti.Header = string.Format("Merge selected {0} branches into current...", branches.Count);
                    mergeMulti.Icon = this.CreateMenuIcon("Icons.Merge");
                    mergeMulti.Click += (_, ev) =>
                    {
                        repo.MergeMultipleBranches(branches);
                        ev.Handled = true;
                    };

                    var deleteMulti = new MenuItem();
                    deleteMulti.Header = string.Format("Delete selected {0} branches...", branches.Count);
                    deleteMulti.Icon = this.CreateMenuIcon("Icons.Clear");
                    deleteMulti.Tag = "Delete/Back";
                    deleteMulti.Click += (_, ev) =>
                    {
                        repo.DeleteMultipleBranches(branches, branches[0].IsLocal);
                        ev.Handled = true;
                    };

                    menu.Items.Add(mergeMulti);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(deleteMulti);
                }

                if (menu.Items.Count > 0)
                    menu.Open(this);
            }
        }

        private void OnTreeKeyDown(object _, KeyEventArgs e)
        {
            var cmdKey = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
            if (e.Key == Key.F && e.KeyModifiers == cmdKey)
            {
                RaiseEvent(new RoutedEventArgs(SearchRequestedEvent));
                e.Handled = true;
            }
            else if ((e.Key == Key.Delete || e.Key == Key.Back) && e.KeyModifiers == KeyModifiers.None)
            {
                var repo = DataContext as ViewModels.Repository;
                if (repo?.Settings == null)
                    return;

                var selected = BranchesPresenter.SelectedItems;
                if (selected == null || selected.Count == 0)
                    return;

                if (selected.Count == 1 && selected[0] is ViewModels.BranchTreeNode { Backend: Models.Remote remote })
                {
                    repo.DeleteRemote(remote);
                    e.Handled = true;
                    return;
                }

                var branches = new List<Models.Branch>();
                foreach (var item in selected)
                {
                    if (item is ViewModels.BranchTreeNode node)
                        CollectBranchesInNode(branches, node);
                }

                if (branches.Find(x => x.IsCurrent) != null)
                    return;

                if (branches.Count == 1)
                    repo.DeleteBranch(branches[0]);
                else
                    repo.DeleteMultipleBranches(branches, branches[0].IsLocal);

                e.Handled = true;
            }
            else if (e.Key == Key.F2 && e.KeyModifiers == KeyModifiers.None)
            {
                var repo = DataContext as ViewModels.Repository;
                if (repo?.Settings == null)
                    return;

                var selected = BranchesPresenter.SelectedItems;
                if (selected == null || selected.Count != 1)
                    return;

                if (selected[0] is ViewModels.BranchTreeNode { Backend: Models.Branch { IsLocal: true } branch })
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.RenameBranch(repo, branch));

                    e.Handled = true;
                }
            }
            else if (e.Key == Key.C && e.KeyModifiers == cmdKey)
            {
                var selected = BranchesPresenter.SelectedItems;
                if (selected == null)
                    return;

                var branches = new List<Models.Branch>();
                foreach (var item in selected)
                {
                    if (item is ViewModels.BranchTreeNode node)
                        CollectBranchesInNode(branches, node);
                }

                if (branches.Count == 1)
                {
                    var _1 = this.CopyTextAsync(branches[0].Name);
                    e.Handled = true;
                }
            }
        }

        private async void OnDoubleTappedBranchNode(object sender, TappedEventArgs _)
        {
            if (sender is Grid { DataContext: ViewModels.BranchTreeNode node })
            {
                if (node.Backend is Models.Branch branch)
                {
                    if (branch.IsCurrent)
                        return;

                    if (DataContext is ViewModels.Repository { Settings: not null } repo)
                        await repo.CheckoutBranchAsync(branch);
                }
                else
                {
                    ToggleNodeIsExpanded(node);
                }
            }
        }

        private void MakeRows(List<ViewModels.BranchTreeNode> rows, List<ViewModels.BranchTreeNode> nodes, int depth)
        {
            foreach (var node in nodes)
            {
                node.Depth = depth;
                node.IsSelected = false;
                rows.Add(node);

                if (!node.IsExpanded || node.Backend is Models.Branch)
                    continue;

                MakeRows(rows, node.Children, depth + 1);
            }
        }

        private void CollectBranchesInNode(List<Models.Branch> outs, ViewModels.BranchTreeNode node)
        {
            if (node.Backend is Models.Branch branch && !outs.Contains(branch))
            {
                outs.Add(branch);
                return;
            }

            foreach (var sub in node.Children)
                CollectBranchesInNode(outs, sub);
        }

        private void FindTreePath(List<ViewModels.BranchTreeNode> outPath, List<ViewModels.BranchTreeNode> collection, string path, int start)
        {
            if (start >= path.Length)
                return;

            var sepIdx = path.IndexOf('/', start);
            var name = sepIdx < 0 ? path.Substring(start) : path.Substring(start, sepIdx - start);
            foreach (var node in collection)
            {
                if (node.Name.Equals(name, StringComparison.Ordinal))
                {
                    outPath.Add(node);
                    if (sepIdx >= 0)
                        FindTreePath(outPath, node.Children, path, sepIdx + 1);
                    break;
                }
            }
        }

        private ContextMenu CreateContextMenuForLocalBranch(ViewModels.Repository repo, Models.Branch branch)
        {
            var current = repo.CurrentBranch;
            var menu = new ContextMenu();
            var upstream = !string.IsNullOrEmpty(branch.Upstream) ? repo.Branches.Find(x => x.FullName.Equals(branch.Upstream, StringComparison.Ordinal)) : null;

            var push = new MenuItem();
            push.Header = string.Format("Push ${0}$...", branch.Name);
            push.Icon = this.CreateMenuIcon("Icons.Push");
            push.IsEnabled = repo.Remotes.Count > 0;
            push.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Push(repo, branch));
                e.Handled = true;
            };

            if (branch.IsCurrent)
            {
                if (!repo.IsBare)
                {
                    if (upstream != null)
                    {
                        var fastForward = new MenuItem();
                        fastForward.Header = string.Format("Fast-Forward to ${0}$", upstream.FriendlyName);
                        fastForward.Icon = this.CreateMenuIcon("Icons.FastForward");
                        fastForward.IsEnabled = branch.Ahead.Count == 0 && branch.Behind.Count > 0;
                        fastForward.Click += async (_, e) =>
                        {
                            if (repo.CanCreatePopup())
                                await repo.ShowAndStartPopupAsync(new ViewModels.Merge(repo, upstream, branch.Name, true));
                            e.Handled = true;
                        };

                        var pull = new MenuItem();
                        pull.Header = string.Format("Pull ${0}$...", upstream.FriendlyName);
                        pull.Icon = this.CreateMenuIcon("Icons.Pull");
                        pull.Click += (_, e) =>
                        {
                            if (repo.CanCreatePopup())
                                repo.ShowPopup(new ViewModels.Pull(repo, null));
                            e.Handled = true;
                        };

                        menu.Items.Add(fastForward);
                        menu.Items.Add(new MenuItem() { Header = "-" });
                        menu.Items.Add(pull);
                    }
                }

                menu.Items.Add(push);
                menu.Items.Add(new MenuItem() { Header = "-" });

                var type = repo.GetGitFlowType(branch);
                if (type != Models.GitFlowBranchType.None)
                {
                    var finish = new MenuItem();
                    finish.Header = string.Format("Git Flow - Finish ${0}$...", branch.Name);
                    finish.Icon = this.CreateMenuIcon("Icons.GitFlow.Finish");
                    finish.IsEnabled = !repo.IsBare;
                    finish.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.GitFlowFinish(repo, branch, type));
                        e.Handled = true;
                    };
                    menu.Items.Add(finish);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                if (upstream != null)
                {
                    var compareWithUpstream = new MenuItem();
                    compareWithUpstream.Header = string.Format("Compare with ${0}$", upstream.FriendlyName);
                    compareWithUpstream.Icon = this.CreateMenuIcon("Icons.Compare");
                    compareWithUpstream.Click += (_, _) =>
                    {
                        this.ShowWindow(new ViewModels.Compare(repo, upstream, branch));
                    };
                    menu.Items.Add(compareWithUpstream);
                }

                var compareWith = new MenuItem();
                compareWith.Header = "Compare with...";
                compareWith.Icon = this.CreateMenuIcon("Icons.Compare");
                compareWith.Click += (_, _) =>
                {
                    new ViewModels.CompareCommandPalette(repo, branch).Open();
                };
                menu.Items.Add(compareWith);
            }
            else
            {
                var hasNoWorktree = string.IsNullOrEmpty(branch.WorktreePath);

                var checkout = new MenuItem();
                checkout.Header = hasNoWorktree ? $"Checkout ${branch.Name}$..." : $"Switch to ${branch.Name}$ (worktree)";
                checkout.Icon = this.CreateMenuIcon("Icons.Check");
                checkout.IsEnabled = !repo.IsBare || !hasNoWorktree;
                checkout.Click += async (_, e) =>
                {
                    await repo.CheckoutBranchAsync(branch);
                    e.Handled = true;
                };
                menu.Items.Add(checkout);

                if (hasNoWorktree)
                {
                    var checkoutAsWorktree = new MenuItem();
                    checkoutAsWorktree.Header = string.Format("Checkout ${0}$ as worktree...", branch.Name);
                    checkoutAsWorktree.Icon = this.CreateMenuIcon("Icons.Worktree.Add");
                    checkoutAsWorktree.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.CheckoutAsWorktree(repo, branch));

                        e.Handled = true;
                    };
                    menu.Items.Add(checkoutAsWorktree);
                }
                menu.Items.Add(new MenuItem() { Header = "-" });

                if (upstream != null && hasNoWorktree)
                {
                    var fastForward = new MenuItem();
                    fastForward.Header = string.Format("Fast-Forward to ${0}$", upstream.FriendlyName);
                    fastForward.Icon = this.CreateMenuIcon("Icons.FastForward");
                    fastForward.IsEnabled = branch.Ahead.Count == 0 && branch.Behind.Count > 0;
                    fastForward.Click += async (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            await repo.ShowAndStartPopupAsync(new ViewModels.ResetWithoutCheckout(repo, branch, upstream));
                        e.Handled = true;
                    };
                    menu.Items.Add(fastForward);

                    var fetchInto = new MenuItem();
                    fetchInto.Header = string.Format("Fetch ${0}$ into ${1}$", upstream.FriendlyName, branch.Name);
                    fetchInto.Icon = this.CreateMenuIcon("Icons.Fetch");
                    fetchInto.IsEnabled = branch.Ahead.Count == 0;
                    fetchInto.Click += async (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            await repo.ShowAndStartPopupAsync(new ViewModels.FetchInto(repo, branch, upstream));
                        e.Handled = true;
                    };

                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(fetchInto);
                }

                menu.Items.Add(push);

                if (!repo.IsBare)
                {
                    var merge = new MenuItem();
                    merge.Header = string.Format("Merge ${0}$ into ${1}$...", branch.Name, current.Name);
                    merge.Icon = this.CreateMenuIcon("Icons.Merge");
                    merge.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.Merge(repo, branch, current.Name, false));
                        e.Handled = true;
                    };

                    var rebase = new MenuItem();
                    rebase.Header = string.Format("Rebase ${0}$ on ${1}$...", current.Name, branch.Name);
                    rebase.Icon = this.CreateMenuIcon("Icons.Rebase");
                    rebase.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.Rebase(repo, current, branch));
                        e.Handled = true;
                    };

                    var interactiveRebase = new MenuItem();
                    interactiveRebase.Header = string.Format("Interactively Rebase ${0}$ on ${1}$", current.Name, branch.Name);
                    interactiveRebase.Icon = this.CreateMenuIcon("Icons.InteractiveRebase");
                    interactiveRebase.IsEnabled = !current.Head.Equals(branch.Head, StringComparison.Ordinal);
                    interactiveRebase.Click += async (_, e) =>
                    {
                        var commit = await new Commands.QuerySingleCommit(repo.FullPath, branch.Head).GetResultAsync();
                        await this.ShowDialogAsync(new ViewModels.InteractiveRebase(repo, commit));
                        e.Handled = true;
                    };

                    menu.Items.Add(merge);
                    menu.Items.Add(rebase);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(interactiveRebase);

                    var type = repo.GetGitFlowType(branch);
                    if (type != Models.GitFlowBranchType.None)
                    {
                        var finish = new MenuItem();
                        finish.Header = string.Format("Git Flow - Finish ${0}$...", branch.Name);
                        finish.Icon = this.CreateMenuIcon("Icons.GitFlow.Finish");
                        finish.IsEnabled = !repo.IsBare || !hasNoWorktree;
                        finish.Click += (_, e) =>
                        {
                            if (repo.CanCreatePopup())
                                repo.ShowPopup(new ViewModels.GitFlowFinish(repo, branch, type));
                            e.Handled = true;
                        };
                        menu.Items.Add(new MenuItem() { Header = "-" });
                        menu.Items.Add(finish);
                    }
                }

                if (hasNoWorktree)
                {
                    var selectedCommit = repo.GetSelectedCommitInHistory();
                    if (selectedCommit != null && !selectedCommit.SHA.Equals(branch.Head, StringComparison.Ordinal))
                    {
                        var move = new MenuItem();
                        move.Header = string.Format("Reset ${0}$ to ${1}$...", branch.Name, selectedCommit.SHA.Substring(0, 10));
                        move.Icon = this.CreateMenuIcon("Icons.Reset");
                        move.Click += (_, e) =>
                        {
                            if (repo.CanCreatePopup())
                                repo.ShowPopup(new ViewModels.ResetWithoutCheckout(repo, branch, selectedCommit));
                            e.Handled = true;
                        };
                        menu.Items.Add(new MenuItem() { Header = "-" });
                        menu.Items.Add(move);
                    }
                }

                menu.Items.Add(new MenuItem() { Header = "-" });

                var compareWithCurrent = new MenuItem();
                compareWithCurrent.Header = "Compare with HEAD";
                compareWithCurrent.Icon = this.CreateMenuIcon("Icons.Compare");
                compareWithCurrent.Click += (_, _) =>
                {
                    this.ShowWindow(new ViewModels.Compare(repo, branch, current));
                };
                menu.Items.Add(compareWithCurrent);

                if (upstream != null)
                {
                    var compareWithUpstream = new MenuItem();
                    compareWithUpstream.Header = string.Format("Compare with ${0}$", upstream.FriendlyName);
                    compareWithUpstream.Icon = this.CreateMenuIcon("Icons.Compare");
                    compareWithUpstream.Click += (_, _) =>
                    {
                        this.ShowWindow(new ViewModels.Compare(repo, upstream, branch));
                    };
                    menu.Items.Add(compareWithUpstream);
                }

                var compareWith = new MenuItem();
                compareWith.Header = "Compare with...";
                compareWith.Icon = this.CreateMenuIcon("Icons.Compare");
                compareWith.Click += (_, _) =>
                {
                    new ViewModels.CompareCommandPalette(repo, branch).Open();
                };
                menu.Items.Add(compareWith);
            }

            if (!branch.IsDetachedHead)
            {
                var pin = new MenuItem();
                pin.Header = repo.IsBranchPinned(branch)
                    ? string.Format("Unpin ${0}$", branch.Name)
                    : string.Format("Pin ${0}$", branch.Name);
                pin.Icon = this.CreateMenuIcon("Icons.Pin");
                pin.Click += (_, e) =>
                {
                    repo.TogglePinBranch(branch);
                    e.Handled = true;
                };

                var editDescription = new MenuItem();
                editDescription.Header = string.Format("Edit description for ${0}$...", branch.Name);
                editDescription.Icon = this.CreateMenuIcon("Icons.Edit");
                editDescription.Click += async (_, e) =>
                {
                    var desc = await new Commands.Config(repo.FullPath).GetAsync($"branch.{branch.Name}.description");
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.EditBranchDescription(repo, branch, desc));
                    e.Handled = true;
                };

                var rename = new MenuItem();
                rename.Header = string.Format("Rename ${0}$...", branch.Name);
                rename.Icon = this.CreateMenuIcon("Icons.Rename");
                rename.Tag = "F2";
                rename.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.RenameBranch(repo, branch));
                    e.Handled = true;
                };

                var delete = new MenuItem();
                delete.Header = string.Format("Delete ${0}$...", branch.Name);
                delete.Icon = this.CreateMenuIcon("Icons.Clear");
                delete.Tag = "Delete/Back";
                delete.IsEnabled = !branch.IsCurrent;
                delete.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.DeleteBranch(repo, branch));
                    e.Handled = true;
                };

                menu.Items.Add(new MenuItem() { Header = "-" });
                menu.Items.Add(pin);
                menu.Items.Add(editDescription);
                menu.Items.Add(rename);
                menu.Items.Add(delete);
            }

            var createBranch = new MenuItem();
            createBranch.Icon = this.CreateMenuIcon("Icons.Branch.Add");
            createBranch.Header = "Create Branch...";
            createBranch.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CreateBranch(repo, branch));
                e.Handled = true;
            };

            var createTag = new MenuItem();
            createTag.Icon = this.CreateMenuIcon("Icons.Tag.Add");
            createTag.Header = "Create Tag...";
            createTag.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CreateTag(repo, branch));
                e.Handled = true;
            };

            menu.Items.Add(new MenuItem() { Header = "-" });
            menu.Items.Add(createBranch);
            menu.Items.Add(createTag);

            if (upstream != null)
            {
                var remote = repo.Remotes.Find(x => x.Name.Equals(upstream.Remote, StringComparison.Ordinal));
                if (remote != null && remote.TryGetCreatePullRequestURL(out var prURL, upstream.Name))
                {
                    var createPR = new MenuItem();
                    createPR.Header = string.Format("Create PR for upstream ${0}$...", upstream.FriendlyName);
                    createPR.Icon = this.CreateMenuIcon("Icons.CreatePR");
                    createPR.Click += (_, e) =>
                    {
                        Native.OS.OpenBrowser(prURL);
                        e.Handled = true;
                    };

                    menu.Items.Add(createPR);
                }
            }
            menu.Items.Add(new MenuItem() { Header = "-" });
            TryToAddCustomActionsToBranchContextMenu(repo, menu, branch);

            if (!repo.IsBare)
            {
                var remoteBranches = new List<Models.Branch>();
                foreach (var b in repo.Branches)
                {
                    if (!b.IsLocal)
                        remoteBranches.Add(b);
                }

                if (remoteBranches.Count > 0)
                {
                    var tracking = new MenuItem();
                    tracking.Header = "Set Tracking Branch...";
                    tracking.Icon = this.CreateMenuIcon("Icons.Track");
                    tracking.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.SetUpstream(repo, branch, remoteBranches));
                        e.Handled = true;
                    };
                    menu.Items.Add(tracking);
                }
            }

            var archive = new MenuItem();
            archive.Icon = this.CreateMenuIcon("Icons.Archive");
            archive.Header = "Archive...";
            archive.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Archive(repo, branch));
                e.Handled = true;
            };
            menu.Items.Add(archive);
            menu.Items.Add(new MenuItem() { Header = "-" });

            var copy = new MenuItem();
            copy.Header = "Copy Branch Name";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(branch.Name);
                e.Handled = true;
            };
            menu.Items.Add(copy);

            return menu;
        }

        private ContextMenu CreateContextMenuForRemote(ViewModels.Repository repo, Models.Remote remote)
        {
            var menu = new ContextMenu();

            if (remote.TryGetVisitURL(out string visitURL))
            {
                var visit = new MenuItem();
                visit.Header = "Open In Browser";
                visit.Icon = this.CreateMenuIcon("Icons.OpenWith");
                visit.Click += (_, e) =>
                {
                    Native.OS.OpenBrowser(visitURL);
                    e.Handled = true;
                };

                menu.Items.Add(visit);
                menu.Items.Add(new MenuItem() { Header = "-" });
            }

            var fetch = new MenuItem();
            fetch.Header = "Fetch";
            fetch.Icon = this.CreateMenuIcon("Icons.Fetch");
            fetch.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Fetch(repo, remote));
                e.Handled = true;
            };

            var prune = new MenuItem();
            prune.Header = "Prune";
            prune.Icon = this.CreateMenuIcon("Icons.Clean");
            prune.Click += async (_, e) =>
            {
                if (repo.CanCreatePopup())
                    await repo.ShowAndStartPopupAsync(new ViewModels.PruneRemote(repo, remote));
                e.Handled = true;
            };

            menu.Items.Add(fetch);
            menu.Items.Add(prune);
            menu.Items.Add(new MenuItem() { Header = "-" });

            if (ViewModels.Preferences.Instance.EnableAutoFetch)
            {
                var toggleAutoFetch = new MenuItem();
                toggleAutoFetch.Header = "Enable Auto-Fetch";
                toggleAutoFetch.Icon = this.CreateMenuIcon("Icons.AutoFetch");
                toggleAutoFetch.Tag = remote.DisableAutoFetch ? "OFF" : "ON";
                toggleAutoFetch.Click += async (_, e) =>
                {
                    await repo.ToggleAutoFetchOnRemoteAsync(remote);
                    e.Handled = true;
                };

                menu.Items.Add(toggleAutoFetch);
                menu.Items.Add(new MenuItem() { Header = "-" });
            }

            var edit = new MenuItem();
            edit.Header = "Edit...";
            edit.Icon = this.CreateMenuIcon("Icons.Edit");
            edit.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.EditRemote(repo, remote));
                e.Handled = true;
            };

            var setPushURL = new MenuItem();
            setPushURL.Header = "Set Push URL...";
            setPushURL.Icon = this.CreateMenuIcon("Icons.Link");
            setPushURL.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.SetPushURL(repo, remote));
                e.Handled = true;
            };

            var delete = new MenuItem();
            delete.Header = "Delete...";
            delete.Icon = this.CreateMenuIcon("Icons.Clear");
            delete.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.DeleteRemote(repo, remote));
                e.Handled = true;
            };

            var copy = new MenuItem();
            copy.Header = "Copy URL";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(remote.URL);
                e.Handled = true;
            };

            menu.Items.Add(edit);
            menu.Items.Add(setPushURL);
            menu.Items.Add(delete);
            menu.Items.Add(new MenuItem() { Header = "-" });
            TryToAddCustomActionsToRemoteContextMenu(repo, menu, remote);
            menu.Items.Add(copy);
            return menu;
        }

        public ContextMenu CreateContextMenuForRemoteBranch(ViewModels.Repository repo, Models.Branch branch)
        {
            var menu = new ContextMenu();
            var name = branch.FriendlyName;

            var checkout = new MenuItem();
            checkout.Header = string.Format("Checkout ${0}$...", name);
            checkout.Icon = this.CreateMenuIcon("Icons.Check");
            checkout.IsEnabled = !repo.IsBare;
            checkout.Click += async (_, e) =>
            {
                await repo.CheckoutBranchAsync(branch);
                e.Handled = true;
            };
            menu.Items.Add(checkout);

            var checkoutAsWorktree = new MenuItem();
            checkoutAsWorktree.Header = string.Format("Checkout ${0}$ as worktree...", name);
            checkoutAsWorktree.Icon = this.CreateMenuIcon("Icons.Worktree.Add");
            checkoutAsWorktree.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CheckoutRemoteBranchAsWorktree(repo, branch));

                e.Handled = true;
            };
            menu.Items.Add(checkoutAsWorktree);
            menu.Items.Add(new MenuItem() { Header = "-" });

            if (repo.CurrentBranch is { } current)
            {
                var pull = new MenuItem();
                pull.Header = string.Format("Pull ${0}$ into ${1}$...", name, current.Name);
                pull.Icon = this.CreateMenuIcon("Icons.Pull");
                pull.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.Pull(repo, branch));
                    e.Handled = true;
                };

                var merge = new MenuItem();
                merge.Header = string.Format("Merge ${0}$ into ${1}$...", name, current.Name);
                merge.Icon = this.CreateMenuIcon("Icons.Merge");
                merge.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.Merge(repo, branch, current.Name, false));
                    e.Handled = true;
                };

                var rebase = new MenuItem();
                rebase.Header = string.Format("Rebase ${0}$ on ${1}$...", current.Name, name);
                rebase.Icon = this.CreateMenuIcon("Icons.Rebase");
                rebase.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.Rebase(repo, current, branch));
                    e.Handled = true;
                };

                var interactiveRebase = new MenuItem();
                interactiveRebase.Header = string.Format("Interactively Rebase ${0}$ on ${1}$", current.Name, name);
                interactiveRebase.Icon = this.CreateMenuIcon("Icons.InteractiveRebase");
                interactiveRebase.IsEnabled = !current.Head.Equals(branch.Head, StringComparison.Ordinal);
                interactiveRebase.Click += async (_, e) =>
                {
                    var commit = await new Commands.QuerySingleCommit(repo.FullPath, branch.Head).GetResultAsync();
                    await this.ShowDialogAsync(new ViewModels.InteractiveRebase(repo, commit));
                    e.Handled = true;
                };

                var compareWithHead = new MenuItem();
                compareWithHead.Header = "Compare with HEAD";
                compareWithHead.Icon = this.CreateMenuIcon("Icons.Compare");
                compareWithHead.Click += (_, _) =>
                {
                    this.ShowWindow(new ViewModels.Compare(repo, branch, current));
                };

                var compareWith = new MenuItem();
                compareWith.Header = "Compare with...";
                compareWith.Icon = this.CreateMenuIcon("Icons.Compare");
                compareWith.Click += (_, _) =>
                {
                    new ViewModels.CompareCommandPalette(repo, branch).Open();
                };

                menu.Items.Add(pull);
                menu.Items.Add(merge);
                menu.Items.Add(rebase);
                menu.Items.Add(new MenuItem() { Header = "-" });
                menu.Items.Add(interactiveRebase);
                menu.Items.Add(new MenuItem() { Header = "-" });
                menu.Items.Add(compareWithHead);
                menu.Items.Add(compareWith);
            }

            menu.Items.Add(new MenuItem() { Header = "-" });

            var editDescription = new MenuItem();
            editDescription.Header = string.Format("Edit description for ${0}$...", branch.Name);
            editDescription.Icon = this.CreateMenuIcon("Icons.Edit");
            editDescription.Click += async (_, e) =>
            {
                var desc = await new Commands.Config(repo.FullPath).GetAsync($"branch.{branch.Name}.description");
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.EditBranchDescription(repo, branch, desc));
                e.Handled = true;
            };

            var delete = new MenuItem();
            delete.Header = string.Format("Delete ${0}$...", name);
            delete.Icon = this.CreateMenuIcon("Icons.Clear");
            delete.Tag = "Delete/Back";
            delete.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.DeleteBranch(repo, branch));
                e.Handled = true;
            };

            menu.Items.Add(editDescription);
            menu.Items.Add(delete);
            menu.Items.Add(new MenuItem() { Header = "-" });

            var createBranch = new MenuItem();
            createBranch.Icon = this.CreateMenuIcon("Icons.Branch.Add");
            createBranch.Header = "Create Branch...";
            createBranch.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CreateBranch(repo, branch));
                e.Handled = true;
            };

            var createTag = new MenuItem();
            createTag.Icon = this.CreateMenuIcon("Icons.Tag.Add");
            createTag.Header = "Create Tag...";
            createTag.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CreateTag(repo, branch));
                e.Handled = true;
            };

            menu.Items.Add(createBranch);
            menu.Items.Add(createTag);

            var remote = repo.Remotes.Find(x => x.Name.Equals(branch.Remote, StringComparison.Ordinal));
            if (remote != null && remote.TryGetCreatePullRequestURL(out var prURL, branch.Name))
            {
                var createPR = new MenuItem();
                createPR.Header = "Create PR...";
                createPR.Icon = this.CreateMenuIcon("Icons.CreatePR");
                createPR.Click += (_, e) =>
                {
                    Native.OS.OpenBrowser(prURL);
                    e.Handled = true;
                };

                menu.Items.Add(createPR);
            }

            menu.Items.Add(new MenuItem() { Header = "-" });

            var archive = new MenuItem();
            archive.Icon = this.CreateMenuIcon("Icons.Archive");
            archive.Header = "Archive...";
            archive.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Archive(repo, branch));
                e.Handled = true;
            };

            var copy = new MenuItem();
            copy.Header = "Copy Branch Name";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(name);
                e.Handled = true;
            };

            menu.Items.Add(archive);
            menu.Items.Add(new MenuItem() { Header = "-" });
            TryToAddCustomActionsToBranchContextMenu(repo, menu, branch);
            menu.Items.Add(copy);
            return menu;
        }

        private void TryToAddCustomActionsToBranchContextMenu(ViewModels.Repository repo, ContextMenu menu, Models.Branch branch)
        {
            var actions = repo.GetCustomActions(Models.CustomActionScope.Branch);
            if (actions.Count == 0)
                return;

            var custom = new MenuItem();
            custom.Header = "Custom Action";
            custom.Icon = this.CreateMenuIcon("Icons.Action");

            foreach (var action in actions)
            {
                var (dup, label) = action;
                var item = new MenuItem();
                item.Icon = this.CreateMenuIcon("Icons.Action");
                item.Header = label;
                item.Click += async (_, e) =>
                {
                    await repo.ExecCustomActionAsync(dup, branch);
                    e.Handled = true;
                };

                custom.Items.Add(item);
            }

            menu.Items.Add(custom);
            menu.Items.Add(new MenuItem() { Header = "-" });
        }

        private void TryToAddCustomActionsToRemoteContextMenu(ViewModels.Repository repo, ContextMenu menu, Models.Remote remote)
        {
            var actions = repo.GetCustomActions(Models.CustomActionScope.Remote);
            if (actions.Count == 0)
                return;

            var custom = new MenuItem();
            custom.Header = "Custom Action";
            custom.Icon = this.CreateMenuIcon("Icons.Action");

            foreach (var action in actions)
            {
                var (dup, label) = action;
                var item = new MenuItem();
                item.Icon = this.CreateMenuIcon("Icons.Action");
                item.Header = label;
                item.Click += async (_, e) =>
                {
                    await repo.ExecCustomActionAsync(dup, remote);
                    e.Handled = true;
                };

                custom.Items.Add(item);
            }

            menu.Items.Add(custom);
            menu.Items.Add(new MenuItem() { Header = "-" });
        }

        private List<ViewModels.BranchTreeNode> _nodes = null;
        private bool _disableSelectionChangingEvent = false;
    }
}
