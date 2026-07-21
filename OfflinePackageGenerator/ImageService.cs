using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Threading.Tasks;
using System.Threading;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Bmp;
using SixLabors.ImageSharp.Formats.Gif;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Tiff;
using SixLabors.ImageSharp.Processing;
using System.Linq;
using ImageSharpImage = SixLabors.ImageSharp.Image;
using ImageSharpSize = SixLabors.ImageSharp.Size;
namespace OfflinePackageGenerator
{
    internal sealed class ImageService
    {
        private readonly AppConfiguration _cfg;
        private readonly FileLogger _log;
        private readonly ErrorReport _report;
        public ImageService(AppConfiguration cfg, FileLogger log, ErrorReport report = null) { _cfg = cfg; _log = log; _report = report; }

        /// <summary>
        /// Copies pictures from the source library to a temp folder, then resizes them into 'images'.
        /// Every per-file error is caught, logged, reported, and skipped – it never aborts the run.
        /// </summary>
        public async Task<int> CopyAndResizeAsync(IEnumerable<string> fileNames, string outputDirectory)
        {
            string temp = Path.Combine(outputDirectory, "tmp"), images = Path.Combine(outputDirectory, "images");
            Recreate(temp); Recreate(images);

            var names = fileNames.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            if (_report != null) System.Threading.Interlocked.Add(ref _report.ImagesRequested, names.Count);

            int copied = 0, missing = 0;
            foreach (var name in names)
            {
                string source = Path.Combine(_cfg.PictureSourcePath, name);
                string target = Path.Combine(temp, Path.GetFileName(name));
                if (!File.Exists(source))
                {
                    missing++;
                    _log?.Warn("Missing picture: " + source);
                    _report?.AddImageFailure(name, "Copy", "Source not found");
                    continue;
                }
                try
                {
                    File.Copy(source, target, true);
                    File.SetAttributes(target, FileAttributes.Normal);
                    copied++;
                }
                catch (Exception ex)
                {
                    _log?.Error($"Failed to copy picture '{source}': {ex.Message}");
                    _report?.AddImageFailure(name, "Copy", ex.Message);
                }
            }

            if (_report != null)
            {
                System.Threading.Interlocked.Add(ref _report.ImagesCopied, copied);
                System.Threading.Interlocked.Add(ref _report.ImagesMissing, missing);
            }

            if (File.Exists(_cfg.ResizerPath) && copied > 0)
            {
                await ResizeImagesInFolderAsync(temp, images, _cfg.Scale);
            }
            else
            {
                foreach (var f in Directory.GetFiles(temp))
                {
                    try { File.Copy(f, Path.Combine(images, Path.GetFileName(f)), true); }
                    catch (Exception ex) { _log?.Error($"Failed to copy unresized picture '{f}': {ex.Message}"); _report?.AddImageFailure(Path.GetFileName(f), "CopyUnresized", ex.Message); }
                }
                if (!File.Exists(_cfg.ResizerPath)) _log?.Info("Resizer not found; original pictures were copied without resizing: " + _cfg.ResizerPath);
            }
            return copied;
        }
        public void CopyResizerTool(string outputDirectory)
        {
            if (!File.Exists(_cfg.ResizerPath)) return;
            string dir = Path.Combine(outputDirectory, "resizer"); Recreate(dir); File.Copy(_cfg.ResizerPath, Path.Combine(dir, Path.GetFileName(_cfg.ResizerPath)), true);
        }
        private static void Recreate(string dir) { if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir); }

        private async Task ResizeImagesInFolderAsync(
    string sourceDirectory,
    string targetDirectory,
    double scale = 0.30,
    CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(sourceDirectory)) throw new ArgumentException("Source directory is required.", nameof(sourceDirectory));
            if (string.IsNullOrWhiteSpace(targetDirectory)) throw new ArgumentException("Target directory is required.", nameof(targetDirectory));
            if (!Directory.Exists(sourceDirectory)) throw new DirectoryNotFoundException($"Source directory was not found: {sourceDirectory}");
            if (scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale), "Scale must be greater than zero.");

            Directory.CreateDirectory(targetDirectory);

            var supportedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tif", ".tiff" };

            var files = Directory
                .EnumerateFiles(sourceDirectory, "*.*", SearchOption.TopDirectoryOnly)
                .Where(file => supportedExtensions.Contains(Path.GetExtension(file)))
                .ToList();

            // Run resize in parallel – ImageSharp instances are independent.
            int maxParallel = Math.Max(1, Environment.ProcessorCount);
            var semaphore = new SemaphoreSlim(maxParallel);
            var tasks = files.Select(async sourceFile =>
            {
                await semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    string targetFile = Path.Combine(targetDirectory, Path.GetFileName(sourceFile));
                    try
                    {
                        await ResizeSingleImageAsync(sourceFile, targetFile, scale, cancellationToken).ConfigureAwait(false);
                        if (_report != null) System.Threading.Interlocked.Increment(ref _report.ImagesResized);
                    }
                    catch (Exception ex)
                    {
                        _log?.Error($"Resize failed for '{sourceFile}': {ex.Message}");
                        _report?.AddImageFailure(Path.GetFileName(sourceFile), "Resize", ex.Message);
                        if (_report != null) System.Threading.Interlocked.Increment(ref _report.ImagesResizeFailed);
                        // Fallback: copy the original so the image still ships (just larger).
                        try { File.Copy(sourceFile, targetFile, true); }
                        catch (Exception exCopy) { _log?.Error($"Fallback copy also failed for '{sourceFile}': {exCopy.Message}"); }
                    }
                }
                finally { semaphore.Release(); }
            }).ToList();

            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        private static async Task ResizeSingleImageAsync(
            string sourceFile,
            string targetFile,
            double scale,
            CancellationToken cancellationToken)
        {
            using ImageSharpImage image = await ImageSharpImage.LoadAsync(
                sourceFile,
                cancellationToken);

            int newWidth = Math.Max(
                1,
                (int)Math.Round(image.Width * scale));

            int newHeight = Math.Max(
                1,
                (int)Math.Round(image.Height * scale));

            image.Mutate(context =>
            {
                context.AutoOrient();

                context.Resize(new ResizeOptions
                {
                    Size = new ImageSharpSize(newWidth, newHeight),

                    // שומר על יחס התמונה
                    Mode = ResizeMode.Max,

                    // איכות גבוהה בהקטנה
                    Sampler = KnownResamplers.Lanczos3,

                    // מונע עיוותים בצבעים שקופים
                    Compand = true
                });
            });

            Directory.CreateDirectory(
                Path.GetDirectoryName(targetFile)
                ?? throw new InvalidOperationException(
                    $"Invalid target path: {targetFile}"));

            IImageEncoder encoder = GetEncoder(
                Path.GetExtension(targetFile));

            await image.SaveAsync(
                targetFile,
                encoder,
                cancellationToken);
        }

        private static IImageEncoder GetEncoder(string extension)
        {
            return extension.ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => new JpegEncoder
                {
                    Quality = 100
                },

                ".png" => new PngEncoder
                {
                    CompressionLevel =
                        PngCompressionLevel.BestCompression
                },

                ".gif" => new GifEncoder(),

                ".bmp" => new BmpEncoder(),

                ".tif" or ".tiff" => new TiffEncoder(),

                _ => throw new NotSupportedException(
                    $"Unsupported image extension: {extension}")
            };
        }

    }
}
