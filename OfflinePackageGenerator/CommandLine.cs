using System;
using System.Collections.Generic;
using System.Configuration;

namespace OfflinePackageGenerator
{
    internal sealed class CommandLine
    {
        public string AddKey { get; private set; }
        public string IniPath { get; private set; }
        public bool AutoClose { get; private set; }
        public bool AddKeyProvided { get; private set; }

        public static CommandLine Parse(string[] args)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < args.Length; i++)
            {
                if (!args[i].StartsWith("--")) continue;
                var key = args[i].Substring(2);
                var value = (i + 1 < args.Length && !args[i + 1].StartsWith("--")) ? args[++i] : "true";
                values[key] = value;
            }

            string iniPath = values.ContainsKey("ini") ? values["ini"] : null;
            if (string.IsNullOrWhiteSpace(iniPath))
                iniPath = ConfigurationManager.AppSettings["IniPath"];
            if (string.IsNullOrWhiteSpace(iniPath))
                iniPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Linkware.ini");

            bool hasAddKey = values.ContainsKey("add-key") && !string.IsNullOrWhiteSpace(values["add-key"]);
            return new CommandLine
            {
                AddKey = hasAddKey ? values["add-key"] : string.Empty,
                AddKeyProvided = hasAddKey,
                IniPath = iniPath,
                AutoClose = values.ContainsKey("auto-close")
            };
        }
    }
}
