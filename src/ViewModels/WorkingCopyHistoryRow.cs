using System;
using System.Collections.Generic;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public record WorkingCopyStatusCount(Models.Change Change, bool IsUnstaged, int Count)
    {
        public string Description => $"{(IsUnstaged ? Change.WorkTreeDesc : Change.IndexDesc)} ({Count})";
    }

    public class WorkingCopyHistoryRow(string repo, string label, bool isUnstaged) : ObservableObject
    {
        public string Label { get; } = label;
        public bool IsUnstaged { get; } = isUnstaged;
        public WorkingCopyRevisionFiles Files { get; } = new(repo, isUnstaged);
        public WorkingCopyHistoryRow ParentRow { get; init; }
        public WorkingCopyStatusCount[] StatusCounts => _statusCounts;
        public bool IsClean => _hasStatus && _changes.Count == 0;
        public List<Models.Change> VisibleChanges => _visibleChanges;

        public string ParentCommitSHA
        {
            get => _parentCommitSHA;
            set => SetProperty(ref _parentCommitSHA, value);
        }

        public string SearchChangeFilter
        {
            get => _searchChangeFilter;
            set
            {
                if (SetProperty(ref _searchChangeFilter, value))
                    RefreshVisibleChanges(true);
            }
        }

        public double LeftMargin
        {
            get => _leftMargin;
            set => SetProperty(ref _leftMargin, value);
        }

        public ChangeSelection Selection
        {
            get => _selection;
            set
            {
                if (!SetProperty(ref _selection, value))
                    return;

                var change = value is { Count: 1, HasFolder: false } ? value.Changes[0] : null;
                DiffContext = change == null ? null : CreateDiff(change, _diffContext);
            }
        }

        public DiffContext DiffContext
        {
            get => _diffContext;
            private set => SetProperty(ref _diffContext, value);
        }

        internal DiffContext CreateDiff(Models.Change change, DiffContext previous = null)
        {
            return new DiffContext(repo, new Models.DiffOption(change, IsUnstaged, allowChunkEditing: false), previous);
        }

        public void SetChanges(List<Models.Change> changes, bool isSelected)
        {
            Files.Invalidate();
            _hasStatus = true;
            _changes = changes;
            _statusCounts = changes.GroupBy(change => IsUnstaged ? change.WorkTree : change.Index)
                .OrderBy(group => group.Key)
                .Select(group => new WorkingCopyStatusCount(group.First(), IsUnstaged, group.Count()))
                .ToArray();
            OnPropertyChanged(nameof(StatusCounts));
            OnPropertyChanged(nameof(IsClean));
            RefreshVisibleChanges(isSelected);
        }

        public void ClearSearchChangeFilter() => SearchChangeFilter = string.Empty;

        public void SelectFile()
        {
            var selectedPath = _selection is { Count: 1, HasFolder: false } ? _selection.Changes[0].Path : null;
            var change = selectedPath == null ? null : _visibleChanges.Find(c => c.Path.Equals(selectedPath, StringComparison.Ordinal));
            if (change == null && _visibleChanges.Count > 0)
                change = _visibleChanges[0];

            Selection = new(change == null ? null : new[] { change });
        }

        private void RefreshVisibleChanges(bool selectFile)
        {
            _visibleChanges = string.IsNullOrEmpty(_searchChangeFilter) ? _changes :
                _changes.FindAll(c => c.Path.Contains(_searchChangeFilter, StringComparison.OrdinalIgnoreCase));
            OnPropertyChanged(nameof(VisibleChanges));

            if (selectFile)
                SelectFile();
        }

        private List<Models.Change> _changes = [];
        private List<Models.Change> _visibleChanges = [];
        private string _parentCommitSHA;
        private string _searchChangeFilter = string.Empty;
        private WorkingCopyStatusCount[] _statusCounts = [];
        private bool _hasStatus;
        private double _leftMargin;
        private ChangeSelection _selection = new(null);
        private DiffContext _diffContext;
    }
}
