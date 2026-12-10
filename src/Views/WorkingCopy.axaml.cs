using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace SourceGit.Views
{
    public partial class WorkingCopy : UserControl
    {
        public WorkingCopy()
        {
            InitializeComponent();
        }

        internal void FocusFirstFile()
        {
            if (!UnstagedChangesView.TryFocusFirstFile())
                StagedChangesView.TryFocusFirstFile();
        }

        private void OnMainLayoutSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is not Grid grid)
                return;

            var layout = ViewModels.Preferences.Instance.Layout;
            var columns = grid.ColumnDefinitions;
            var leftWidth = Math.Max(e.NewSize.Width - columns[1].Width.Value - columns[2].MinWidth, columns[0].MinWidth);

            if (layout.WorkingCopyLeftWidth.Value - leftWidth > 1.0)
                layout.WorkingCopyLeftWidth = new GridLength(leftWidth, GridUnitType.Pixel);
        }

        private async void OnOpenAssumeUnchanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { Repository: { } repo })
                await this.ShowDialogAsync(new ViewModels.AssumeUnchangedManager(repo));

            e.Handled = true;
        }

        private void OnUnstagedContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { Repository: { } repo, SelectedUnstaged: { Count: > 0 } selection } vm)
            {
                var menu = CreateContextMenuForUnstagedChanges(repo, vm, selection);
                menu?.Open(sender as Control);
                e.Handled = true;
            }
        }

        private void OnStagedContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { Repository: { } repo, SelectedStaged: { Count: > 0 } selection } vm)
            {
                var menu = CreateContextMenuForStagedChanges(repo, vm, selection);
                menu?.Open(sender as Control);
                e.Handled = true;
            }
        }

        private async void OnUnstagedChangeDoubleTapped(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { SelectedUnstaged: { Count: > 0 } selection } vm)
            {
                var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                await vm.StageChangesAsync(selection.Changes, next);
                UnstagedChangesView.TakeFocus();
                e.Handled = true;
            }
        }

        private async void OnStagedChangeDoubleTapped(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { SelectedStaged: { Count: > 0 } selection } vm)
            {
                var next = StagedChangesView.GetNextChangeWithoutSelection();
                await vm.UnstageChangesAsync(selection.Changes, next);
                StagedChangesView.TakeFocus();
                e.Handled = true;
            }
        }

        private async void OnUnstagedKeyDown(object _, KeyEventArgs e)
        {
            var cmdKey = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

            if (DataContext is ViewModels.WorkingCopy { SelectedUnstaged: { Count: > 0 } selection } vm)
            {
                var changes = selection.Changes;

                if (e.PhysicalKey == PhysicalKey.S && e.KeyModifiers == KeyModifiers.None)
                {
                    var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                    await vm.StageChangesAsync(changes, next);
                    UnstagedChangesView.TakeFocus();
                    e.Handled = true;
                }
                else if (e.Key is Key.Delete or Key.Back ||
                         (e.PhysicalKey == PhysicalKey.R && e.KeyModifiers == KeyModifiers.None))
                {
                    var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                    vm.Discard(changes, next);
                    e.Handled = true;
                }
                else if (e.Key is Key.O && e.KeyModifiers == cmdKey && changes.Count == 1)
                {
                    var change = changes[0];
                    var fullpath = Native.OS.GetAbsPath(vm.Repository.FullPath, change.Path);
                    if (File.Exists(fullpath))
                        Native.OS.OpenWithDefaultEditor(fullpath);
                    e.Handled = true;
                }
                else if (e.Key is Key.C && e.KeyModifiers.HasFlag(cmdKey))
                {
                    var builder = new StringBuilder();
                    var copyAbsPath = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
                    if (selection.IsSingleFolder)
                    {
                        builder.Append(copyAbsPath ? Native.OS.GetAbsPath(vm.Repository.FullPath, selection.SingleFolderPath) : selection.SingleFolderPath);
                    }
                    else if (changes.Count == 1)
                    {
                        var change = changes[0];
                        builder.Append(copyAbsPath ? Native.OS.GetAbsPath(vm.Repository.FullPath, change.Path) : change.Path);
                    }
                    else
                    {
                        foreach (var c in changes)
                            builder.AppendLine(copyAbsPath ? Native.OS.GetAbsPath(vm.Repository.FullPath, c.Path) : c.Path);
                    }

                    if (builder.Length > 0)
                    {
                        await this.CopyTextAsync(builder.ToString());
                        e.Handled = true;
                    }
                }
            }
            else if (e.Key is Key.F && e.KeyModifiers == cmdKey)
            {
                LocalChangesSearchBox.Focus();
                e.Handled = true;
            }
        }

        private async void OnStagedKeyDown(object _, KeyEventArgs e)
        {
            var cmdKey = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

            if (DataContext is ViewModels.WorkingCopy { SelectedStaged: { Count: > 0 } selection } vm)
            {
                var changes = selection.Changes;

                if (e.PhysicalKey == PhysicalKey.S && e.KeyModifiers == KeyModifiers.None)
                {
                    e.Handled = true;
                    var next = StagedChangesView.GetNextChangeWithoutSelection();
                    await vm.UnstageChangesAsync(changes, next);
                    StagedChangesView.TakeFocus();
                }
                else if (e.Key is Key.O && e.KeyModifiers == cmdKey && changes.Count == 1)
                {
                    var change = changes[0];
                    var fullpath = Native.OS.GetAbsPath(vm.Repository.FullPath, change.Path);
                    if (File.Exists(fullpath))
                        Native.OS.OpenWithDefaultEditor(fullpath);
                    e.Handled = true;
                }
                else if (e.Key is Key.C && e.KeyModifiers.HasFlag(cmdKey))
                {
                    var builder = new StringBuilder();
                    var copyAbsPath = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
                    if (selection.IsSingleFolder)
                    {
                        builder.Append(copyAbsPath ? Native.OS.GetAbsPath(vm.Repository.FullPath, selection.SingleFolderPath) : selection.SingleFolderPath);
                    }
                    else if (changes.Count == 1)
                    {
                        var change = changes[0];
                        builder.Append(copyAbsPath ? Native.OS.GetAbsPath(vm.Repository.FullPath, change.Path) : change.Path);
                    }
                    else
                    {
                        foreach (var c in changes)
                            builder.AppendLine(copyAbsPath ? Native.OS.GetAbsPath(vm.Repository.FullPath, c.Path) : c.Path);
                    }

                    if (builder.Length > 0)
                    {
                        await this.CopyTextAsync(builder.ToString());
                        e.Handled = true;
                    }
                }
            }
            else if (e.Key is Key.F && e.KeyModifiers == cmdKey)
            {
                LocalChangesSearchBox.Focus();
                e.Handled = true;
            }
        }

        private async void OnStageSelectedButtonClicked(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { SelectedUnstaged: { Count: > 0 } selection } vm)
            {
                var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                await vm.StageChangesAsync(selection.Changes, next);
                UnstagedChangesView.TakeFocus();
            }

            e.Handled = true;
        }

        private async void OnStageAllButtonClicked(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy vm && sender is Button { IsEffectivelyVisible: true })
                await vm.StageChangesAsync(vm.VisibleUnstaged, null);

            e.Handled = true;
        }

        private async void OnUnstageSelectedButtonClicked(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy { SelectedStaged: { Count: > 0 } selection } vm)
            {
                var next = StagedChangesView.GetNextChangeWithoutSelection();
                await vm.UnstageChangesAsync(selection.Changes, next);
                StagedChangesView.TakeFocus();
            }

            e.Handled = true;
        }

        private async void OnUnstageAllButtonClicked(object sender, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy vm && sender is Button { IsEffectivelyVisible: true })
                await vm.UnstageChangesAsync(vm.VisibleStaged, null);

            e.Handled = true;
        }

        private async void OnOpenExternalMergeToolAllConflicts(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy vm)
                await vm.UseExternalMergeToolAsync(null);

            e.Handled = true;
        }

        private async void OnContinue(object _, RoutedEventArgs e)
        {
            if (DataContext is ViewModels.WorkingCopy vm)
                await vm.ContinueMergeAsync();

            e.Handled = true;
        }

        private async void OnCommit(object _, RoutedEventArgs e)
        {
            if (App.GetLauncher() is { CommandPalette: { } } launcher)
                return;

            if (DataContext is ViewModels.WorkingCopy vm)
                await vm.CommitAsync(false, false);

            e.Handled = true;
        }

        private async void OnCommitWithAutoStage(object _, RoutedEventArgs e)
        {
            if (App.GetLauncher() is { CommandPalette: { } } launcher)
                return;

            if (DataContext is ViewModels.WorkingCopy vm)
                await vm.CommitAsync(true, false);

            e.Handled = true;
        }

        private async void OnCommitWithPush(object _, RoutedEventArgs e)
        {
            if (App.GetLauncher() is { CommandPalette: { } } launcher)
                return;

            if (DataContext is ViewModels.WorkingCopy vm)
                await vm.CommitAsync(false, true);

            e.Handled = true;
        }

        private ContextMenu CreateContextMenuForUnstagedChanges(ViewModels.Repository repo, ViewModels.WorkingCopy vm, ViewModels.ChangeSelection selection)
        {
            var changes = selection.Changes;
            var menu = new ContextMenu();

            if (changes.Count == 1)
            {
                var change = changes[0];
                var path = Native.OS.GetAbsPath(repo.FullPath, change.Path);

                if (!change.IsConflicted && !selection.HasFolder)
                {
                    TryAddOpenFileToContextMenu(menu, path);

                    var diffWithMerger = new MenuItem();
                    diffWithMerger.Header = "Open in External Merge Tool";
                    diffWithMerger.Icon = this.CreateMenuIcon("Icons.OpenWith");
                    diffWithMerger.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+D" : "Ctrl+Shift+D";
                    diffWithMerger.Click += (_, ev) =>
                    {
                        vm.UseExternalDiffTool(change, true);
                        ev.Handled = true;
                    };

                    menu.Items.Add(diffWithMerger);
                }

                if (!selection.HasFolder || selection.IsSingleFolder)
                {
                    var absPath = selection.IsSingleFolder ? Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath) : path;
                    var explore = new MenuItem();
                    explore.Header = "Reveal in File Explorer";
                    explore.Icon = this.CreateMenuIcon("Icons.Explore");
                    explore.IsEnabled = Path.Exists(absPath);
                    explore.Click += (_, e) =>
                    {
                        Native.OS.OpenInFileManager(absPath);
                        e.Handled = true;
                    };
                    menu.Items.Add(explore);
                }

                if (menu.Items.Count > 0)
                    menu.Items.Add(new MenuItem() { Header = "-" });

                if (change.IsConflicted)
                {
                    var useTheirs = new MenuItem();
                    useTheirs.Icon = this.CreateMenuIcon("Icons.Incoming");
                    useTheirs.Click += async (_, e) =>
                    {
                        await vm.UseTheirsAsync(changes);
                        e.Handled = true;
                    };

                    var useMine = new MenuItem();
                    useMine.Icon = this.CreateMenuIcon("Icons.Local");
                    useMine.Click += async (_, e) =>
                    {
                        await vm.UseMineAsync(changes);
                        e.Handled = true;
                    };

                    switch (vm.InProgressContext)
                    {
                        case ViewModels.CherryPickInProgress cherryPick:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", cherryPick.HeadName);
                            useMine.Header = string.Format("Resolve Using ${0}$", repo.CurrentBranch.Name);
                            break;
                        case ViewModels.RebaseInProgress rebase:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", rebase.HeadName);
                            useMine.Header = string.Format("Resolve Using ${0}$", rebase.BaseName);
                            break;
                        case ViewModels.RevertInProgress revert:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", $"{revert.Head.SHA.AsSpan(0, 10)} (revert)");
                            useMine.Header = string.Format("Resolve Using ${0}$", repo.CurrentBranch.Name);
                            break;
                        case ViewModels.MergeInProgress merge:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", merge.SourceName);
                            useMine.Header = string.Format("Resolve Using ${0}$", repo.CurrentBranch.Name);
                            break;
                        default:
                            useTheirs.Header = "Use Theirs (checkout --theirs)";
                            useMine.Header = "Use Mine (checkout --ours)";
                            break;
                    }

                    menu.Items.Add(useTheirs);
                    menu.Items.Add(useMine);

                    if (change.ConflictReason is Models.ConflictReason.BothAdded or Models.ConflictReason.BothModified && !Directory.Exists(path))
                    {
                        var mergeBuiltin = new MenuItem();
                        mergeBuiltin.Header = "Merge (Built-in)";
                        mergeBuiltin.Icon = this.CreateMenuIcon("Icons.Conflict");
                        mergeBuiltin.Click += async (_, e) =>
                        {
                            var head = await new Commands.QuerySingleCommit(repo.FullPath, "HEAD").GetResultAsync();
                            this.ShowWindow(new ViewModels.MergeConflictEditor(repo, head, change.Path));
                            e.Handled = true;
                        };

                        var mergeExternal = new MenuItem();
                        mergeExternal.Header = "Merge (External)";
                        mergeExternal.Icon = this.CreateMenuIcon("Icons.OpenWith");
                        mergeExternal.Click += async (_, e) =>
                        {
                            await vm.UseExternalMergeToolAsync(change);
                            e.Handled = true;
                        };

                        menu.Items.Add(mergeBuiltin);
                        menu.Items.Add(mergeExternal);
                    }

                    menu.Items.Add(new MenuItem() { Header = "-" });
                }
                else
                {
                    var stage = new MenuItem();
                    stage.Header = "Stage";
                    stage.Icon = this.CreateMenuIcon("Icons.File.Add");
                    stage.Tag = "S";
                    stage.Click += async (_, e) =>
                    {
                        var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                        await vm.StageChangesAsync(changes, next);
                        e.Handled = true;
                    };

                    var discard = new MenuItem();
                    discard.Header = "Discard...";
                    discard.Icon = this.CreateMenuIcon("Icons.Undo");
                    discard.Tag = "R/Back/Delete";
                    discard.Click += (_, e) =>
                    {
                        var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                        vm.Discard(changes, next);
                        e.Handled = true;
                    };

                    var stash = new MenuItem();
                    stash.Header = "Stash...";
                    stash.Icon = this.CreateMenuIcon("Icons.Stashes.Add");
                    stash.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.StashChanges(repo, changes));

                        e.Handled = true;
                    };

                    var patch = new MenuItem();
                    patch.Header = "Save as Patch...";
                    patch.Icon = this.CreateMenuIcon("Icons.Save");
                    patch.Click += async (_, e) =>
                    {
                        var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
                        if (storageProvider == null)
                            return;

                        var options = new FilePickerSaveOptions();
                        options.Title = "Save as Patch...";
                        options.DefaultExtension = ".patch";
                        options.FileTypeChoices = [new FilePickerFileType("Patch File") { Patterns = ["*.patch"] }];

                        try
                        {
                            var storageFile = await storageProvider.SaveFilePickerAsync(options);
                            if (storageFile != null)
                                await vm.SaveChangesToPatchAsync(changes, true, storageFile.Path.LocalPath);
                        }
                        catch (Exception exception)
                        {
                            repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
                        }

                        e.Handled = true;
                    };

                    var assumeUnchanged = new MenuItem();
                    assumeUnchanged.Header = "Assume unchanged";
                    assumeUnchanged.Icon = this.CreateMenuIcon("Icons.File.Ignore");
                    assumeUnchanged.IsVisible = change.WorkTree != Models.ChangeState.Untracked;
                    assumeUnchanged.Click += async (_, e) =>
                    {
                        var log = repo.CreateLog("Assume File Unchanged");
                        await new Commands.AssumeUnchanged(repo.FullPath, change.Path, true).Use(log).ExecAsync();
                        log.Complete();
                        e.Handled = true;
                    };

                    menu.Items.Add(stage);
                    menu.Items.Add(discard);
                    menu.Items.Add(stash);
                    menu.Items.Add(patch);
                    menu.Items.Add(assumeUnchanged);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    var extension = Path.GetExtension(change.Path);
                    var hasExtra = false;
                    if (selection.IsSingleFolder)
                    {
                        var addToIgnore = new MenuItem();
                        addToIgnore.Header = "Git Ignore";
                        addToIgnore.Icon = this.CreateMenuIcon("Icons.GitIgnore");

                        var ignoreFolder = new MenuItem();
                        ignoreFolder.Header = "Ignore untracked files in this folder";
                        ignoreFolder.Click += (_, e) =>
                        {
                            if (repo.CanCreatePopup())
                                repo.ShowPopup(new ViewModels.AddToIgnore(repo, $"{selection.SingleFolderPath}/"));
                            e.Handled = true;
                        };
                        addToIgnore.Items.Add(ignoreFolder);

                        menu.Items.Add(addToIgnore);
                        hasExtra = true;
                    }
                    else if (!selection.HasFolder && change.WorkTree == Models.ChangeState.Untracked)
                    {
                        var addToIgnore = new MenuItem();
                        addToIgnore.Header = "Git Ignore";
                        addToIgnore.Icon = this.CreateMenuIcon("Icons.GitIgnore");

                        var isRooted = change.Path!.IndexOf('/') <= 0;
                        var singleFile = new MenuItem();
                        singleFile.Header = "Ignore this file only";
                        singleFile.Click += (_, e) =>
                        {
                            if (repo.CanCreatePopup())
                                repo.ShowPopup(new ViewModels.AddToIgnore(repo, change.Path));
                            e.Handled = true;
                        };
                        addToIgnore.Items.Add(singleFile);

                        if (!string.IsNullOrEmpty(extension))
                        {
                            var byExtension = new MenuItem();
                            byExtension.Header = string.Format("Ignore all *{0} files", extension);
                            byExtension.Click += (_, e) =>
                            {
                                if (repo.CanCreatePopup())
                                    repo.ShowPopup(new ViewModels.AddToIgnore(repo, $"*{extension}"));
                                e.Handled = true;
                            };
                            addToIgnore.Items.Add(byExtension);

                            var byExtensionInSameFolder = new MenuItem();
                            byExtensionInSameFolder.Header = string.Format("Ignore *{0} files in the same folder", extension);
                            byExtensionInSameFolder.IsVisible = !isRooted;
                            byExtensionInSameFolder.Click += (_, e) =>
                            {
                                var dir = Path.GetDirectoryName(change.Path)!.Replace('\\', '/').TrimEnd('/');
                                if (repo.CanCreatePopup())
                                    repo.ShowPopup(new ViewModels.AddToIgnore(repo, $"{dir}/*{extension}"));
                                e.Handled = true;
                            };
                            addToIgnore.Items.Add(byExtensionInSameFolder);
                        }

                        if (!isRooted)
                        {
                            var untrackedInSameFolder = new MenuItem();
                            untrackedInSameFolder.Header = "Ignore all untracked files in the same folder";
                            untrackedInSameFolder.Click += (_, e) =>
                            {
                                var dir = Path.GetDirectoryName(change.Path)!.Replace('\\', '/').TrimEnd('/');
                                if (repo.CanCreatePopup())
                                    repo.ShowPopup(new ViewModels.AddToIgnore(repo, $"{dir}/"));
                                e.Handled = true;
                            };
                            addToIgnore.Items.Add(untrackedInSameFolder);
                        }

                        menu.Items.Add(addToIgnore);
                        hasExtra = true;
                    }

                    if (!selection.HasFolder && File.Exists(path) && repo.IsLFSEnabled())
                    {
                        var lfs = new MenuItem();
                        lfs.Header = "Git LFS";
                        lfs.Icon = this.CreateMenuIcon("Icons.LFS");

                        var isLFSFiltered = new Commands.IsLFSFiltered(repo.FullPath, change.Path).GetResult();
                        if (!isLFSFiltered)
                        {
                            var filename = Path.GetFileName(change.Path);
                            var lfsTrackThisFile = new MenuItem();
                            lfsTrackThisFile.Header = string.Format("Track files named '{0}'", filename);
                            lfsTrackThisFile.Click += async (_, e) =>
                            {
                                await repo.TrackLFSFileAsync(filename, true);
                                e.Handled = true;
                            };
                            lfs.Items.Add(lfsTrackThisFile);

                            if (!string.IsNullOrEmpty(extension))
                            {
                                var lfsTrackByExtension = new MenuItem();
                                lfsTrackByExtension.Header = string.Format("Track all *{0} files", extension);
                                lfsTrackByExtension.Click += async (_, e) =>
                                {
                                    await repo.TrackLFSFileAsync($"*{extension}", false);
                                    e.Handled = true;
                                };
                                lfs.Items.Add(lfsTrackByExtension);
                            }

                            lfs.Items.Add(new MenuItem() { Header = "-" });
                        }

                        var lfsLock = new MenuItem();
                        lfsLock.Header = "Lock";
                        lfsLock.Icon = this.CreateMenuIcon("Icons.Lock");
                        lfsLock.IsEnabled = repo.Remotes.Count > 0;
                        if (repo.Remotes.Count == 1)
                        {
                            lfsLock.Click += async (_, e) =>
                            {
                                await repo.LockLFSFileAsync(repo.Remotes[0].Name, change.Path);
                                e.Handled = true;
                            };
                        }
                        else
                        {
                            foreach (var remote in repo.Remotes)
                            {
                                var remoteName = remote.Name;
                                var lockRemote = new MenuItem();
                                lockRemote.Header = remoteName;
                                lockRemote.Click += async (_, e) =>
                                {
                                    await repo.LockLFSFileAsync(remoteName, change.Path);
                                    e.Handled = true;
                                };
                                lfsLock.Items.Add(lockRemote);
                            }
                        }
                        lfs.Items.Add(lfsLock);

                        var lfsUnlock = new MenuItem();
                        lfsUnlock.Header = "Unlock";
                        lfsUnlock.Icon = this.CreateMenuIcon("Icons.Unlock");
                        lfsUnlock.IsEnabled = repo.Remotes.Count > 0;
                        if (repo.Remotes.Count == 1)
                        {
                            lfsUnlock.Click += async (_, e) =>
                            {
                                await repo.UnlockLFSFileAsync(repo.Remotes[0].Name, change.Path, false, true);
                                e.Handled = true;
                            };
                        }
                        else
                        {
                            foreach (var remote in repo.Remotes)
                            {
                                var remoteName = remote.Name;
                                var unlockRemote = new MenuItem();
                                unlockRemote.Header = remoteName;
                                unlockRemote.Click += async (_, e) =>
                                {
                                    await repo.UnlockLFSFileAsync(remoteName, change.Path, false, true);
                                    e.Handled = true;
                                };
                                lfsUnlock.Items.Add(unlockRemote);
                            }
                        }
                        lfs.Items.Add(lfsUnlock);

                        menu.Items.Add(lfs);
                        hasExtra = true;
                    }

                    if (hasExtra)
                        menu.Items.Add(new MenuItem() { Header = "-" });
                }

                if (selection.IsSingleFolder)
                {
                    var history = new MenuItem();
                    history.Header = "Dir History";
                    history.Icon = this.CreateMenuIcon("Icons.Histories");
                    history.Click += (_, e) =>
                    {
                        this.ShowWindow(new ViewModels.DirHistories(repo, selection.SingleFolderPath));
                        e.Handled = true;
                    };

                    menu.Items.Add(history);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }
                else if (change.WorkTree is not (Models.ChangeState.Untracked or Models.ChangeState.Added))
                {
                    var history = new MenuItem();
                    history.Header = "File History";
                    history.Icon = this.CreateMenuIcon("Icons.Histories");
                    history.Click += (_, e) =>
                    {
                        this.ShowWindow(new ViewModels.FileHistories(repo.FullPath, change.Path));
                        e.Handled = true;
                    };

                    var blame = new MenuItem();
                    blame.Header = "Blame" + " (HEAD-only)";
                    blame.Icon = this.CreateMenuIcon("Icons.Blame");
                    blame.Click += async (_, ev) =>
                    {
                        var commit = await new Commands.QuerySingleCommit(repo.FullPath, "HEAD").GetResultAsync();
                        this.ShowWindow(new ViewModels.Blame(repo.FullPath, change.Path, commit));
                        ev.Handled = true;
                    };

                    menu.Items.Add(history);
                    menu.Items.Add(blame);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                TryToAddCustomActionsToContextMenu(repo, menu, change.Path);

                var copy = new MenuItem();
                copy.Header = "Copy Path";
                copy.Icon = this.CreateMenuIcon("Icons.Copy");
                copy.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
                copy.Click += async (_, e) =>
                {
                    await this.CopyTextAsync(selection.IsSingleFolder ? selection.SingleFolderPath : change.Path);
                    e.Handled = true;
                };

                var copyFullPath = new MenuItem();
                copyFullPath.Header = "Copy Full Path";
                copyFullPath.Icon = this.CreateMenuIcon("Icons.Copy");
                copyFullPath.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+C" : "Ctrl+Shift+C";
                copyFullPath.Click += async (_, e) =>
                {
                    await this.CopyTextAsync(selection.IsSingleFolder ? Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath) : path);
                    e.Handled = true;
                };

                menu.Items.Add(copy);
                menu.Items.Add(copyFullPath);
            }
            else
            {
                var hasConflicts = false;
                var hasNonConflicts = false;
                foreach (var change in changes)
                {
                    if (change.IsConflicted)
                        hasConflicts = true;
                    else
                        hasNonConflicts = true;
                }

                if (hasConflicts)
                {
                    if (hasNonConflicts)
                    {
                        repo.SendNotification("Selection contains both conflict and non-conflict changes!", true);
                        return null;
                    }

                    var useTheirs = new MenuItem();
                    useTheirs.Icon = this.CreateMenuIcon("Icons.Incoming");
                    useTheirs.Click += async (_, e) =>
                    {
                        await vm.UseTheirsAsync(changes);
                        e.Handled = true;
                    };

                    var useMine = new MenuItem();
                    useMine.Icon = this.CreateMenuIcon("Icons.Local");
                    useMine.Click += async (_, e) =>
                    {
                        await vm.UseMineAsync(changes);
                        e.Handled = true;
                    };

                    switch (vm.InProgressContext)
                    {
                        case ViewModels.CherryPickInProgress cherryPick:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", cherryPick.HeadName);
                            useMine.Header = string.Format("Resolve Using ${0}$", repo.CurrentBranch.Name);
                            break;
                        case ViewModels.RebaseInProgress rebase:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", rebase.HeadName);
                            useMine.Header = string.Format("Resolve Using ${0}$", rebase.BaseName);
                            break;
                        case ViewModels.RevertInProgress revert:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", $"{revert.Head.SHA.AsSpan(0, 10)} (revert)");
                            useMine.Header = string.Format("Resolve Using ${0}$", repo.CurrentBranch.Name);
                            break;
                        case ViewModels.MergeInProgress merge:
                            useTheirs.Header = string.Format("Resolve Using ${0}$", merge.SourceName);
                            useMine.Header = string.Format("Resolve Using ${0}$", repo.CurrentBranch.Name);
                            break;
                        default:
                            useTheirs.Header = "Use Theirs (checkout --theirs)";
                            useMine.Header = "Use Mine (checkout --ours)";
                            break;
                    }

                    menu.Items.Add(useTheirs);
                    menu.Items.Add(useMine);
                    return menu;
                }

                if (selection.IsSingleFolder)
                {
                    var dir = Path.Combine(repo.FullPath, selection.SingleFolderPath);
                    var explore = new MenuItem();
                    explore.Header = "Reveal in File Explorer";
                    explore.Icon = this.CreateMenuIcon("Icons.Explore");
                    explore.IsEnabled = Directory.Exists(dir);
                    explore.Click += (_, e) =>
                    {
                        Native.OS.OpenInFileManager(dir);
                        e.Handled = true;
                    };
                    menu.Items.Add(explore);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                var stage = new MenuItem();
                stage.Header = string.Format("Stage {0} files", changes.Count);
                stage.Icon = this.CreateMenuIcon("Icons.File.Add");
                stage.Tag = "S";
                stage.Click += async (_, e) =>
                {
                    var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                    await vm.StageChangesAsync(changes, next);
                    e.Handled = true;
                };

                var discard = new MenuItem();
                discard.Header = string.Format("Discard {0} files...", changes.Count);
                discard.Icon = this.CreateMenuIcon("Icons.Undo");
                discard.Tag = "R/Back/Delete";
                discard.Click += (_, e) =>
                {
                    var next = UnstagedChangesView.GetNextChangeWithoutSelection();
                    vm.Discard(changes, next);
                    e.Handled = true;
                };

                var stash = new MenuItem();
                stash.Header = string.Format("Stash {0} files...", changes.Count);
                stash.Icon = this.CreateMenuIcon("Icons.Stashes.Add");
                stash.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.StashChanges(repo, changes));

                    e.Handled = true;
                };

                var patch = new MenuItem();
                patch.Header = "Save as Patch...";
                patch.Icon = this.CreateMenuIcon("Icons.Save");
                patch.Click += async (_, e) =>
                {
                    var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
                    if (storageProvider == null)
                        return;

                    var options = new FilePickerSaveOptions();
                    options.Title = "Save as Patch...";
                    options.DefaultExtension = ".patch";
                    options.FileTypeChoices = [new FilePickerFileType("Patch File") { Patterns = ["*.patch"] }];

                    try
                    {
                        var storageFile = await storageProvider.SaveFilePickerAsync(options);
                        if (storageFile != null)
                            await vm.SaveChangesToPatchAsync(changes, true, storageFile.Path.LocalPath);
                    }
                    catch (Exception exception)
                    {
                        repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
                    }

                    e.Handled = true;
                };

                menu.Items.Add(stage);
                menu.Items.Add(discard);
                menu.Items.Add(stash);
                menu.Items.Add(patch);

                if (selection.IsSingleFolder)
                {
                    var ignoreFolder = new MenuItem();
                    ignoreFolder.Header = "Ignore untracked files in this folder";
                    ignoreFolder.Click += (_, e) =>
                    {
                        if (repo.CanCreatePopup())
                            repo.ShowPopup(new ViewModels.AddToIgnore(repo, $"{selection.SingleFolderPath}/"));
                        e.Handled = true;
                    };

                    var addToIgnore = new MenuItem();
                    addToIgnore.Header = "Git Ignore";
                    addToIgnore.Icon = this.CreateMenuIcon("Icons.GitIgnore");
                    addToIgnore.Items.Add(ignoreFolder);

                    var history = new MenuItem();
                    history.Header = "Dir History";
                    history.Icon = this.CreateMenuIcon("Icons.Histories");
                    history.Click += (_, e) =>
                    {
                        this.ShowWindow(new ViewModels.DirHistories(repo, selection.SingleFolderPath));
                        e.Handled = true;
                    };

                    var copy = new MenuItem();
                    copy.Header = "Copy Path";
                    copy.Icon = this.CreateMenuIcon("Icons.Copy");
                    copy.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
                    copy.Click += async (_, e) =>
                    {
                        await this.CopyTextAsync(selection.SingleFolderPath);
                        e.Handled = true;
                    };

                    var copyFullPath = new MenuItem();
                    copyFullPath.Header = "Copy Full Path";
                    copyFullPath.Icon = this.CreateMenuIcon("Icons.Copy");
                    copyFullPath.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+C" : "Ctrl+Shift+C";
                    copyFullPath.Click += async (_, e) =>
                    {
                        await this.CopyTextAsync(Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath));
                        e.Handled = true;
                    };

                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(addToIgnore);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(history);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(copy);
                    menu.Items.Add(copyFullPath);
                }
            }

            return menu;
        }

        public ContextMenu CreateContextMenuForStagedChanges(ViewModels.Repository repo, ViewModels.WorkingCopy vm, ViewModels.ChangeSelection selection)
        {
            var changes = selection.Changes;
            var menu = new ContextMenu();

            MenuItem ai = null;
            var services = repo.GetPreferredOpenAIServices();
            if (services.Count > 0)
            {
                ai = new MenuItem();
                ai.Icon = this.CreateMenuIcon("Icons.AIAssist");
                ai.Header = "Generate commit message";

                if (services.Count == 1)
                {
                    ai.Click += (_, e) =>
                    {
                        DoOpenAIAssistant(repo, services[0], changes);
                        e.Handled = true;
                    };
                }
                else
                {
                    foreach (var service in services)
                    {
                        var dup = service;

                        var item = new MenuItem();
                        item.Header = service.Name;
                        item.Click += (_, e) =>
                        {
                            DoOpenAIAssistant(repo, dup, changes);
                            e.Handled = true;
                        };

                        ai.Items.Add(item);
                    }
                }
            }

            if (changes.Count == 1)
            {
                var change = changes[0];
                var path = Native.OS.GetAbsPath(repo.FullPath, change.Path);

                if (!selection.HasFolder)
                {
                    TryAddOpenFileToContextMenu(menu, path);

                    var openWithMerger = new MenuItem();
                    openWithMerger.Header = "Open in External Merge Tool";
                    openWithMerger.Icon = this.CreateMenuIcon("Icons.OpenWith");
                    openWithMerger.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+D" : "Ctrl+Shift+D";
                    openWithMerger.Click += (_, ev) =>
                    {
                        vm.UseExternalDiffTool(change, false);
                        ev.Handled = true;
                    };
                    menu.Items.Add(openWithMerger);
                }

                if (!selection.HasFolder || selection.IsSingleFolder)
                {
                    var absPath = selection.IsSingleFolder ? Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath) : path;
                    var explore = new MenuItem();
                    explore.IsEnabled = File.Exists(path) || Directory.Exists(path);
                    explore.Header = "Reveal in File Explorer";
                    explore.Icon = this.CreateMenuIcon("Icons.Explore");
                    explore.IsEnabled = Path.Exists(absPath);
                    explore.Click += (_, e) =>
                    {
                        Native.OS.OpenInFileManager(absPath);
                        e.Handled = true;
                    };
                    menu.Items.Add(explore);
                }

                if (menu.Items.Count > 0)
                    menu.Items.Add(new MenuItem() { Header = "-" });

                var unstage = new MenuItem();
                unstage.Header = "Unstage";
                unstage.Icon = this.CreateMenuIcon("Icons.File.Remove");
                unstage.Tag = "S";
                unstage.Click += async (_, e) =>
                {
                    var next = StagedChangesView.GetNextChangeWithoutSelection();
                    await vm.UnstageChangesAsync(changes, next);
                    e.Handled = true;
                };

                var stash = new MenuItem();
                stash.Header = "Stash...";
                stash.Icon = this.CreateMenuIcon("Icons.Stashes.Add");
                stash.IsEnabled = !vm.UseAmend;
                stash.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.StashChanges(repo, changes));

                    e.Handled = true;
                };

                var patch = new MenuItem();
                patch.Header = "Save as Patch...";
                patch.Icon = this.CreateMenuIcon("Icons.Save");
                patch.Click += async (_, e) =>
                {
                    var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
                    if (storageProvider == null)
                        return;

                    var options = new FilePickerSaveOptions();
                    options.Title = "Save as Patch...";
                    options.DefaultExtension = ".patch";
                    options.FileTypeChoices = [new FilePickerFileType("Patch File") { Patterns = ["*.patch"] }];

                    try
                    {
                        var storageFile = await storageProvider.SaveFilePickerAsync(options);
                        if (storageFile != null)
                            await vm.SaveChangesToPatchAsync(changes, false, storageFile.Path.LocalPath);
                    }
                    catch (Exception exception)
                    {
                        repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
                    }

                    e.Handled = true;
                };

                menu.Items.Add(unstage);
                menu.Items.Add(stash);
                menu.Items.Add(patch);
                menu.Items.Add(new MenuItem() { Header = "-" });

                if (!selection.HasFolder && File.Exists(path) && repo.IsLFSEnabled())
                {
                    var lfs = new MenuItem();
                    lfs.Header = "Git LFS";
                    lfs.Icon = this.CreateMenuIcon("Icons.LFS");

                    var lfsLock = new MenuItem();
                    lfsLock.Header = "Lock";
                    lfsLock.Icon = this.CreateMenuIcon("Icons.Lock");
                    lfsLock.IsEnabled = repo.Remotes.Count > 0;
                    if (repo.Remotes.Count == 1)
                    {
                        lfsLock.Click += async (_, e) =>
                        {
                            await repo.LockLFSFileAsync(repo.Remotes[0].Name, change.Path);
                            e.Handled = true;
                        };
                    }
                    else
                    {
                        foreach (var remote in repo.Remotes)
                        {
                            var remoteName = remote.Name;
                            var lockRemote = new MenuItem();
                            lockRemote.Header = remoteName;
                            lockRemote.Click += async (_, e) =>
                            {
                                await repo.LockLFSFileAsync(remoteName, change.Path);
                                e.Handled = true;
                            };
                            lfsLock.Items.Add(lockRemote);
                        }
                    }
                    lfs.Items.Add(lfsLock);

                    var lfsUnlock = new MenuItem();
                    lfsUnlock.Header = "Unlock";
                    lfsUnlock.Icon = this.CreateMenuIcon("Icons.Unlock");
                    lfsUnlock.IsEnabled = repo.Remotes.Count > 0;
                    if (repo.Remotes.Count == 1)
                    {
                        lfsUnlock.Click += async (_, e) =>
                        {
                            await repo.UnlockLFSFileAsync(repo.Remotes[0].Name, change.Path, false, true);
                            e.Handled = true;
                        };
                    }
                    else
                    {
                        foreach (var remote in repo.Remotes)
                        {
                            var remoteName = remote.Name;
                            var unlockRemote = new MenuItem();
                            unlockRemote.Header = remoteName;
                            unlockRemote.Click += async (_, e) =>
                            {
                                await repo.UnlockLFSFileAsync(remoteName, change.Path, false, true);
                                e.Handled = true;
                            };
                            lfsUnlock.Items.Add(unlockRemote);
                        }
                    }
                    lfs.Items.Add(lfsUnlock);

                    menu.Items.Add(lfs);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                if (ai != null)
                {
                    menu.Items.Add(ai);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                if (selection.IsSingleFolder)
                {
                    var history = new MenuItem();
                    history.Header = "Dir History";
                    history.Icon = this.CreateMenuIcon("Icons.Histories");
                    history.Click += (_, e) =>
                    {
                        this.ShowWindow(new ViewModels.DirHistories(repo, selection.SingleFolderPath));
                        e.Handled = true;
                    };

                    menu.Items.Add(history);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }
                else if (change.Index is not (Models.ChangeState.Added or Models.ChangeState.Renamed))
                {
                    var history = new MenuItem();
                    history.Header = "File History";
                    history.Icon = this.CreateMenuIcon("Icons.Histories");
                    history.Click += (_, e) =>
                    {
                        this.ShowWindow(new ViewModels.FileHistories(repo.FullPath, change.Path));
                        e.Handled = true;
                    };

                    var blame = new MenuItem();
                    blame.Header = "Blame" + " (HEAD-only)";
                    blame.Icon = this.CreateMenuIcon("Icons.Blame");
                    blame.Click += async (_, e) =>
                    {
                        var commit = await new Commands.QuerySingleCommit(repo.FullPath, "HEAD").GetResultAsync();
                        this.ShowWindow(new ViewModels.Blame(repo.FullPath, change.Path, commit));
                        e.Handled = true;
                    };

                    menu.Items.Add(history);
                    menu.Items.Add(blame);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                TryToAddCustomActionsToContextMenu(repo, menu, change.Path);

                var copyPath = new MenuItem();
                copyPath.Header = "Copy Path";
                copyPath.Icon = this.CreateMenuIcon("Icons.Copy");
                copyPath.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
                copyPath.Click += async (_, e) =>
                {
                    await this.CopyTextAsync(selection.IsSingleFolder ? selection.SingleFolderPath : change.Path);
                    e.Handled = true;
                };

                var copyFullPath = new MenuItem();
                copyFullPath.Header = "Copy Full Path";
                copyFullPath.Icon = this.CreateMenuIcon("Icons.Copy");
                copyFullPath.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+C" : "Ctrl+Shift+C";
                copyFullPath.Click += async (_, e) =>
                {
                    var target = selection.IsSingleFolder ? Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath) : path;
                    await this.CopyTextAsync(target);
                    e.Handled = true;
                };

                menu.Items.Add(copyPath);
                menu.Items.Add(copyFullPath);
            }
            else
            {
                if (selection.IsSingleFolder)
                {
                    var dir = Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath);
                    var explore = new MenuItem();
                    explore.IsEnabled = Directory.Exists(dir);
                    explore.Header = "Reveal in File Explorer";
                    explore.Icon = this.CreateMenuIcon("Icons.Explore");
                    explore.Click += (_, e) =>
                    {
                        Native.OS.OpenInFileManager(dir);
                        e.Handled = true;
                    };

                    menu.Items.Add(explore);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                var unstage = new MenuItem();
                unstage.Header = string.Format("Unstage {0} files", changes.Count);
                unstage.Icon = this.CreateMenuIcon("Icons.File.Remove");
                unstage.Tag = "S";
                unstage.Click += async (_, e) =>
                {
                    var next = StagedChangesView.GetNextChangeWithoutSelection();
                    await vm.UnstageChangesAsync(changes, next);
                    e.Handled = true;
                };

                var stash = new MenuItem();
                stash.Header = string.Format("Stash {0} files...", changes.Count);
                stash.Icon = this.CreateMenuIcon("Icons.Stashes.Add");
                stash.IsEnabled = !vm.UseAmend;
                stash.Click += (_, e) =>
                {
                    if (repo.CanCreatePopup())
                        repo.ShowPopup(new ViewModels.StashChanges(repo, changes));

                    e.Handled = true;
                };

                var patch = new MenuItem();
                patch.Header = "Save as Patch...";
                patch.Icon = this.CreateMenuIcon("Icons.Save");
                patch.Click += async (_, e) =>
                {
                    var storageProvider = TopLevel.GetTopLevel(this)?.StorageProvider;
                    if (storageProvider == null)
                        return;

                    var options = new FilePickerSaveOptions();
                    options.Title = "Save as Patch...";
                    options.DefaultExtension = ".patch";
                    options.FileTypeChoices = [new FilePickerFileType("Patch File") { Patterns = ["*.patch"] }];

                    try
                    {
                        var storageFile = await storageProvider.SaveFilePickerAsync(options);
                        if (storageFile != null)
                            await vm.SaveChangesToPatchAsync(changes, false, storageFile.Path.LocalPath);
                    }
                    catch (Exception exception)
                    {
                        repo.SendNotification($"Failed to save as patch: {exception.Message}", true);
                    }

                    e.Handled = true;
                };

                menu.Items.Add(unstage);
                menu.Items.Add(stash);
                menu.Items.Add(patch);

                if (ai != null)
                {
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(ai);
                }

                if (selection.IsSingleFolder)
                {
                    var history = new MenuItem();
                    history.Header = "Dir History";
                    history.Icon = this.CreateMenuIcon("Icons.Histories");
                    history.Click += (_, e) =>
                    {
                        this.ShowWindow(new ViewModels.DirHistories(repo, selection.SingleFolderPath));
                        e.Handled = true;
                    };

                    var copyPath = new MenuItem();
                    copyPath.Header = "Copy Path";
                    copyPath.Icon = this.CreateMenuIcon("Icons.Copy");
                    copyPath.Tag = OperatingSystem.IsMacOS() ? "⌘+C" : "Ctrl+C";
                    copyPath.Click += async (_, e) =>
                    {
                        await this.CopyTextAsync(selection.SingleFolderPath);
                        e.Handled = true;
                    };

                    var copyFullPath = new MenuItem();
                    copyFullPath.Header = "Copy Full Path";
                    copyFullPath.Icon = this.CreateMenuIcon("Icons.Copy");
                    copyFullPath.Tag = OperatingSystem.IsMacOS() ? "⌘+⇧+C" : "Ctrl+Shift+C";
                    copyFullPath.Click += async (_, e) =>
                    {
                        await this.CopyTextAsync(Native.OS.GetAbsPath(repo.FullPath, selection.SingleFolderPath));
                        e.Handled = true;
                    };

                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(history);
                    menu.Items.Add(new MenuItem() { Header = "-" });
                    menu.Items.Add(copyPath);
                    menu.Items.Add(copyFullPath);
                }
            }

            return menu;
        }

        private void TryAddOpenFileToContextMenu(ContextMenu menu, string fullpath)
        {
            var openWith = new MenuItem();
            openWith.Header = "Open";
            openWith.Icon = this.CreateMenuIcon("Icons.OpenWith");
            openWith.IsEnabled = File.Exists(fullpath);
            if (openWith.IsEnabled)
            {
                var defaultEditor = new MenuItem();
                defaultEditor.Header = "Default Editor (System)";
                defaultEditor.Tag = OperatingSystem.IsMacOS() ? "⌘+O" : "Ctrl+O";
                defaultEditor.Click += (_, ev) =>
                {
                    Native.OS.OpenWithDefaultEditor(fullpath);
                    ev.Handled = true;
                };

                openWith.Items.Add(defaultEditor);

                var tools = Native.OS.ExternalTools;
                if (tools.Count > 0)
                {
                    openWith.Items.Add(new MenuItem() { Header = "-" });

                    for (var i = 0; i < tools.Count; i++)
                    {
                        var tool = tools[i];
                        var item = new MenuItem();
                        item.Header = tool.Name;
                        item.Icon = new Image { Width = 16, Height = 16, Source = tool.IconImage };
                        item.Click += (_, e) =>
                        {
                            tool.Launch(fullpath.Quoted());
                            e.Handled = true;
                        };

                        openWith.Items.Add(item);
                    }
                }
            }
            menu.Items.Add(openWith);
        }

        private void TryToAddCustomActionsToContextMenu(ViewModels.Repository repo, ContextMenu menu, string path)
        {
            var actions = repo.GetCustomActions(Models.CustomActionScope.File);
            if (actions.Count == 0)
                return;

            var target = new Models.CustomActionTargetFile(path, null);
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
                    await repo.ExecCustomActionAsync(dup, target);
                    e.Handled = true;
                };

                custom.Items.Add(item);
            }

            menu.Items.Add(custom);
            menu.Items.Add(new MenuItem() { Header = "-" });
        }

        private void DoOpenAIAssistant(ViewModels.Repository repo, AI.Service serivce, List<Models.Change> changes)
        {
            var owner = TopLevel.GetTopLevel(this) as Window;
            if (owner == null)
                return;

            var assistant = new ViewModels.AIAssistant(repo, serivce, changes);
            var view = new AIAssistant() { DataContext = assistant };
            view.Show(owner);
        }
    }
}
