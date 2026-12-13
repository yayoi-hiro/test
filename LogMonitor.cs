using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ApiCaller
{
    public class LogMonitor : IDisposable
    {
        private FileSystemWatcher watcher;
        private string logPath;
        private long lastPosition;

        private FileStream currentFile;
        private string currentFileId;

        private readonly object lockObject = new object();
        private readonly Dictionary<string, Action<string>> targets = new Dictionary<string, Action<string>>();

        private Timer checkTimer;
        private bool disposed;

        public LogMonitor(string path)
        {
            logPath = Path.GetFullPath(path);
        }

        public void AddTarget(string text, Action<string> action)
        {
            lock (lockObject)
            {
                targets[text] = action;
            }
        }

        public void Start()
        {
            lock (lockObject)
            {
                if (watcher != null)
                {
                    return;
                }

                watcher = new FileSystemWatcher();
                watcher.Path = Path.GetDirectoryName(logPath);
                watcher.Filter = Path.GetFileName(logPath);
                watcher.NotifyFilter = NotifyFilters.LastWrite
                                     | NotifyFilters.Size
                                     | NotifyFilters.FileName;

                watcher.Changed += Watcher_Changed;
                watcher.Created += Watcher_Changed;
                watcher.Deleted += Watcher_Deleted;
                watcher.Renamed += Watcher_Renamed;

                watcher.EnableRaisingEvents = true;

                checkTimer = new Timer(CheckFile, null, 1000, 1000);

                // 監視開始時点のファイルを確認
                CheckFile(null, true);
            }
        }

        private void Watcher_Changed(object sender, FileSystemEventArgs e)
        {
            ReadNewLines();
        }

        private void Watcher_Deleted(object sender, FileSystemEventArgs e)
        {
            lock (lockObject)
            {
                ResetFile();
            }
        }

        private void Watcher_Renamed(object sender, RenamedEventArgs e)
        {
            if (string.Equals(e.FullPath, logPath, StringComparison.OrdinalIgnoreCase))
            {
                ReadNewLines();
            }
            else
            {
                lock (lockObject)
                {
                    ResetFile();
                }
            }
        }

        private void CheckFile(object state)
        {
            CheckFile(state, false);
        }

        private void CheckFile(object state, bool initialize)
        {
            lock (lockObject)
            {
                if (disposed)
                {
                    return;
                }

                try
                {
                    if (!File.Exists(logPath))
                    {
                        ResetFile();
                        return;
                    }

                    string fileId = GetFileId(logPath);

                    // ファイルが新しくなった場合
                    if (currentFile == null || currentFileId != fileId)
                    {
                        ResetFile();

                        currentFile = new FileStream(
                            logPath,
                            FileMode.Open,
                            FileAccess.Read,
                            FileShare.ReadWrite | FileShare.Delete);

                        currentFileId = fileId;

                        // 初回は既存ログを読み飛ばす
                        lastPosition = initialize ? currentFile.Length : 0;
                    }
                }
                catch (IOException)
                {
                    ResetFile();
                }

                if (!initialize)
                {
                    ReadNewLinesInternal();
                }
            }
        }

        private string GetFileId(string path)
        {
            FileInfo info = new FileInfo(path);
            return info.CreationTimeUtc.Ticks.ToString() + "_" + info.Length.ToString();
        }

        private void ReadNewLines()
        {
            lock (lockObject)
            {
                if (disposed)
                {
                    return;
                }

                CheckFile(null);
            }
        }

        private void ReadNewLinesInternal()
        {
            if (currentFile == null)
            {
                return;
            }

            try
            {
                if (currentFile.Length < lastPosition)
                {
                    lastPosition = 0;
                }

                currentFile.Seek(lastPosition, SeekOrigin.Begin);

                using (StreamReader reader = new StreamReader(
                    currentFile, Encoding.UTF8, true, 1024, true))
                {
                    string line;

                    while ((line = reader.ReadLine()) != null)
                    {
                        foreach (var target in targets)
                        {
                            if (line.Contains(target.Key))
                            {
                                target.Value?.Invoke(line);
                            }
                        }
                    }

                    lastPosition = currentFile.Position;
                }
            }
            catch (IOException)
            {
                ResetFile();
            }
            catch (ObjectDisposedException)
            {
                ResetFile();
            }
        }

        private void ResetFile()
        {
            if (currentFile != null)
            {
                currentFile.Dispose();
                currentFile = null;
            }

            currentFileId = null;
            lastPosition = 0;
        }

        public void Stop()
        {
            lock (lockObject)
            {
                if (watcher != null)
                {
                    watcher.EnableRaisingEvents = false;
                    watcher.Dispose();
                    watcher = null;
                }

                if (checkTimer != null)
                {
                    checkTimer.Dispose();
                    checkTimer = null;
                }

                ResetFile();
            }
        }

        public void Dispose()
        {
            Stop();

            lock (lockObject)
            {
                disposed = true;
            }
        }
    }
}
