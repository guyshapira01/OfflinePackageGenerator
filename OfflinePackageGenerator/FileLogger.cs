using System;
using System.IO;
using System.Text;

namespace OfflinePackageGenerator
{
    internal sealed class FileLogger : IDisposable
    {
        private readonly StreamWriter _writer;
        public string LogPath { get; }
        public FileLogger(string addKey)
        {
            var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs"); Directory.CreateDirectory(dir);
            LogPath = Path.Combine(dir, $"OfflinePackage_{Safe(addKey)}_{DateTime.Now:yyyyMMdd_HHmmss}.log");
            _writer = new StreamWriter(LogPath, false, Encoding.UTF8) { AutoFlush = true };
        }
        public void Info(string text) => Write("INFO", text);
        public void Error(Exception ex) => Write("ERROR", ex.ToString());
        public void Error(string text) => Write("ERROR", text);
        private void Write(string level, string text) => _writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {text}");
        private static string Safe(string value) { foreach (var c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_'); return value; }
        public void Dispose() => _writer.Dispose();
    }
}
