using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace OfflinePackageGenerator
{
    internal sealed class ImageService
    {
        private readonly AppConfiguration _cfg; private readonly FileLogger _log;
        public ImageService(AppConfiguration cfg, FileLogger log) { _cfg = cfg; _log = log; }
        public async Task<int> CopyAndResizeAsync(IEnumerable<string> fileNames, string outputDirectory)
        {
            string temp = Path.Combine(outputDirectory, "tmp"), images = Path.Combine(outputDirectory, "images");
            Recreate(temp); Recreate(images); int count = 0;
            foreach (var name in fileNames)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                string source = Path.Combine(_cfg.PictureSourcePath, name), target = Path.Combine(temp, Path.GetFileName(name));
                if (!File.Exists(source)) { _log.Info("Missing picture: " + source); continue; }
                File.Copy(source, target, true); File.SetAttributes(target, FileAttributes.Normal); count++;
            }
            if (File.Exists(_cfg.ResizerPath) && count > 0)
            {
                var psi = new ProcessStartInfo { FileName = _cfg.ResizerPath, Arguments = $"SCALE=0.3 SOURCE=\"{temp}\" TARGET=\"{images}\"", UseShellExecute = false, CreateNoWindow = true };
                using (var p = Process.Start(psi)) { await Task.Run(() => p.WaitForExit()); if (p.ExitCode != 0) throw new InvalidOperationException("LWResizePics.exe failed with exit code " + p.ExitCode); }
            }
            else
            {
                foreach (var f in Directory.GetFiles(temp)) File.Copy(f, Path.Combine(images, Path.GetFileName(f)), true);
                if (!File.Exists(_cfg.ResizerPath)) _log.Info("Resizer not found; original pictures were copied without resizing: " + _cfg.ResizerPath);
            }
            return count;
        }
        public void CopyResizerTool(string outputDirectory)
        {
            if (!File.Exists(_cfg.ResizerPath)) return;
            string dir = Path.Combine(outputDirectory, "resizer"); Recreate(dir); File.Copy(_cfg.ResizerPath, Path.Combine(dir, Path.GetFileName(_cfg.ResizerPath)), true);
        }
        private static void Recreate(string dir) { if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); }
    }
}
