using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SourceGit.ViewModels
{
    public class WorkingCopyRevisionFiles(string repo, bool workingDirectory) : ObservableObject, IRevisionFiles
    {
        public string RevisionFilesKey => $"{(workingDirectory ? "worktree" : "index")}-{_version}";

        public string RevisionFileSearchFilter
        {
            get => _filter;
            set
            {
                if (SetProperty(ref _filter, value))
                    _ = UpdateSuggestionsAsync();
            }
        }

        public List<string> RevisionFileSearchSuggestion
        {
            get => _suggestions;
            private set => SetProperty(ref _suggestions, value);
        }

        public string ViewRevisionFilePath
        {
            get => _viewPath;
            private set => SetProperty(ref _viewPath, value);
        }

        public object ViewRevisionFileContent
        {
            get => _content;
            private set => SetProperty(ref _content, value);
        }

        public bool CanOpenRevisionFileWithDefaultEditor
        {
            get => _canOpen;
            private set => SetProperty(ref _canOpen, value);
        }

        public void Invalidate()
        {
            if (_files == null)
                return;

            _files = null;
            _version++;
            ++_previewRequest;
            RevisionFileSearchSuggestion = null;
            OnPropertyChanged(nameof(RevisionFilesKey));
        }

        public void ClearRevisionFileSearchFilter() => RevisionFileSearchFilter = string.Empty;

        public void CancelRevisionFileSuggestions()
        {
            ++_searchRequest;
            RevisionFileSearchSuggestion = null;
        }

        public string GetAbsPath(string path) => Native.OS.GetAbsPath(repo, path);

        public async Task<List<Models.Object>> GetRevisionFilesUnderFolderAsync(string path)
        {
            var files = await GetFilesAsync().ConfigureAwait(false);
            if (!string.IsNullOrEmpty(path) && !path.EndsWith('/'))
                return files.TryGetValue(path, out var file) ? [file] : [];

            var prefix = path ?? string.Empty;
            var children = new Dictionary<string, Models.Object>(StringComparer.Ordinal);
            foreach (var file in files.Values)
            {
                if (!file.Path.StartsWith(prefix, StringComparison.Ordinal))
                    continue;

                var separator = file.Path.IndexOf('/', prefix.Length);
                if (separator < 0)
                {
                    children.TryAdd(file.Path, file);
                }
                else
                {
                    var folder = file.Path[..separator];
                    children.TryAdd(folder, new Models.Object { Path = folder, Type = Models.ObjectType.Tree });
                }
            }

            return children.Values.ToList();
        }

        public async Task ViewRevisionFileAsync(Models.Object file)
        {
            var request = ++_previewRequest;
            ViewRevisionFilePath = file?.Path ?? string.Empty;
            ViewRevisionFileContent = null;
            CanOpenRevisionFileWithDefaultEditor = false;
            if (file == null)
                return;

            try
            {
                var preview = await Task.Run(() => ReadPreviewAsync(file));
                if (request != _previewRequest)
                    return;

                ViewRevisionFileContent = preview.Content;
                CanOpenRevisionFileWithDefaultEditor = preview.CanOpen;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (request == _previewRequest)
                    ViewRevisionFileContent = new Models.RevisionTextFile { FileName = file.Path, Content = e.Message };
            }
        }

        public async Task OpenRevisionFileAsync(string path, Models.ExternalTool tool)
        {
            var fullPath = GetAbsPath(path);
            if (workingDirectory)
            {
                if (!CanReadWorkingPath(path) || new FileInfo(fullPath).LinkTarget != null || !File.Exists(fullPath))
                    return;
            }
            else
            {
                fullPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), Path.GetFileName(path));
                await Commands.SaveRevisionFile.RunAsync(repo, string.Empty, path, fullPath);
            }

            if (tool == null)
                Native.OS.OpenWithDefaultEditor(fullPath);
            else
                tool.Launch(fullPath.Quoted());
        }

        private Task<Dictionary<string, Models.Object>> GetFilesAsync() => _files ??= LoadFilesAsync();

        private async Task<Dictionary<string, Models.Object>> LoadFilesAsync()
        {
            var files = await new Commands.QueryWorkingCopyFiles(repo, workingDirectory).GetResultAsync().ConfigureAwait(false);
            if (!workingDirectory)
                return files;

            foreach (var file in files.Values.ToArray())
            {
                var fullPath = GetAbsPath(file.Path);
                var exists = file.Type == Models.ObjectType.Commit ? Directory.Exists(fullPath) :
                    File.Exists(fullPath) || new FileInfo(fullPath).LinkTarget != null;
                if (!exists)
                    files.Remove(file.Path);
            }

            return files;
        }

        private async Task UpdateSuggestionsAsync()
        {
            var request = ++_searchRequest;
            var filter = _filter;
            if (string.IsNullOrEmpty(filter))
            {
                RevisionFileSearchSuggestion = null;
                return;
            }

            var version = _version;
            var files = await GetFilesAsync();
            if (request != _searchRequest || version != _version)
                return;

            RevisionFileSearchSuggestion = files.Keys
                .Where(path => path.Length != filter.Length && path.Contains(filter, StringComparison.OrdinalIgnoreCase))
                .Take(100)
                .ToList();
        }

        private async Task<(object Content, bool CanOpen)> ReadPreviewAsync(Models.Object file)
        {
            var fullPath = GetAbsPath(file.Path);
            if (file.Type == Models.ObjectType.Commit)
            {
                var gitDir = Path.Combine(fullPath, ".git");
                if (!CanReadWorkingPath(file.Path) || new DirectoryInfo(fullPath).LinkTarget != null ||
                    !(File.Exists(gitDir) || Directory.Exists(gitDir)))
                    return (new Models.RevisionSubmodule(file.SHA), false);

                var submodule = await new Commands.QuerySubmoduleRevision(fullPath, workingDirectory ? "HEAD" : file.SHA).GetResultAsync();
                return (submodule, false);
            }

            if (workingDirectory)
            {
                if (!CanReadWorkingPath(file.Path))
                    return (new Models.RevisionTextFile { FileName = file.Path, Content = "File is inside a linked directory." }, false);

                if (new FileInfo(fullPath).LinkTarget is { } target)
                    return (new Models.RevisionTextFile { FileName = file.Path, Content = target }, false);
            }

            await using var stream = workingDirectory ? File.OpenRead(fullPath) :
                await Commands.QueryFileContent.RunAsync(repo, string.Empty, file.Path);
            var decoder = ImageSource.GetDecoder(file.Path);
            if (decoder != Models.ImageDecoder.None)
            {
                var image = ImageSource.LoadFromStream(stream, decoder);
                if (image.Bitmap != null)
                    return (new Models.RevisionImageFile(file.Path, image.Bitmap, image.Size), true);
            }

            stream.Position = 0;
            var sample = new byte[8192];
            var count = await stream.ReadAtLeastAsync(sample, sample.Length, false);
            var hasUnicodePreamble = count >= 2 && ((sample[0] == 0xFF && sample[1] == 0xFE) || (sample[0] == 0xFE && sample[1] == 0xFF));
            if (!hasUnicodePreamble && Array.IndexOf(sample, (byte)0, 0, count) >= 0)
                return (new Models.RevisionBinaryFile(repo, file.Path, workingDirectory ? null : string.Empty, stream.Length), true);

            stream.Position = 0;
            using var reader = new StreamReader(stream);
            var content = await reader.ReadToEndAsync();
            var lfs = Models.LFSObject.Parse(content);
            if (lfs != null)
                return (new Models.RevisionLFSObject { Object = lfs }, true);

            return (new Models.RevisionTextFile { FileName = file.Path, Content = content }, true);
        }

        private bool CanReadWorkingPath(string path)
        {
            for (var separator = path.IndexOf('/'); separator >= 0; separator = path.IndexOf('/', separator + 1))
            {
                if (new DirectoryInfo(GetAbsPath(path[..separator])).LinkTarget != null)
                    return false;
            }

            return true;
        }

        private Task<Dictionary<string, Models.Object>> _files;
        private string _filter = string.Empty;
        private List<string> _suggestions;
        private string _viewPath = string.Empty;
        private object _content;
        private bool _canOpen;
        private int _version;
        private int _searchRequest;
        private int _previewRequest;
    }
}
