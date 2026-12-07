using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace SourceGit.Commands
{
    public class QueryWorkingCopyFiles : Command
    {
        public QueryWorkingCopyFiles(string repo, bool workingDirectory)
        {
            WorkingDirectory = repo;
            Context = repo;
            Args = "ls-files -z -t --stage --cached";
            if (workingDirectory)
                Args += " --others --exclude-standard";

            _workingDirectory = workingDirectory;
        }

        public async Task<Dictionary<string, Models.Object>> GetResultAsync()
        {
            var files = new Dictionary<string, Models.Object>(StringComparer.Ordinal);
            var result = await ReadToEndAsync().ConfigureAwait(false);
            if (!result.IsSuccess)
                return files;

            foreach (var record in result.StdOut.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
                if (record.StartsWith("? ", StringComparison.Ordinal))
                {
                    var path = record[2..];
                    files.TryAdd(path, new Models.Object { Path = path, Type = Models.ObjectType.Blob });
                    continue;
                }

                var separator = record.IndexOf('\t');
                if (separator <= 2)
                    continue;

                var info = record[2..separator].Split(' ');
                if (info.Length != 3 || (!_workingDirectory && info[2] != "0"))
                    continue;

                var file = new Models.Object
                {
                    Path = record[(separator + 1)..],
                    SHA = info[1],
                    Type = info[0] == "160000" ? Models.ObjectType.Commit : Models.ObjectType.Blob,
                };
                files.TryAdd(file.Path, file);
            }

            return files;
        }

        private readonly bool _workingDirectory;
    }
}
