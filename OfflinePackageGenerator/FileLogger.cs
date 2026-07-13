using System;
using System.IO;
using System.Text;
using System.Threading;

namespace OfflinePackageGenerator
{
    internal sealed class FileLogger : IDisposable
    {
        private readonly StreamWriter _writer;
        private readonly object _sync = new object();
        private readonly Timer _flushTimer;
        public string LogPath { get; }
        public FileLogger(string addKey)
        {
            var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs"); Directory.CreateDirectory(dir);
            LogPath = Path.Combine(dir, $"OfflinePackage_{Safe(addKey)}_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            // Buffered writes (AutoFlush=false) drastically improve throughput for millions of rows.
            // A timer flushes once a second so the log remains close to real-time for tailing.
            _writer = new StreamWriter(LogPath, false, Encoding.UTF8) { AutoFlush = false };
            _flushTimer = new Timer(_ => { try { lock (_sync) _writer.Flush(); } catch { } }, null, 1000, 1000);
        }
        public void Info(string text) => Write("INFO", text);
        public void Warn(string text) => Write("WARN", text);
        public void Error(Exception ex) => Write("ERROR", ex.ToString());
        public void Error(string text) => Write("ERROR", text);
        public void Fatal(string text) => Write("FATAL", text);
        private void Write(string level, string text)
        {
            lock (_sync) _writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {text}");
        }
        private static string Safe(string value) { foreach (var c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_'); return value; }
        public void Dispose()
        {
            try { _flushTimer.Dispose(); } catch { }
            try { lock (_sync) { _writer.Flush(); _writer.Dispose(); } } catch { }
        }
    }
}
