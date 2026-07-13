using System;
using System.Collections.Generic;
using System.IO;

namespace OfflinePackageGenerator
{
    internal sealed class IniFile
    {
        private readonly Dictionary<string, Dictionary<string, string>> _data = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        public IniFile(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Linkware.ini was not found.", path);
            string section = string.Empty;
            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                if (line.StartsWith("[") && line.EndsWith("]")) { section = line.Substring(1, line.Length - 2).Trim(); continue; }
                int p = line.IndexOf('='); if (p <= 0) continue;
                if (!_data.TryGetValue(section, out var items)) _data[section] = items = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                items[line.Substring(0, p).Trim()] = line.Substring(p + 1).Trim();
            }
        }
        public string Get(string section, string key, string defaultValue = "")
        {
            return _data.TryGetValue(section, out var items) && items.TryGetValue(key, out var value) ? value : defaultValue;
        }
    }
}
