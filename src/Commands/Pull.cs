using System.Text;

namespace SourceGit.Commands
{
    public class Pull : Command
    {
        public Pull(string repo, Models.Remote remote, Models.Branch remoteBranch, bool? useRebase)
        {
            WorkingDirectory = repo;
            Context = repo;
            SSHKey = remote.PrivateSSHKey;

            var builder = new StringBuilder("pull --verbose --progress", 512);
            if (useRebase is { } rebase)
                builder.Append(rebase ? " --rebase=true" : " --rebase=false");

            builder.Append(' ').Append(remote.Name);

            if (remoteBranch != null)
                builder.Append(' ').Append(remoteBranch.Name);

            Args = builder.ToString();
        }
    }
}
