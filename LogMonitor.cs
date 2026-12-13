using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ApiCaller
{


    public class LogMonitor : IDisposable
    {
        private FileSystemWatcher watcher;
        private string logPath;
        private long lastPosition;
        private readonly object lockObject = new object();

        private Dictionary<string, Action<string>> targets = new Dictionary<string, Action<string>>();

        public LogMonitor(string path)
        {
            logPath = Path.GetFullPath(path);
        }

        public void AddTarget(string text, Action<string> action)
        {
            targets[text] = action;
        }

        public void Start()
        {
            lock (lockObject)
            {
                if (watcher != null)
                {
                    return;
                }

                lastPosition = File.Exists(logPath) ? new FileInfo(logPath).Length : 0;

                watcher = new FileSystemWatcher();
                watcher.Path = Path.GetDirectoryName(logPath);
                watcher.Filter = Path.GetFileName(logPath);
                watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName;

                watcher.Created += Watcher_Changed;
                watcher.Changed += Watcher_Changed;
                watcher.Renamed += Watcher_Renamed;

                watcher.EnableRaisingEvents = true;
            }
        }

        private void Watcher_Renamed(object sender, RenamedEventArgs e)
        {
            Watcher_Changed(sender, e);
        }

        private void Watcher_Changed(object sender, FileSystemEventArgs e)
        {
            lock (lockObject)
            {
                try
                {
                    using (FileStream fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    {
                        if (fs.Length < lastPosition)
                        {
                            lastPosition = 0;
                        }

                        fs.Seek(lastPosition, SeekOrigin.Begin);

                        using (StreamReader reader = new StreamReader(fs, Encoding.UTF8, true))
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

                            lastPosition = fs.Position;
                        }
                    }
                }
                catch (IOException)
                {
                }
            }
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
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
