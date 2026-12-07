using System.Collections.Generic;
using System.Threading.Tasks;

namespace SourceGit.ViewModels
{
    public interface IRevisionFiles
    {
        string RevisionFilesKey { get; }
        string RevisionFileSearchFilter { get; set; }
        List<string> RevisionFileSearchSuggestion { get; }
        string ViewRevisionFilePath { get; }
        object ViewRevisionFileContent { get; }
        bool CanOpenRevisionFileWithDefaultEditor { get; }

        void ClearRevisionFileSearchFilter();
        void CancelRevisionFileSuggestions();
        string GetAbsPath(string path);
        Task<List<Models.Object>> GetRevisionFilesUnderFolderAsync(string path);
        Task ViewRevisionFileAsync(Models.Object file);
        Task OpenRevisionFileAsync(string path, Models.ExternalTool tool);
    }
}
