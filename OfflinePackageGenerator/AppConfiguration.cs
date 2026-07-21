using System;
using System.IO;

namespace OfflinePackageGenerator
{
    internal sealed class AppConfiguration
    {
        public string IniPath { get; private set; }
        public string SqlConnectionString { get; private set; }
        public string CdPath { get; private set; }
        public string RootDirectory { get; private set; }
        public string EmptyMdbPath { get; private set; }
        public string ResizerPath { get; private set; }
        public string PictureSourcePath { get; private set; }
        public string TextImagesSourcePath { get; private set; }
        public string AccessProvider { get; private set; }
        public double Scale { get; private set; }

        public static AppConfiguration Load(string iniPath)
        {
            iniPath = Path.GetFullPath(iniPath);
            var ini = new IniFile(iniPath);
            string root = ini.Get("CD", "ROOTPATH", Path.GetDirectoryName(iniPath));
            string empty = ini.Get("CD", "OFFLINE_MDB", "EmptyExport.mdb");
            string resizer = ini.Get("CD", "ExternalResizer", ini.Get("CD", "RESIZERPATH", "LWResizePics.exe"));
            string pics = ini.Get("CD", "PictureSourcePath", Path.Combine(root, "Catalog"));
            string texts = ini.Get("CD", "TextImagesSourcePath", Path.Combine(root, "images", "catalog"));
            string scaleStr = ini.Get("CD", "SCALE", "0.3");
            double scale = double.TryParse(scaleStr, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedScale) ? parsedScale : 0.3;
            var c = new AppConfiguration
            {
                IniPath = iniPath,
                SqlConnectionString = ini.Get("DATABASE", "SQLSERVER_CS"),
                CdPath = ini.Get("CD", "CDPATH"),
                RootDirectory = root,
                EmptyMdbPath = MakeAbsolute(root, empty),
                ResizerPath = MakeAbsolute(root, resizer),
                PictureSourcePath = MakeAbsolute(root, pics),
                TextImagesSourcePath = MakeAbsolute(root, texts),
                AccessProvider = ini.Get("CD", "AccessProvider", "Microsoft.ACE.OLEDB.12.0"),
                Scale = scale
            };
            if (string.IsNullOrWhiteSpace(c.SqlConnectionString)) throw new InvalidOperationException("[DATABASE] SQLSERVER_CS is missing in Linkware.ini.");
            if (string.IsNullOrWhiteSpace(c.CdPath)) throw new InvalidOperationException("[CD] CDPATH is missing in Linkware.ini.");
            return c;
        }
        private static string MakeAbsolute(string root, string value) => Path.IsPathRooted(value) ? value : Path.Combine(root, value);
    }
}
