using System.IO;
namespace OfflinePackageGenerator
{
    internal sealed class TextImageService
    {
        private readonly AppConfiguration _cfg; public TextImageService(AppConfiguration cfg) { _cfg = cfg; }
        public void Transfer(string outputDirectory)
        {
            if (!Directory.Exists(_cfg.TextImagesSourcePath)) return;
            CopyDirectory(_cfg.TextImagesSourcePath, Path.Combine(outputDirectory, "images", "catalog"));
        }
        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (var f in Directory.GetFiles(source)) File.Copy(f, Path.Combine(target, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(source)) CopyDirectory(d, Path.Combine(target, Path.GetFileName(d)));
        }
    }
}
