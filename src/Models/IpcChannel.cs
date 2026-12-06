using System;
using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SourceGit.Models
{
    public class IpcChannel : IDisposable
    {
        public bool IsFirstInstance { get; private set; }

        public event Action<string> MessageReceived;

        public IpcChannel()
        {
            IsFirstInstance = false;

            var directories = Native.OS.BasicDirectories;
            var lockDirectory = directories.ConfigDir;
            if (OperatingSystem.IsMacOS())
            {
                lockDirectory = directories.CacheDir;
                Directory.CreateDirectory(lockDirectory);
            }

            try
            {
                _singletonLock = File.Open(Path.Combine(lockDirectory, "process.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                IsFirstInstance = true;
            }
            catch (IOException)
            {
                // Another instance owns the lock.
            }

            if (IsFirstInstance)
            {
                _server = new NamedPipeServerStream(
                    GetPipeName(),
                    PipeDirection.In,
                    -1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                _cancellationTokenSource = new CancellationTokenSource();
                Task.Run(StartServer);
            }
        }

        public bool TrySendToFirstInstance(string cmd)
        {
            try
            {
                using (var client = new NamedPipeClientStream(".", GetPipeName(), PipeDirection.Out, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
                {
                    client.Connect(1000);
                    if (!client.IsConnected)
                        return false;

                    using (var writer = new StreamWriter(client, leaveOpen: true))
                    {
                        writer.WriteLine(cmd);
                        writer.Flush();
                    }

                    if (OperatingSystem.IsWindows())
                        client.WaitForPipeDrain();
                    else
                        Thread.Sleep(1000);

                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            _cancellationTokenSource?.Cancel();
            _singletonLock?.Dispose();
        }

        private string GetPipeName()
        {
            // SourceGit does not support multiple instances on macOS, so we can use a fixed pipe name for macOS.
            if (OperatingSystem.IsMacOS())
                return "SourceGit";

            var configDir = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Native.OS.BasicDirectories.ConfigDir));
            if (OperatingSystem.IsWindows())
                configDir = configDir.ToUpperInvariant();

            var hashStr = $"{Environment.UserName}_{configDir}";
            var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hashStr))).Substring(0, 10);
            return $"SG_{hash}";
        }

        private async void StartServer()
        {
            using var reader = new StreamReader(_server);

            while (!_cancellationTokenSource.IsCancellationRequested)
            {
                try
                {
                    await _server.WaitForConnectionAsync(_cancellationTokenSource.Token);

                    if (!_cancellationTokenSource.IsCancellationRequested)
                    {
                        var line = await reader.ReadToEndAsync(_cancellationTokenSource.Token);
                        MessageReceived?.Invoke(line.Trim());
                    }

                    _server.Disconnect();
                }
                catch
                {
                    if (!_cancellationTokenSource.IsCancellationRequested && _server.IsConnected)
                        _server.Disconnect();
                }
            }
        }

        private FileStream _singletonLock = null;
        private NamedPipeServerStream _server = null;
        private CancellationTokenSource _cancellationTokenSource = null;
    }
}
