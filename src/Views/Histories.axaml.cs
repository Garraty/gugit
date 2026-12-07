using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

namespace SourceGit.Views
{
    public class HistoriesLayout : Grid
    {
        public static readonly DirectProperty<HistoriesLayout, bool> UseHorizontalProperty =
            AvaloniaProperty.RegisterDirect<HistoriesLayout, bool>(
                nameof(UseHorizontal),
                static o => o.UseHorizontal,
                static (o, v) => o.UseHorizontal = v);

        public bool UseHorizontal
        {
            get => _useHorizontal;
            set => SetAndRaise(UseHorizontalProperty, ref _useHorizontal, value);
        }

        protected override Type StyleKeyOverride => typeof(Grid);

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == UseHorizontalProperty && IsLoaded)
                RefreshLayout();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            RefreshLayout();
        }

        private void RefreshLayout()
        {
            if (UseHorizontal)
            {
                var rowSpan = RowDefinitions.Count;
                for (int i = 0; i < Children.Count; i++)
                {
                    var child = Children[i];
                    child.SetValue(RowProperty, 0);
                    child.SetValue(RowSpanProperty, rowSpan);
                    child.SetValue(ColumnProperty, i);
                    child.SetValue(ColumnSpanProperty, 1);

                    if (child is GridSplitter splitter)
                        splitter.BorderThickness = new Thickness(1, 0, 0, 0);
                }
            }
            else
            {
                var colSpan = ColumnDefinitions.Count;
                for (int i = 0; i < Children.Count; i++)
                {
                    var child = Children[i];
                    child.SetValue(RowProperty, i);
                    child.SetValue(RowSpanProperty, 1);
                    child.SetValue(ColumnProperty, 0);
                    child.SetValue(ColumnSpanProperty, colSpan);

                    if (child is GridSplitter splitter)
                        splitter.BorderThickness = new Thickness(0, 1, 0, 0);
                }
            }
        }

        private bool _useHorizontal = false;
    }

    public class HistoriesCommitList : DataGrid
    {
        public static readonly DirectProperty<HistoriesCommitList, IList<object>> HistoryRowsProperty =
            AvaloniaProperty.RegisterDirect<HistoriesCommitList, IList<object>>(
                nameof(HistoryRows), static o => o.HistoryRows, static (o, v) => o.HistoryRows = v);

        public IList<object> HistoryRows
        {
            get => _historyRows;
            set
            {
                if (!SetAndRaise(HistoryRowsProperty, ref _historyRows, value))
                    return;

                if (DataContext is ViewModels.Histories { DetailContext: ViewModels.WorkingCopyHistoryRow row } &&
                    value != null && value.Contains(row))
                {
                    var previous = _ignoreSelectionChanged;
                    _ignoreSelectionChanged = true;
                    ItemsSource = value;
                    SelectedItem = row;
                    _ignoreSelectionChanged = previous;
                }
                else
                {
                    ItemsSource = value;
                }
            }
        }

        public static readonly DirectProperty<HistoriesCommitList, List<Models.Commit>> SelectedCommitsProperty =
            AvaloniaProperty.RegisterDirect<HistoriesCommitList, List<Models.Commit>>(
                nameof(SelectedCommits),
                static o => o.SelectedCommits,
                static (o, v) => o.SelectedCommits = v);

        public List<Models.Commit> SelectedCommits
        {
            get => _selectedCommits;
            set => SetAndRaise(SelectedCommitsProperty, ref _selectedCommits, value);
        }

        protected override Type StyleKeyOverride => typeof(DataGrid);

        public HistoriesCommitList()
        {
            SelectionMode = DataGridSelectionMode.Extended;
            CanUserReorderColumns = false;
            CanUserResizeColumns = false;
            CanUserSortColumns = false;
            AutoGenerateColumns = false;
            IsReadOnly = true;
            HeadersVisibility = DataGridHeadersVisibility.Column;
            ClipboardCopyMode = DataGridClipboardCopyMode.None;
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }

        protected override void OnLoaded(RoutedEventArgs e)
        {
            base.OnLoaded(e);
            if (DataContext is ViewModels.Histories { DetailContext: ViewModels.WorkingCopyHistoryRow row } &&
                ItemsSource is IList<object> items && items.Contains(row))
                SelectedItem = row;
            else
                ApplySelection();
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == SelectedCommitsProperty && IsLoaded && !_ignoreSelectionChanged)
            {
                if (change.OldValue is List<Models.Commit> { Count: 1 } old &&
                    change.NewValue is List<Models.Commit> { Count: 1 } cur &&
                    old[0] == cur[0])
                    ScrollIntoView(old[0], null);
                else
                    ApplySelection();
            }
        }

        protected override void OnSelectionChanged(SelectionChangedEventArgs e)
        {
            base.OnSelectionChanged(e);

            if (ItemsSource is not IList<object> items)
                return;

            var commits = new List<Models.Commit>();
            foreach (var o in SelectedItems)
            {
                if (o is Models.Commit c)
                    commits.Add(c);
            }

            if (e.AddedItems.Count == 1)
            {
                ScrollIntoView(e.AddedItems[0], null);
            }
            else if (e.AddedItems.Count > 1 && e.AddedItems[0] is Models.Commit first)
            {
                var firstIndex = items.IndexOf(first);
                while (firstIndex > 0 && items[firstIndex - 1] is ViewModels.WorkingCopyHistoryRow)
                    firstIndex--;

                if (firstIndex > 0)
                {
                    if (items[firstIndex - 1] is Models.Commit previous && commits.Contains(previous))
                        ScrollIntoView(e.AddedItems[^1], null);
                    else
                        ScrollIntoView(first, null);
                }
            }

            if (!_ignoreSelectionChanged)
            {
                _ignoreSelectionChanged = true;

                var old = SelectedCommits;
                if (old.Count != commits.Count)
                {
                    SelectedCommits = commits;
                }
                else if (commits.Count > 0)
                {
                    var set = new HashSet<string>();
                    foreach (var c in old)
                        set.Add(c.SHA);

                    var equals = true;
                    foreach (var c in commits)
                    {
                        if (!set.Contains(c.SHA))
                        {
                            equals = false;
                            break;
                        }
                    }

                    if (!equals)
                        SelectedCommits = commits;
                }

                if (DataContext is ViewModels.Histories histories)
                {
                    var row = commits.Count == 0 ? SelectedItem as ViewModels.WorkingCopyHistoryRow : null;
                    histories.SelectWorkingCopyRow(row);
                }

                _ignoreSelectionChanged = false;
            }
        }

        protected override async void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyModifiers == KeyModifiers.Alt)
            {
                if (e.Key == Key.Up)
                {
                    e.Handled = true;
                    if (this.FindAncestorOfType<Histories>() is { } histories)
                        await histories.GotoChild();
                }
                else if (e.Key == Key.Down)
                {
                    e.Handled = true;
                    if (this.FindAncestorOfType<Histories>() is { } histories)
                        await histories.GotoParent();
                }
            }
            else if (e.KeyModifiers.HasFlag(OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control) &&
                SelectedItems is { Count: > 0 } selected &&
                e.Key == Key.C)
            {
                var builder = new StringBuilder();
                foreach (var item in selected)
                {
                    if (item is Models.Commit commit)
                        builder.Append(commit.SHA.AsSpan(0, 10)).Append(" - ").AppendLine(commit.Subject);
                }

                e.Handled = true;
                await this.CopyTextAsync(builder.ToString());
            }

            if (!e.Handled)
                base.OnKeyDown(e);
        }

        private void ApplySelection()
        {
            _ignoreSelectionChanged = true;

            if (SelectedCommits == null || SelectedCommits.Count == 0)
            {
                SelectedItems.Clear();
            }
            else if (ItemsSource is IList<object> items && SelectedCommits.Count == items.Count)
            {
                SelectAll();
            }
            else
            {
                IncrNoSelectionChangeCount();
                SelectedItems.Clear();
                foreach (var c in SelectedCommits)
                    SelectedItems.Add(c);
                DecrNoSelectionChangeCount();
            }

            _ignoreSelectionChanged = false;
        }

        private void IncrNoSelectionChangeCount()
        {
            var property = typeof(DataGrid).GetProperty("NoSelectionChangeCount", BindingFlags.Instance | BindingFlags.NonPublic);
            if (property != null)
            {
                var old = (int)property.GetValue(this)!;
                property.SetValue(this, old + 1);
            }
        }

        private void DecrNoSelectionChangeCount()
        {
            var property = typeof(DataGrid).GetProperty("NoSelectionChangeCount", BindingFlags.Instance | BindingFlags.NonPublic);
            if (property != null)
            {
                var old = (int)property.GetValue(this)!;
                property.SetValue(this, old - 1);
            }
        }

        private bool _ignoreSelectionChanged = false;
        private IList<object> _historyRows;
        private List<Models.Commit> _selectedCommits = [];
    }

    public partial class Histories : UserControl
    {
        public static readonly DirectProperty<Histories, Models.Branch> CurrentBranchProperty =
            AvaloniaProperty.RegisterDirect<Histories, Models.Branch>(
                nameof(CurrentBranch),
                static o => o.CurrentBranch,
                static (o, v) => o.CurrentBranch = v);

        public Models.Branch CurrentBranch
        {
            get => _currentBranch;
            set => SetAndRaise(CurrentBranchProperty, ref _currentBranch, value);
        }

        public static readonly DirectProperty<Histories, Models.Bisect> BisectProperty =
            AvaloniaProperty.RegisterDirect<Histories, Models.Bisect>(
                nameof(Bisect),
                static o => o.Bisect,
                static (o, v) => o.Bisect = v);

        public Models.Bisect Bisect
        {
            get => _bisect;
            set => SetAndRaise(BisectProperty, ref _bisect, value);
        }

        public static readonly DirectProperty<Histories, bool> HasSingleRemoteProperty =
            AvaloniaProperty.RegisterDirect<Histories, bool>(
                nameof(HasSingleRemote),
                static o => o.HasSingleRemote,
                static (o, v) => o.HasSingleRemote = v);

        public bool HasSingleRemote
        {
            get => _hasSingleRemote;
            set => SetAndRaise(HasSingleRemoteProperty, ref _hasSingleRemote, value);
        }

        public static readonly DirectProperty<Histories, AvaloniaList<Models.IssueTracker>> IssueTrackersProperty =
            AvaloniaProperty.RegisterDirect<Histories, AvaloniaList<Models.IssueTracker>>(
                nameof(IssueTrackers),
                static o => o.IssueTrackers,
                static (o, v) => o.IssueTrackers = v);

        public AvaloniaList<Models.IssueTracker> IssueTrackers
        {
            get => _issueTrackers;
            set => SetAndRaise(IssueTrackersProperty, ref _issueTrackers, value);
        }

        public static readonly DirectProperty<Histories, bool> IsScrollToTopVisibleProperty =
            AvaloniaProperty.RegisterDirect<Histories, bool>(
                nameof(IsScrollToTopVisible),
                static o => o.IsScrollToTopVisible,
                static (o, v) => o.IsScrollToTopVisible = v);

        public bool IsScrollToTopVisible
        {
            get => _isScrollToTopVisible;
            set => SetAndRaise(IsScrollToTopVisibleProperty, ref _isScrollToTopVisible, value);
        }

        public static readonly DirectProperty<Histories, bool> IsDetailsPanelExpandedProperty =
            AvaloniaProperty.RegisterDirect<Histories, bool>(
                nameof(IsDetailsPanelExpanded),
                static o => o.IsDetailsPanelExpanded,
                static (o, v) => o.IsDetailsPanelExpanded = v);

        public bool IsDetailsPanelExpanded
        {
            get => _isDetailsPanelExpanded;
            set => SetAndRaise(IsDetailsPanelExpandedProperty, ref _isDetailsPanelExpanded, value);
        }

        public Histories()
        {
            InitializeComponent();
        }

        public async Task GotoParent()
        {
            if (DataContext is not ViewModels.Histories vm)
                return;

            if (!CommitListContainer.IsKeyboardFocusWithin)
                return;

            if (CommitListContainer.SelectedItems is not { Count: 1 } selected)
                return;

            if (selected[0] is ViewModels.WorkingCopyHistoryRow row)
            {
                NavigateToWorkingCopyParent(row);
                return;
            }

            if (selected[0] is not Models.Commit { Parents.Count: > 0 } commit)
                return;

            if (commit.Parents.Count == 1)
            {
                vm.NavigateTo(commit.Parents[0]);
                return;
            }

            var parents = new List<Models.Commit>();
            foreach (var sha in commit.Parents)
            {
                var c = await vm.GetCommitAsync(sha);
                if (c != null)
                    parents.Add(c);
            }

            if (parents.Count == 1)
            {
                vm.NavigateTo(parents[0].SHA);
            }
            else if (parents.Count > 1 && TopLevel.GetTopLevel(this) is Window owner)
            {
                var dialog = new GotoRevisionSelector();
                dialog.RevisionList.ItemsSource = parents;

                var c = await dialog.ShowDialog<Models.Commit>(owner);
                if (c != null)
                    vm.NavigateTo(c.SHA);
            }
        }

        public async Task GotoChild()
        {
            if (DataContext is not ViewModels.Histories vm)
                return;

            if (!CommitListContainer.IsKeyboardFocusWithin)
                return;

            if (CommitListContainer.SelectedItems is not { Count: 1 } selected)
                return;

            if (selected[0] is not Models.Commit { Parents.Count: > 0 } commit)
                return;

            var children = new List<Models.Commit>();
            var sha = commit.SHA;
            foreach (var c in vm.Commits)
            {
                foreach (var p in c.Parents)
                {
                    if (sha.StartsWith(p, StringComparison.Ordinal))
                        children.Add(c);
                }

                if (sha.Equals(c.SHA, StringComparison.Ordinal))
                    break;
            }

            if (children.Count == 1)
            {
                vm.NavigateTo(children[0].SHA);
            }
            else if (children.Count > 1 && TopLevel.GetTopLevel(this) is Window owner)
            {
                var dialog = new GotoRevisionSelector();
                dialog.RevisionList.ItemsSource = children;

                var c = await dialog.ShowDialog<Models.Commit>(owner);
                if (c != null)
                    vm.NavigateTo(c.SHA);
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);

            if (DataContext is ViewModels.Histories vm)
                CommitListContainer.Columns[1].Width = new(vm.AuthorColumnWidth, DataGridLengthUnitType.Pixel);
        }

        private void OnCommitListHeaderPointerMoved(object sender, PointerEventArgs e)
        {
            if (sender is not Border border)
                return;

            if (DataContext is not ViewModels.Histories { IsAuthorColumnVisible: true } vm)
                return;

            var pos = e.GetPosition(border);
            if (_resizingAuthorColumn)
            {
                var posX = CommitListContainer.Columns[0].ActualWidth;
                var maxW = posX + CommitListContainer.Columns[1].ActualWidth - 100;
                var delta = posX - pos.X;
                var w = Math.Max(Math.Min(vm.AuthorColumnWidth + delta, maxW), 80);
                CommitListContainer.Columns[1].Width = new(w, DataGridLengthUnitType.Pixel);
                vm.AuthorColumnWidth = w;
            }
            else
            {
                var dis = CommitListContainer.Columns[0].ActualWidth - 4 - pos.X;
                if (dis < 4 && dis > -4)
                {
                    if (border.Cursor != _resizingCursor)
                        border.Cursor = _resizingCursor;
                }
                else if (border.Cursor != Cursor.Default)
                {
                    border.Cursor = Cursor.Default;
                }
            }
        }

        private void OnCommitListHeaderPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is not Border border)
                return;

            var pos = e.GetPosition(border);
            var dis = CommitListContainer.Columns[0].ActualWidth - 4 - pos.X;
            if (dis > 4 || dis < -4)
                return;

            if (e.GetCurrentPoint(border).Properties.IsLeftButtonPressed)
            {
                _resizingAuthorColumn = true;
                e.Handled = true;
            }
        }

        private void OnCommitListHeaderPointerReleased(object sender, PointerReleasedEventArgs e)
        {
            _resizingAuthorColumn = false;
        }

        private void OnOpenAdvancedOptions(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button)
                return;

            if (DataContext is not ViewModels.Histories histories)
                return;

            var pref = ViewModels.Preferences.Instance;

            var layout = new MenuItem();
            layout.Header = new TextBlock() { Text = "LAYOUT", FontWeight = FontWeight.Bold };
            layout.IsEnabled = false;

            var isHorizontal = pref.UseTwoColumnsLayoutInHistories;
            var horizontal = new MenuItem();
            horizontal.Header = "Horizontal";
            if (isHorizontal)
                horizontal.Icon = this.CreateMenuIcon("Icons.Check");
            horizontal.Click += (_, ev) =>
            {
                pref.UseTwoColumnsLayoutInHistories = true;
                ev.Handled = true;
            };

            var vertical = new MenuItem();
            vertical.Header = "Vertical";
            if (!isHorizontal)
                vertical.Icon = this.CreateMenuIcon("Icons.Check");
            vertical.Click += (_, ev) =>
            {
                pref.UseTwoColumnsLayoutInHistories = false;
                ev.Handled = true;
            };

            var showFlags = new MenuItem();
            showFlags.Header = new TextBlock() { Text = "SHOW FLAGS", FontWeight = FontWeight.Bold };
            showFlags.IsEnabled = false;

            var reflog = new MenuItem();
            reflog.Header = "Show lost commits";
            reflog.Tag = "--reflog";
            reflog.IsEnabled = histories.CanToggleReflog;
            if (histories.HasShowFlag(Models.HistoryShowFlags.Reflog))
                reflog.Icon = this.CreateMenuIcon("Icons.Check");
            reflog.Click += (_, ev) =>
            {
                histories.ToggleShowFlag(Models.HistoryShowFlags.Reflog);
                ev.Handled = true;
            };

            var firstParentOnly = new MenuItem();
            firstParentOnly.Header = "First-parent only";
            firstParentOnly.Tag = "--first-parent";
            if (histories.HasShowFlag(Models.HistoryShowFlags.FirstParentOnly))
                firstParentOnly.Icon = this.CreateMenuIcon("Icons.Check");
            firstParentOnly.Click += (_, ev) =>
            {
                histories.ToggleShowFlag(Models.HistoryShowFlags.FirstParentOnly);
                ev.Handled = true;
            };

            var simplifyByDecoration = new MenuItem();
            simplifyByDecoration.Header = "Decorated commits only";
            simplifyByDecoration.Tag = "--simplify-by-decoration";
            if (histories.HasShowFlag(Models.HistoryShowFlags.SimplifyByDecoration))
                simplifyByDecoration.Icon = this.CreateMenuIcon("Icons.Check");
            simplifyByDecoration.Click += (_, ev) =>
            {
                histories.ToggleShowFlag(Models.HistoryShowFlags.SimplifyByDecoration);
                ev.Handled = true;
            };

            var order = new MenuItem();
            order.Header = new TextBlock() { Text = "COMMITS ORDER", FontWeight = FontWeight.Bold };
            order.IsEnabled = false;

            var dateOrder = new MenuItem();
            dateOrder.Header = "Commit Date";
            dateOrder.Tag = "--date-order";
            if (!histories.EnableTopoOrder)
                dateOrder.Icon = this.CreateMenuIcon("Icons.Check");
            dateOrder.Click += (_, ev) =>
            {
                histories.EnableTopoOrder = false;
                ev.Handled = true;
            };

            var topoOrder = new MenuItem();
            topoOrder.Header = "Topologically";
            topoOrder.Tag = "--topo-order";
            if (histories.EnableTopoOrder)
                topoOrder.Icon = this.CreateMenuIcon("Icons.Check");
            topoOrder.Click += (_, ev) =>
            {
                histories.EnableTopoOrder = true;
                ev.Handled = true;
            };

            var highlights = new MenuItem();
            highlights.Header = new TextBlock() { Text = "HIGHLIGHTS IN GRAPH", FontWeight = FontWeight.Bold };
            highlights.IsEnabled = false;

            var all = new MenuItem();
            all.Header = "All";
            if (histories.GraphHighlighting == Models.CommitGraphHighlighting.All)
                all.Icon = this.CreateMenuIcon("Icons.Check");
            all.Click += (_, ev) =>
            {
                histories.GraphHighlighting = Models.CommitGraphHighlighting.All;
                ev.Handled = true;
            };

            var currentBranchOnly = new MenuItem();
            currentBranchOnly.Header = "Current Branch Only";
            if (histories.GraphHighlighting == Models.CommitGraphHighlighting.CurrentBranchOnly)
                currentBranchOnly.Icon = this.CreateMenuIcon("Icons.Check");
            currentBranchOnly.Click += (_, ev) =>
            {
                histories.GraphHighlighting = Models.CommitGraphHighlighting.CurrentBranchOnly;
                ev.Handled = true;
            };

            var selectedCommitsOnly = new MenuItem();
            selectedCommitsOnly.Header = "Selected Commits Only";
            if (histories.GraphHighlighting == Models.CommitGraphHighlighting.SelectedCommitsOnly)
                selectedCommitsOnly.Icon = this.CreateMenuIcon("Icons.Check");
            selectedCommitsOnly.Click += (_, ev) =>
            {
                histories.GraphHighlighting = Models.CommitGraphHighlighting.SelectedCommitsOnly;
                ev.Handled = true;
            };

            var selectedCommitsOnlyFirstParent = new MenuItem();
            selectedCommitsOnlyFirstParent.Header = "Selected Commits (First-parent Only)";
            if (histories.GraphHighlighting == Models.CommitGraphHighlighting.SelectedCommitsOnlyFirstParent)
                selectedCommitsOnlyFirstParent.Icon = this.CreateMenuIcon("Icons.Check");
            selectedCommitsOnlyFirstParent.Click += (_, ev) =>
            {
                histories.GraphHighlighting = Models.CommitGraphHighlighting.SelectedCommitsOnlyFirstParent;
                ev.Handled = true;
            };

            var currentBranchAndSelectedCommits = new MenuItem();
            currentBranchAndSelectedCommits.Header = "Current Branch & Selected Commits";
            if (histories.GraphHighlighting == Models.CommitGraphHighlighting.CurrentBranchAndSelectedCommits)
                currentBranchAndSelectedCommits.Icon = this.CreateMenuIcon("Icons.Check");
            currentBranchAndSelectedCommits.Click += (_, ev) =>
            {
                histories.GraphHighlighting = Models.CommitGraphHighlighting.CurrentBranchAndSelectedCommits;
                ev.Handled = true;
            };

            var columnsHeader = new MenuItem();
            columnsHeader.Header = new TextBlock() { Text = "SHOW COLUMNS", FontWeight = FontWeight.Bold };
            columnsHeader.IsEnabled = false;

            var authorColumn = new MenuItem();
            authorColumn.Header = "AUTHOR";
            if (histories.IsAuthorColumnVisible)
                authorColumn.Icon = this.CreateMenuIcon("Icons.Check");
            authorColumn.Click += (_, ev) =>
            {
                histories.IsAuthorColumnVisible = !histories.IsAuthorColumnVisible;
                ev.Handled = true;
            };

            var shaColumn = new MenuItem();
            shaColumn.Header = "SHA";
            if (histories.IsSHAColumnVisible)
                shaColumn.Icon = this.CreateMenuIcon("Icons.Check");
            shaColumn.Click += (_, ev) =>
            {
                histories.IsSHAColumnVisible = !histories.IsSHAColumnVisible;
                ev.Handled = true;
            };

            var authorTimeColumn = new MenuItem();
            authorTimeColumn.Header = "AUTHOR TIME";
            if (histories.IsAuthorTimeColumnVisible)
                authorTimeColumn.Icon = this.CreateMenuIcon("Icons.Check");
            authorTimeColumn.Click += (_, ev) =>
            {
                histories.IsAuthorTimeColumnVisible = !histories.IsAuthorTimeColumnVisible;
                ev.Handled = true;
            };

            var commitTimeColumn = new MenuItem();
            commitTimeColumn.Header = "COMMIT TIME";
            if (histories.IsCommitTimeColumnVisible)
                commitTimeColumn.Icon = this.CreateMenuIcon("Icons.Check");
            commitTimeColumn.Click += (_, ev) =>
            {
                histories.IsCommitTimeColumnVisible = !histories.IsCommitTimeColumnVisible;
                ev.Handled = true;
            };

            var menu = new ContextMenu();
            menu.Placement = PlacementMode.BottomEdgeAlignedLeft;
            menu.Items.Add(layout);
            menu.Items.Add(horizontal);
            menu.Items.Add(vertical);
            menu.Items.Add(new MenuItem() { Header = "-" });
            menu.Items.Add(showFlags);
            menu.Items.Add(reflog);
            menu.Items.Add(firstParentOnly);
            menu.Items.Add(simplifyByDecoration);
            menu.Items.Add(new MenuItem() { Header = "-" });
            menu.Items.Add(order);
            menu.Items.Add(dateOrder);
            menu.Items.Add(topoOrder);
            menu.Items.Add(new MenuItem() { Header = "-" });
            menu.Items.Add(highlights);
            menu.Items.Add(all);
            menu.Items.Add(currentBranchOnly);
            menu.Items.Add(selectedCommitsOnly);
            menu.Items.Add(selectedCommitsOnlyFirstParent);
            menu.Items.Add(currentBranchAndSelectedCommits);
            menu.Items.Add(new MenuItem() { Header = "-" });
            menu.Items.Add(columnsHeader);
            menu.Items.Add(authorColumn);
            menu.Items.Add(shaColumn);
            menu.Items.Add(authorTimeColumn);
            menu.Items.Add(commitTimeColumn);
            menu.Open(button);
        }

        private void OnCommitListLayoutUpdated(object _1, EventArgs _2)
        {
            if (!IsLoaded)
                return;

            var dataGrid = CommitListContainer;
            var rowsPresenter = dataGrid.FindDescendantOfType<DataGridRowsPresenter>();
            if (rowsPresenter == null)
                return;

            double rowHeight = dataGrid.RowHeight;
            double startY = 0;
            foreach (var child in rowsPresenter.Children)
            {
                if (child is DataGridRow { IsVisible: true } row)
                {
                    rowHeight = row.Bounds.Height;

                    if (row.Bounds.Top <= 0 && row.Bounds.Top > -rowHeight)
                    {
                        var test = rowHeight * row.Index - row.Bounds.Top;
                        if (startY < test)
                            startY = test;
                    }
                }
            }

            IsScrollToTopVisible = startY >= rowHeight;

            var clipWidth = dataGrid.Columns[0].ActualWidth - 4;
            var lastLayout = CommitGraph.Layout;
            if (lastLayout == null ||
                Math.Abs(lastLayout.StartY - startY) > 0.01 ||
                Math.Abs(lastLayout.ClipWidth - clipWidth) > 0.01 ||
                Math.Abs(lastLayout.RowHeight - rowHeight) > 0.01)
                CommitGraph.Layout = new(startY, clipWidth, rowHeight);
        }

        private void OnScrollToTopPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (DataContext is ViewModels.Histories { Rows.Count: > 0 } histories)
                CommitListContainer.ScrollIntoView(histories.Rows[0], null);
        }

        private void OnCommitListContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (e.Source is Control { DataContext: ViewModels.WorkingCopyHistoryRow })
                return;

            var repoView = this.FindAncestorOfType<Repository>();
            if (repoView is not { DataContext: ViewModels.Repository repo })
                return;

            var selected = CommitListContainer.SelectedItems;
            if (selected is not { Count: > 0 })
                return;

            var commits = new List<Models.Commit>();
            for (var i = selected.Count - 1; i >= 0; i--)
            {
                if (selected[i] is Models.Commit c)
                    commits.Add(c);
            }

            if (commits.Count > 1)
            {
                var menu = CreateContextMenuForMultipleCommits(repo, commits);
                menu.Open(CommitListContainer);
            }
            else if (commits.Count == 1)
            {
                var menu = CreateContextMenuForSingleCommit(repo, commits[0]);
                menu.Open(CommitListContainer);
            }

            e.Handled = true;
        }

        private async void OnCommitListDoubleTapped(object sender, TappedEventArgs e)
        {
            e.Handled = true;

            if (DataContext is ViewModels.Histories histories &&
                CommitListContainer.SelectedItems is { Count: 1 } &&
                e.Source is Control { DataContext: Models.Commit c })
            {
                if (histories.Bisect != null)
                {
                    histories.CheckoutCommitDetached(c);
                    return;
                }

                if (e.Source is CommitRefsPresenter crp)
                {
                    var decorator = crp.DecoratorAt(e.GetPosition(crp));
                    var succ = await histories.CheckoutBranchByDecoratorAsync(decorator);
                    if (succ)
                        return;
                }

                await histories.CheckoutBranchByCommitAsync(c);
            }
        }

        private void OnCommitGraphLoaded(object sender, RoutedEventArgs e)
        {
            // Force-update the graph layout to ensure the graph is correctly rendered when it's loaded.
            OnCommitListLayoutUpdated(sender, e);
        }

        private void OnTabHeaderPointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (ViewModels.Preferences.Instance.UseTwoColumnsLayoutInHistories)
                return;

            if (DataContext is not ViewModels.Histories vm)
                return;

            if (vm.IsCollapseDetails)
                vm.IsCollapseDetails = false;
        }

        private void OnWorkingCopyChangesKeyDown(object sender, KeyEventArgs e)
        {
            var commandKey = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;
            if (e.Key == Key.F && e.KeyModifiers == commandKey && sender is Control control &&
                control.FindDescendantOfType<TextBox>() is { } search)
            {
                search.Focus();
                e.Handled = true;
            }
        }

        private void OnWorkingCopyParentClicked(object sender, RoutedEventArgs e)
        {
            if (sender is Control { DataContext: ViewModels.WorkingCopyHistoryRow row })
                NavigateToWorkingCopyParent(row);
        }

        private void NavigateToWorkingCopyParent(ViewModels.WorkingCopyHistoryRow row)
        {
            if (row.ParentRow is { } parent)
                CommitListContainer.SelectedItem = parent;
            else if (!string.IsNullOrEmpty(row.ParentCommitSHA) && DataContext is ViewModels.Histories histories)
                histories.NavigateTo(row.ParentCommitSHA);
        }

        private void OnOpenDetailsAsStandalone(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.Histories vm)
            {
                if (vm.DetailContext is ViewModels.CommitDetail detail)
                {
                    var standalone = new CommitDetailStandalone();
                    standalone.DataContext = detail.Clone();
                    this.ShowWindow(standalone);
                }
                else if (vm.DetailContext is ViewModels.RevisionCompare compare)
                {
                    var standalone = new RevisionCompareStandalone();
                    standalone.DataContext = compare.Clone();
                    this.ShowWindow(standalone);
                }
            }

            e.Handled = true;
        }

        private ContextMenu CreateContextMenuForMultipleCommits(ViewModels.Repository repo, List<Models.Commit> selected)
        {
            var canCherryPick = true;
            var canMerge = true;

            foreach (var c in selected)
            {
                if (c.IsMerged)
                {
                    canMerge = false;
                }

                if (c.Parents.Count > 1)
                {
                    canCherryPick = false;
                }
            }

            var menu = new ContextMenu();

            if (!repo.IsBare)
            {
                if (canCherryPick)
                {
                    var cherryPick = new MenuItem();
                    cherryPick.Header = "Cherry-Pick...";
                    cherryPick.Icon = this.CreateMenuIcon("Icons.CherryPick");
                    cherryPick.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.CherryPick(repo, selected));
                        e.Handled = true;
                    };
                    menu.Items.Add(cherryPick);
                }

                if (canMerge)
                {
                    var merge = new MenuItem();
                    merge.Header = "Merge...";
                    merge.Icon = this.CreateMenuIcon("Icons.Merge");
                    merge.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.MergeMultiple(repo, selected));
                        e.Handled = true;
                    };
                    menu.Items.Add(merge);
                }

                if (canCherryPick || canMerge)
                    menu.Items.Add(new MenuItem() { Header = "-" });
            }

            var saveToPatch = new MenuItem();
            saveToPatch.Icon = this.CreateMenuIcon("Icons.Save");
            saveToPatch.Header = "Save as Patch...";
            saveToPatch.Click += async (_, e) =>
            {
                var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
                if (storageProvider == null)
                    return;

                var options = new FolderPickerOpenOptions() { AllowMultiple = false };
                try
                {
                    var picker = await storageProvider.OpenFolderPickerAsync(options);
                    if (picker.Count == 1)
                    {
                        var folder = picker[0];
                        var folderPath = folder is { Path: { IsAbsoluteUri: true } path } ? path.LocalPath : folder.Path.ToString();
                        var succ = false;
                        for (var i = 0; i < selected.Count; i++)
                        {
                            succ = await repo.SaveCommitAsPatchAsync(selected[i], folderPath, i);
                            if (!succ)
                                break;
                        }

                        if (succ)
                            repo.SendNotification("Patch has been saved successfully!");
                    }
                }
                catch (Exception exception)
                {
                    repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
                }

                e.Handled = true;
            };
            menu.Items.Add(saveToPatch);
            menu.Items.Add(new MenuItem() { Header = "-" });

            var copyInfos = new MenuItem();
            copyInfos.Header = "SHA" + " - " + "Subject";
            copyInfos.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
            copyInfos.Click += async (_, e) =>
            {
                var builder = new StringBuilder();
                foreach (var c in selected)
                    builder.Append(c.SHA.AsSpan(0, 10)).Append(" - ").AppendLine(c.Subject);

                await this.CopyTextAsync(builder.ToString());
                e.Handled = true;
            };

            var copyShas = new MenuItem();
            copyShas.Header = "SHA";
            copyShas.Icon = this.CreateMenuIcon("Icons.Hash");
            copyShas.Click += async (_, e) =>
            {
                var builder = new StringBuilder();
                foreach (var c in selected)
                    builder.AppendLine(c.SHA);

                await this.CopyTextAsync(builder.ToString());
                e.Handled = true;
            };

            var copySubjects = new MenuItem();
            copySubjects.Header = "Subject";
            copySubjects.Icon = this.CreateMenuIcon("Icons.Subject");
            copySubjects.Click += async (_, e) =>
            {
                var builder = new StringBuilder();
                foreach (var c in selected)
                    builder.AppendLine(c.Subject);

                await this.CopyTextAsync(builder.ToString());
                e.Handled = true;
            };

            var copyMessage = new MenuItem();
            copyMessage.Header = "Message";
            copyMessage.Icon = this.CreateMenuIcon("Icons.Message");
            copyMessage.Click += async (_, e) =>
            {
                var vm = DataContext as ViewModels.Histories;
                var messages = new List<string>();
                foreach (var c in selected)
                {
                    var message = await vm!.GetCommitFullMessageAsync(c);
                    messages.Add(message);
                }

                await this.CopyTextAsync(string.Join("\n-----\n", messages));
                e.Handled = true;
            };

            var copy = new MenuItem();
            copy.Header = "Copy";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Items.Add(copyInfos);
            copy.Items.Add(new MenuItem() { Header = "-" });
            copy.Items.Add(copyShas);
            copy.Items.Add(copySubjects);
            copy.Items.Add(copyMessage);
            menu.Items.Add(copy);
            return menu;
        }

        private ContextMenu CreateContextMenuForSingleCommit(ViewModels.Repository repo, Models.Commit commit)
        {
            var current = repo.CurrentBranch;
            var vm = DataContext as ViewModels.Histories;
            if (current == null || vm == null)
                return null;

            var menu = new ContextMenu();
            var tags = new List<Models.Tag>();
            var isHead = commit.IsCurrentHead;

            if (commit.HasDecorators)
            {
                foreach (var d in commit.Decorators)
                {
                    switch (d.Type)
                    {
                        case Models.DecoratorType.CurrentBranchHead:
                            FillCurrentBranchMenu(menu, repo, current);
                            break;
                        case Models.DecoratorType.LocalBranchHead:
                            var lb = repo.Branches.Find(x => x.IsLocal && d.Name.Equals(x.Name, StringComparison.Ordinal));
                            FillOtherLocalBranchMenu(menu, repo, lb, current, commit.IsMerged);
                            break;
                        case Models.DecoratorType.RemoteBranchHead:
                            var rb = repo.Branches.Find(x => !x.IsLocal && d.Name.Equals(x.FriendlyName, StringComparison.Ordinal));
                            FillRemoteBranchMenu(menu, repo, rb, current, commit.IsMerged);
                            break;
                        case Models.DecoratorType.Tag:
                            var t = repo.Tags.Find(x => d.Name.Equals(x.Name, StringComparison.Ordinal));
                            if (t != null)
                                tags.Add(t);
                            break;
                    }
                }

                if (menu.Items.Count > 0)
                    menu.Items.Add(new MenuItem() { Header = "-" });
            }

            if (tags.Count > 0)
            {
                foreach (var tag in tags)
                    FillTagMenu(menu, repo, tag, current);
                menu.Items.Add(new MenuItem() { Header = "-" });
            }

            var createBranch = new MenuItem();
            createBranch.Icon = this.CreateMenuIcon("Icons.Branch.Add");
            createBranch.Header = "Create Branch...";
            createBranch.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+B" : "Ctrl+Shift+B";
            createBranch.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CreateBranch(repo, commit));
                e.Handled = true;
            };
            menu.Items.Add(createBranch);

            var createTag = new MenuItem();
            createTag.Icon = this.CreateMenuIcon("Icons.Tag.Add");
            createTag.Header = "Create Tag...";
            createTag.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+T" : "Ctrl+Shift+T";
            createTag.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CreateTag(repo, commit));
                e.Handled = true;
            };
            menu.Items.Add(createTag);
            menu.Items.Add(new MenuItem() { Header = "-" });

            if (!repo.IsBare)
            {
                var target = commit.GetFriendlyName();
                if (target.Length > 40)
                    target = commit.SHA.Substring(0, 10);

                if (!isHead)
                {
                    var reset = new MenuItem();
                    reset.Header = string.Format("Reset ${0}$ to ${1}$...", current.Name, target);
                    reset.Icon = this.CreateMenuIcon("Icons.Reset");
                    reset.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.Reset(repo, current, commit));
                        e.Handled = true;
                    };
                    menu.Items.Add(reset);
                }

                if (!commit.IsMerged)
                {
                    var rebase = new MenuItem();
                    rebase.Header = string.Format("Rebase ${0}$ on ${1}$...", current.Name, target);
                    rebase.Icon = this.CreateMenuIcon("Icons.Rebase");
                    rebase.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.Rebase(repo, current, commit));
                        e.Handled = true;
                    };
                    menu.Items.Add(rebase);

                    var merge = new MenuItem();
                    merge.Header = string.Format("Merge ${0}$ into ${1}$...", target, current.Name);
                    merge.Icon = this.CreateMenuIcon("Icons.Merge");
                    merge.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                        {
                            var found = false;
                            foreach (var d in commit.Decorators)
                            {
                                if (d.Type == Models.DecoratorType.LocalBranchHead)
                                {
                                    var b = repo.Branches.Find(x => x.IsLocal && x.Name.Equals(d.Name, StringComparison.Ordinal));
                                    if (b != null)
                                    {
                                        found = true;
                                        repo.ShowPopup(new ViewModels.Merge(repo, b, current.Name, false));
                                        break;
                                    }
                                }
                                else if (d.Type == Models.DecoratorType.RemoteBranchHead)
                                {
                                    var rb = repo.Branches.Find(x => !x.IsLocal && x.FriendlyName.Equals(d.Name, StringComparison.Ordinal));
                                    if (rb != null)
                                    {
                                        found = true;
                                        repo.ShowPopup(new ViewModels.Merge(repo, rb, current.Name, false));
                                        break;
                                    }
                                }
                                else if (d.Type == Models.DecoratorType.Tag)
                                {
                                    var t = repo.Tags.Find(x => x.Name.Equals(d.Name, StringComparison.Ordinal));
                                    if (t != null)
                                    {
                                        found = true;
                                        repo.ShowPopup(new ViewModels.Merge(repo, t, current.Name));
                                        break;
                                    }
                                }
                            }

                            if (!found)
                                repo.ShowPopup(new ViewModels.Merge(repo, commit, current.Name));
                        }

                        e.Handled = true;
                    };
                    menu.Items.Add(merge);
                }

                var cherryPick = new MenuItem();
                cherryPick.Header = "Cherry-Pick Commit...";
                cherryPick.Icon = this.CreateMenuIcon("Icons.CherryPick");
                cherryPick.Click += async (_, e) =>
                {
                    await vm.CherryPickAsync(commit);
                    e.Handled = true;
                };
                menu.Items.Add(cherryPick);

                var revert = new MenuItem();
                revert.Header = "Revert Commit...";
                revert.Icon = this.CreateMenuIcon("Icons.Undo");
                revert.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.Revert(repo, commit));
                    e.Handled = true;
                };
                menu.Items.Add(revert);

                if (!isHead)
                {
                    var checkoutCommit = new MenuItem();
                    checkoutCommit.Header = "Checkout Commit...";
                    checkoutCommit.Icon = this.CreateMenuIcon("Icons.Detached");
                    checkoutCommit.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.CheckoutDetached(repo, commit));
                        e.Handled = true;
                    };
                    menu.Items.Add(checkoutCommit);
                }

                if (commit.IsMerged && commit.Parents.Count > 0)
                {
                    var interactiveRebase = new MenuItem();
                    interactiveRebase.Header = "Interactive Rebase";
                    interactiveRebase.Icon = this.CreateMenuIcon("Icons.InteractiveRebase");

                    if (!isHead)
                    {
                        var manually = new MenuItem();
                        manually.Header = string.Format("Interactively Rebase ${0}$ on ${1}$", current.Name, target);
                        manually.Click += async (_, e) =>
                        {
                            await this.ShowDialogAsync(new ViewModels.InteractiveRebase(repo, commit));
                            e.Handled = true;
                        };

                        interactiveRebase.Items.Add(manually);
                        interactiveRebase.Items.Add(new MenuItem() { Header = "-" });
                    }

                    var reword = new MenuItem();
                    reword.Header = "Reword...";
                    reword.Icon = this.CreateMenuIcon("Icons.Rename");
                    reword.Click += async (_, e) =>
                    {
                        await InteractiveRebaseWithPrefillActionAsync(repo, commit, Models.InteractiveRebaseAction.Reword);
                        e.Handled = true;
                    };

                    var edit = new MenuItem();
                    edit.Header = "Edit...";
                    edit.Icon = this.CreateMenuIcon("Icons.Edit");
                    edit.Click += async (_, e) =>
                    {
                        await InteractiveRebaseWithPrefillActionAsync(repo, commit, Models.InteractiveRebaseAction.Edit);
                        e.Handled = true;
                    };

                    var squash = new MenuItem();
                    squash.Header = "Squash into Parent...";
                    squash.Icon = this.CreateMenuIcon("Icons.SquashIntoParent");
                    squash.Click += async (_, e) =>
                    {
                        await InteractiveRebaseWithPrefillActionAsync(repo, commit, Models.InteractiveRebaseAction.Squash);
                        e.Handled = true;
                    };

                    var fixup = new MenuItem();
                    fixup.Header = "Fixup into Parent...";
                    fixup.Icon = this.CreateMenuIcon("Icons.Fix");
                    fixup.Click += async (_, e) =>
                    {
                        await InteractiveRebaseWithPrefillActionAsync(repo, commit, Models.InteractiveRebaseAction.Fixup);
                        e.Handled = true;
                    };

                    var drop = new MenuItem();
                    drop.Header = "Drop...";
                    drop.Icon = this.CreateMenuIcon("Icons.Clear");
                    drop.Click += async (_, e) =>
                    {
                        await InteractiveRebaseWithPrefillActionAsync(repo, commit, Models.InteractiveRebaseAction.Drop);
                        e.Handled = true;
                    };

                    interactiveRebase.Items.Add(reword);
                    interactiveRebase.Items.Add(edit);
                    interactiveRebase.Items.Add(squash);
                    interactiveRebase.Items.Add(fixup);
                    interactiveRebase.Items.Add(drop);

                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(interactiveRebase);
                }
                else
                {
                    var interactiveRebase = new MenuItem();
                    interactiveRebase.Header = string.Format("Interactively Rebase ${0}$ on ${1}$", current.Name, target);
                    interactiveRebase.Icon = this.CreateMenuIcon("Icons.InteractiveRebase");
                    interactiveRebase.Click += async (_, e) =>
                    {
                        await this.ShowDialogAsync(new ViewModels.InteractiveRebase(repo, commit));
                        e.Handled = true;
                    };

                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(interactiveRebase);
                }

                menu.Items.Add(new MenuItem() { Header = "-" });
            }

            if (!isHead)
            {
                if (current.Ahead.Contains(commit.SHA))
                {
                    var upstream = repo.Branches.Find(x => x.FullName.Equals(current.Upstream, StringComparison.Ordinal));
                    var pushRevision = new MenuItem();
                    pushRevision.Header = string.Format("Push ${0}$ to ${1}$...", commit.SHA.Substring(0, 10), upstream.FriendlyName);
                    pushRevision.Icon = this.CreateMenuIcon("Icons.Push");
                    pushRevision.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.PushRevision(repo, commit, upstream));
                        e.Handled = true;
                    };
                    menu.Items.Add(pushRevision);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                var compareWithHead = new MenuItem();
                compareWithHead.Header = "Compare with HEAD";
                compareWithHead.Icon = this.CreateMenuIcon("Icons.Compare");
                compareWithHead.Click += async (_, e) =>
                {
                    var head = await vm.CompareWithHeadAsync(commit);
                    if (head != null)
                        CommitListContainer.SelectedItems.Add(head);

                    e.Handled = true;
                };
                menu.Items.Add(compareWithHead);

                if (repo.LocalChangesCount > 0)
                {
                    var compareWithWorktree = new MenuItem();
                    compareWithWorktree.Header = "Compare with Worktree";
                    compareWithWorktree.Icon = this.CreateMenuIcon("Icons.Compare");
                    compareWithWorktree.Click += (_, e) =>
                    {
                        vm.CompareWithWorktree(commit);
                        e.Handled = true;
                    };
                    menu.Items.Add(compareWithWorktree);
                }

                menu.Items.Add(new MenuItem() { Header = "-" });
            }

            var saveToPatch = new MenuItem();
            saveToPatch.Icon = this.CreateMenuIcon("Icons.Save");
            saveToPatch.Header = "Save as Patch...";
            saveToPatch.Click += async (_, e) =>
            {
                var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
                if (storageProvider == null)
                    return;

                var options = new FolderPickerOpenOptions() { AllowMultiple = false };
                try
                {
                    var selected = await storageProvider.OpenFolderPickerAsync(options);
                    if (selected.Count == 1)
                    {
                        var folder = selected[0];
                        var folderPath = folder is { Path: { IsAbsoluteUri: true } path } ? path.LocalPath : folder.Path.ToString();
                        var succ = await repo.SaveCommitAsPatchAsync(commit, folderPath);
                        if (succ)
                            repo.SendNotification("Patch has been saved successfully!");
                    }
                }
                catch (Exception exception)
                {
                    repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
                }

                e.Handled = true;
            };
            menu.Items.Add(saveToPatch);

            var archive = new MenuItem();
            archive.Icon = this.CreateMenuIcon("Icons.Archive");
            archive.Header = "Archive...";
            archive.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Archive(repo, commit));
                e.Handled = true;
            };
            menu.Items.Add(archive);
            menu.Items.Add(new MenuItem() { Header = "-" });

            var actions = repo.GetCustomActions(Models.CustomActionScope.Commit);
            if (actions.Count > 0)
            {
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
                        await repo.ExecCustomActionAsync(dup, commit);
                        e.Handled = true;
                    };

                    custom.Items.Add(item);
                }

                menu.Items.Add(custom);
                menu.Items.Add(new MenuItem() { Header = "-" });
            }

            var copyInfo = new MenuItem();
            copyInfo.Header = "SHA" + " - " + "Subject";
            copyInfo.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
            copyInfo.Click += async (_, e) =>
            {
                await this.CopyTextAsync($"{commit.SHA.AsSpan(0, 10)} - {commit.Subject}");
                e.Handled = true;
            };

            var copySHA = new MenuItem();
            copySHA.Header = "SHA";
            copySHA.Icon = this.CreateMenuIcon("Icons.Hash");
            copySHA.Click += async (_, e) =>
            {
                await this.CopyTextAsync(commit.SHA);
                e.Handled = true;
            };

            var copySubject = new MenuItem();
            copySubject.Header = "Subject";
            copySubject.Icon = this.CreateMenuIcon("Icons.Subject");
            copySubject.Click += async (_, e) =>
            {
                await this.CopyTextAsync(commit.Subject);
                e.Handled = true;
            };

            var copyMessage = new MenuItem();
            copyMessage.Header = "Message";
            copyMessage.Icon = this.CreateMenuIcon("Icons.Message");
            copyMessage.Click += async (_, e) =>
            {
                var message = await vm.GetCommitFullMessageAsync(commit);
                await this.CopyTextAsync(message);
                e.Handled = true;
            };

            var copyAuthor = new MenuItem();
            copyAuthor.Header = "Author";
            copyAuthor.Icon = this.CreateMenuIcon("Icons.User");
            copyAuthor.Click += async (_, e) =>
            {
                await this.CopyTextAsync(commit.Author.ToString());
                e.Handled = true;
            };

            var copyCommitter = new MenuItem();
            copyCommitter.Header = "Committer";
            copyCommitter.Icon = this.CreateMenuIcon("Icons.User");
            copyCommitter.Click += async (_, e) =>
            {
                await this.CopyTextAsync(commit.Committer.ToString());
                e.Handled = true;
            };

            var copyAuthorTime = new MenuItem();
            copyAuthorTime.Header = "Author Time";
            copyAuthorTime.Icon = this.CreateMenuIcon("Icons.DateTime");
            copyAuthorTime.Click += async (_, e) =>
            {
                await this.CopyTextAsync(Models.DateTimeFormat.Format(commit.AuthorTime));
                e.Handled = true;
            };

            var copyCommitterTime = new MenuItem();
            copyCommitterTime.Header = "Committer Time";
            copyCommitterTime.Icon = this.CreateMenuIcon("Icons.DateTime");
            copyCommitterTime.Click += async (_, e) =>
            {
                await this.CopyTextAsync(Models.DateTimeFormat.Format(commit.CommitterTime));
                e.Handled = true;
            };

            var copy = new MenuItem();
            copy.Header = "Copy";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Items.Add(copyInfo);
            copy.Items.Add(new MenuItem() { Header = "-" });
            copy.Items.Add(copySHA);
            copy.Items.Add(copySubject);
            copy.Items.Add(copyMessage);
            copy.Items.Add(copyAuthor);
            copy.Items.Add(copyCommitter);
            copy.Items.Add(copyAuthorTime);
            copy.Items.Add(copyCommitterTime);
            menu.Items.Add(copy);

            return menu;
        }

        private void FillCurrentBranchMenu(ContextMenu menu, ViewModels.Repository repo, Models.Branch current)
        {
            var submenu = new MenuItem();
            submenu.Icon = this.CreateMenuIcon("Icons.Branch");
            submenu.Header = current.Name;

            var visibility = new MenuItem();
            visibility.Classes.Add("filter_mode_switcher");
            visibility.Header = new ViewModels.FilterModeInGraph(repo, current);
            submenu.Items.Add(visibility);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            if (!string.IsNullOrEmpty(current.Upstream))
            {
                var upstream = current.Upstream.Substring(13);

                var fastForward = new MenuItem();
                fastForward.Header = string.Format("Fast-Forward to ${0}$", upstream);
                fastForward.Icon = this.CreateMenuIcon("Icons.FastForward");
                fastForward.IsEnabled = current.Ahead.Count == 0 && current.Behind.Count > 0;
                fastForward.Click += async (_, e) =>
                {
                    var b = repo.Branches.Find(x => x.FriendlyName == upstream);
                    if (b == null)
                        return;

                    if (repo.CanCreatePopup())
                        await repo.ShowAndStartPopupAsync(new ViewModels.Merge(repo, b, current.Name, true));

                    e.Handled = true;
                };
                submenu.Items.Add(fastForward);

                var pull = new MenuItem();
                pull.Header = string.Format("Pull ${0}$...", upstream);
                pull.Icon = this.CreateMenuIcon("Icons.Pull");
                pull.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.Pull(repo, null));
                    e.Handled = true;
                };
                submenu.Items.Add(pull);
            }

            var push = new MenuItem();
            push.Header = string.Format("Push ${0}$...", current.Name);
            push.Icon = this.CreateMenuIcon("Icons.Push");
            push.IsEnabled = repo.Remotes.Count > 0;
            push.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Push(repo, current));
                e.Handled = true;
            };
            submenu.Items.Add(push);

            var pin = new MenuItem();
            pin.Header = repo.IsBranchPinned(current)
                ? string.Format("Unpin ${0}$", current.Name)
                : string.Format("Pin ${0}$", current.Name);
            pin.Icon = this.CreateMenuIcon("Icons.Pin");
            pin.Click += (_, e) =>
            {
                repo.TogglePinBranch(current);
                e.Handled = true;
            };
            submenu.Items.Add(pin);

            var rename = new MenuItem();
            rename.Header = string.Format("Rename ${0}$...", current.Name);
            rename.Icon = this.CreateMenuIcon("Icons.Rename");
            rename.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.RenameBranch(repo, current));
                e.Handled = true;
            };
            submenu.Items.Add(rename);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            if (!repo.IsBare)
            {
                var type = repo.GetGitFlowType(current);
                if (type != Models.GitFlowBranchType.None)
                {
                    var finish = new MenuItem();
                    finish.Header = string.Format("Git Flow - Finish ${0}$...", current.Name);
                    finish.Icon = this.CreateMenuIcon("Icons.GitFlow.Finish");
                    finish.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.GitFlowFinish(repo, current, type));
                        e.Handled = true;
                    };
                    submenu.Items.Add(finish);
                    submenu.Items.Add(new MenuItem() { Header = "-" });
                }
            }

            var copy = new MenuItem();
            copy.Header = "Copy Branch Name";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(current.Name);
                e.Handled = true;
            };
            submenu.Items.Add(copy);

            menu.Items.Add(submenu);
        }

        private void FillOtherLocalBranchMenu(ContextMenu menu, ViewModels.Repository repo, Models.Branch branch, Models.Branch current, bool merged)
        {
            var submenu = new MenuItem();
            submenu.Icon = this.CreateMenuIcon("Icons.Branch");
            submenu.Header = branch.Name;

            var visibility = new MenuItem();
            visibility.Classes.Add("filter_mode_switcher");
            visibility.Header = new ViewModels.FilterModeInGraph(repo, branch);
            submenu.Items.Add(visibility);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            if (!repo.IsBare)
            {
                var hasNoWorktree = string.IsNullOrEmpty(branch.WorktreePath);

                if (hasNoWorktree)
                {
                    var checkout = new MenuItem();
                    checkout.Header = string.Format("Checkout ${0}$...", branch.Name);
                    checkout.Icon = this.CreateMenuIcon("Icons.Check");
                    checkout.Click += async (_, e) =>
                    {
                        await repo.CheckoutBranchAsync(branch);
                        e.Handled = true;
                    };
                    submenu.Items.Add(checkout);

                    var checkoutAsWorktree = new MenuItem();
                    checkoutAsWorktree.Header = string.Format("Checkout ${0}$ as worktree...", branch.Name);
                    checkoutAsWorktree.Icon = this.CreateMenuIcon("Icons.Worktree.Add");
                    checkoutAsWorktree.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.CheckoutAsWorktree(repo, branch));

                        e.Handled = true;
                    };
                    submenu.Items.Add(checkoutAsWorktree);
                }
                else
                {
                    var checkout = new MenuItem();
                    checkout.Header = string.Format("Switch to ${0}$ (worktree)", branch.Name);
                    checkout.Icon = this.CreateMenuIcon("Icons.Check");
                    checkout.Click += async (_, e) =>
                    {
                        await repo.CheckoutBranchAsync(branch);
                        e.Handled = true;
                    };
                    submenu.Items.Add(checkout);
                }

                var merge = new MenuItem();
                merge.Header = string.Format("Merge ${0}$ into ${1}$...", branch.Name, current.Name);
                merge.Icon = this.CreateMenuIcon("Icons.Merge");
                merge.IsEnabled = !merged;
                merge.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.Merge(repo, branch, current.Name, false));
                    e.Handled = true;
                };
                submenu.Items.Add(merge);
            }
            else
            {
                var checkout = new MenuItem();
                checkout.Header = string.Format("Switch to ${0}$ (worktree)", branch.Name);
                checkout.Icon = this.CreateMenuIcon("Icons.Check");
                checkout.Click += async (_, e) =>
                {
                    await repo.CheckoutBranchAsync(branch);
                    e.Handled = true;
                };
                submenu.Items.Add(checkout);
            }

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
            submenu.Items.Add(push);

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
            submenu.Items.Add(pin);

            var rename = new MenuItem();
            rename.Header = string.Format("Rename ${0}$...", branch.Name);
            rename.Icon = this.CreateMenuIcon("Icons.Rename");
            rename.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.RenameBranch(repo, branch));
                e.Handled = true;
            };
            submenu.Items.Add(rename);

            var delete = new MenuItem();
            delete.Header = string.Format("Delete ${0}$...", branch.Name);
            delete.Icon = this.CreateMenuIcon("Icons.Clear");
            delete.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.DeleteBranch(repo, branch));
                e.Handled = true;
            };
            submenu.Items.Add(delete);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            if (!repo.IsBare)
            {
                var type = repo.GetGitFlowType(branch);
                if (type != Models.GitFlowBranchType.None)
                {
                    var finish = new MenuItem();
                    finish.Header = string.Format("Git Flow - Finish ${0}$...", branch.Name);
                    finish.Icon = this.CreateMenuIcon("Icons.GitFlow.Finish");
                    finish.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.GitFlowFinish(repo, branch, type));
                        e.Handled = true;
                    };
                    submenu.Items.Add(finish);
                    submenu.Items.Add(new MenuItem() { Header = "-" });
                }
            }

            var compare = new MenuItem();
            compare.Header = string.Format("Compare with ${0}$", current.Name);
            compare.Icon = this.CreateMenuIcon("Icons.Compare");
            compare.Click += (_, e) =>
            {
                this.ShowWindow(new ViewModels.Compare(repo, current, branch));
                e.Handled = true;
            };

            submenu.Items.Add(compare);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var copy = new MenuItem();
            copy.Header = "Copy Branch Name";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(branch.Name);
                e.Handled = true;
            };
            submenu.Items.Add(copy);

            menu.Items.Add(submenu);
        }

        private void FillRemoteBranchMenu(ContextMenu menu, ViewModels.Repository repo, Models.Branch branch, Models.Branch current, bool merged)
        {
            if (branch == null)
                return;

            var name = branch.FriendlyName;

            var submenu = new MenuItem();
            submenu.Icon = this.CreateMenuIcon("Icons.Branch");
            submenu.Header = name;

            var visibility = new MenuItem();
            visibility.Classes.Add("filter_mode_switcher");
            visibility.Header = new ViewModels.FilterModeInGraph(repo, branch);
            submenu.Items.Add(visibility);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var checkout = new MenuItem();
            checkout.Header = string.Format("Checkout ${0}$...", name);
            checkout.Icon = this.CreateMenuIcon("Icons.Check");
            checkout.IsEnabled = !repo.IsBare;
            checkout.Click += async (_, e) =>
            {
                await repo.CheckoutBranchAsync(branch);
                e.Handled = true;
            };
            submenu.Items.Add(checkout);

            var checkoutAsWorktree = new MenuItem();
            checkoutAsWorktree.Header = string.Format("Checkout ${0}$ as worktree...", name);
            checkoutAsWorktree.Icon = this.CreateMenuIcon("Icons.Worktree.Add");
            checkoutAsWorktree.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.CheckoutRemoteBranchAsWorktree(repo, branch));
                e.Handled = true;
            };
            submenu.Items.Add(checkoutAsWorktree);

            var merge = new MenuItem();
            merge.Header = string.Format("Merge ${0}$ into ${1}$...", name, current.Name);
            merge.Icon = this.CreateMenuIcon("Icons.Merge");
            merge.IsEnabled = !merged;
            merge.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.Merge(repo, branch, current.Name, false));
                e.Handled = true;
            };
            submenu.Items.Add(merge);

            var delete = new MenuItem();
            delete.Header = string.Format("Delete ${0}$...", name);
            delete.Icon = this.CreateMenuIcon("Icons.Clear");
            delete.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.DeleteBranch(repo, branch));
                e.Handled = true;
            };
            submenu.Items.Add(delete);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var compare = new MenuItem();
            compare.Header = string.Format("Compare with ${0}$", current.Name);
            compare.Icon = this.CreateMenuIcon("Icons.Compare");
            compare.Click += (_, e) =>
            {
                this.ShowWindow(new ViewModels.Compare(repo, current, branch));
                e.Handled = true;
            };

            submenu.Items.Add(compare);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var copy = new MenuItem();
            copy.Header = "Copy Branch Name";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(name);
                e.Handled = true;
            };
            submenu.Items.Add(copy);

            menu.Items.Add(submenu);
        }

        private void FillTagMenu(ContextMenu menu, ViewModels.Repository repo, Models.Tag tag, Models.Branch current)
        {
            var submenu = new MenuItem();
            submenu.Header = tag.Name;
            submenu.Icon = this.CreateMenuIcon("Icons.Tag");
            submenu.MinWidth = 200;

            var visibility = new MenuItem();
            visibility.Classes.Add("filter_mode_switcher");
            visibility.Header = new ViewModels.FilterModeInGraph(repo, tag);
            submenu.Items.Add(visibility);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var push = new MenuItem();
            push.Header = string.Format("Push ${0}$...", tag.Name);
            push.Icon = this.CreateMenuIcon("Icons.Push");
            push.IsEnabled = repo.Remotes.Count > 0;
            push.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.PushTag(repo, tag));
                e.Handled = true;
            };
            submenu.Items.Add(push);

            var delete = new MenuItem();
            delete.Header = string.Format("Delete ${0}$...", tag.Name);
            delete.Icon = this.CreateMenuIcon("Icons.Clear");
            delete.Click += (_, e) =>
            {
                if (repo.CanCreatePopup())
                    repo.ShowPopup(new ViewModels.DeleteTag(repo, tag));
                e.Handled = true;
            };
            submenu.Items.Add(delete);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var compare = new MenuItem();
            compare.Header = string.Format("Compare with ${0}$", current.Name);
            compare.Icon = this.CreateMenuIcon("Icons.Compare");
            compare.Click += (_, e) =>
            {
                this.ShowWindow(new ViewModels.Compare(repo, current, tag));
                e.Handled = true;
            };

            submenu.Items.Add(compare);
            submenu.Items.Add(new MenuItem() { Header = "-" });

            var copy = new MenuItem();
            copy.Header = "Copy Tag Name";
            copy.Icon = this.CreateMenuIcon("Icons.Copy");
            copy.Click += async (_, e) =>
            {
                await this.CopyTextAsync(tag.Name);
                e.Handled = true;
            };
            submenu.Items.Add(copy);

            menu.Items.Add(submenu);
        }

        private async Task InteractiveRebaseWithPrefillActionAsync(ViewModels.Repository repo, Models.Commit target, Models.InteractiveRebaseAction action)
        {
            var prefill = new ViewModels.InteractiveRebasePrefill(target.SHA, action);
            var start = action switch
            {
                Models.InteractiveRebaseAction.Squash or Models.InteractiveRebaseAction.Fixup => $"{target.SHA}~~",
                _ => $"{target.SHA}~",
            };

            var on = await new Commands.QuerySingleCommit(repo.FullPath, start).GetResultAsync();
            if (on == null)
                repo.SendNotification($"Commit '{start}' is not a valid revision for `git rebase -i`!", true);
            else
                await this.ShowDialogAsync(new ViewModels.InteractiveRebase(repo, on, prefill));
        }

        private Models.Branch _currentBranch = null;
        private Models.Bisect _bisect = null;
        private bool _hasSingleRemote = false;
        private AvaloniaList<Models.IssueTracker> _issueTrackers = null;
        private bool _isScrollToTopVisible = false;
        private bool _isDetailsPanelExpanded = true;
        private bool _resizingAuthorColumn = false;
        private Cursor _resizingCursor = new(StandardCursorType.SizeWestEast);
    }
}
