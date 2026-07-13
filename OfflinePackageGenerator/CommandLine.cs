using System;
using System.Collections.Generic;

namespace OfflinePackageGenerator
{
    internal sealed class CommandLine
    {
        public string AddKey { get; private set; }
        public string IniPath { get; private set; }
        public bool AutoClose { get; private set; }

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
            return new CommandLine
            {
                AddKey = values.ContainsKey("add-key") ? values["add-key"] : string.Empty,
                IniPath = values.ContainsKey("ini") ? values["ini"] : System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Linkware.ini"),
                AutoClose = values.ContainsKey("auto-close")
            };
        }
    }
}
