using System;
using System.Windows.Forms;
namespace OfflinePackageGenerator
{
    internal static class Program
    {
        [STAThread] private static void Main(string[] args)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            var form=new MainForm(CommandLine.Parse(args)); Application.Run(form); Environment.ExitCode=form.ExitCode;
        }
    }
}
