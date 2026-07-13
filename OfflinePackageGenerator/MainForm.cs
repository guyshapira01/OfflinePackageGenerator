using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OfflinePackageGenerator
{
    internal sealed class MainForm : Form
    {
        private readonly CommandLine _command;
        private readonly Label _status = new Label(); private readonly ProgressBar _progress = new ProgressBar(); private readonly TextBox _addKey = new TextBox(); private readonly Button _publish = new Button();
        public int ExitCode { get; private set; } = 1;
        public MainForm(CommandLine command)
        {
            _command=command; Text="Offline Package Generator"; Width=620; Height=220; StartPosition=FormStartPosition.CenterScreen; Font=new Font("Segoe UI",10);
            var keyLabel=new Label{Text="AddKey / PKEY:",Left=20,Top=25,Width=120}; _addKey.SetBounds(145,20,300,28); _addKey.Text=command.AddKey;
            _publish.Text="הפקת Offline Package"; _publish.SetBounds(455,18,140,32); _publish.Click+=async(s,e)=>await RunAsync();
            _status.SetBounds(20,70,575,30); _status.Text="מוכן"; _progress.SetBounds(20,110,575,25);
            Controls.AddRange(new Control[]{keyLabel,_addKey,_publish,_status,_progress}); Shown+=async(s,e)=>{if(!string.IsNullOrWhiteSpace(_command.AddKey)) await RunAsync();};
        }
        private async Task RunAsync()
        {
            if(string.IsNullOrWhiteSpace(_addKey.Text)){MessageBox.Show("יש להזין AddKey.");return;}
            _publish.Enabled=false;
            try
            {
                using(var log=new FileLogger(_addKey.Text.Trim()))
                {
                    var report = new ErrorReport(_addKey.Text.Trim(), log.LogPath);
                    var cfg=AppConfiguration.Load(_command.IniPath); var pub=new PackagePublisher(cfg,log,report);
                    var progress=new Progress<PublishProgress>(x=>{_progress.Value=Math.Max(0,Math.Min(100,x.Percent));_status.Text=x.Message;});
                    PublishResult result = null;
                    try
                    {
                        result = await pub.PublishAsync(_addKey.Text.Trim(), progress);
                        ExitCode = (result.FailedCatalogs == 0 && !report.HasFatal && report.RowErrorCount == 0) ? 0 : 2; // 0=clean, 2=completed with warnings/failures
                    }
                    catch (Exception exRun)
                    {
                        ExitCode = 1;
                        log.Fatal(exRun.ToString());
                        report.AddFatal(exRun.Message);
                        throw;
                    }
                    finally
                    {
                        report.Complete();
                    }

                    string htmlPath = null;
                    try { htmlPath = HtmlReportWriter.Write(report); }
                    catch (Exception exHtml) { log.Warn("HTML report generation failed: " + exHtml.Message); }

                    string summary = BuildSummary(result, report);
                    MessageBox.Show(summary, "Offline Package", MessageBoxButtons.OK,
                        (result.FailedCatalogs == 0 && report.RowErrorCount == 0) ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

                    if (!string.IsNullOrEmpty(htmlPath) && File.Exists(htmlPath))
                    {
                        try { Process.Start(new ProcessStartInfo(htmlPath) { UseShellExecute = true }); }
                        catch (Exception exOpen) { log.Warn("Could not open HTML report: " + exOpen.Message); }
                    }

                    Process.Start(new ProcessStartInfo("explorer.exe", "\""+result.OutputDirectory+"\"") { UseShellExecute=true });
                    if(_command.AutoClose) Close();
                }
            }
            catch(Exception ex){ExitCode=1;MessageBox.Show(ex.Message,"שגיאה בהפקה",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            finally{_publish.Enabled=true;}
        }

        private static string BuildSummary(PublishResult result, ErrorReport report)
        {
            if (result == null) return "ההפקה נכשלה. ראה את קובץ הלוג.";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine(result.FailedCatalogs == 0 ? "ההפקה הסתיימה בהצלחה." : $"ההפקה הסתיימה עם {result.FailedCatalogs} קטלוגים שנכשלו.");
            sb.AppendLine();
            sb.AppendLine($"תיקייה: {result.OutputDirectory}");
            sb.AppendLine($"קטלוגים: {result.CatalogCount} (נכשלו: {result.FailedCatalogs})");
            sb.AppendLine($"תמונות: בקשות={report.ImagesRequested}, הועתקו={report.ImagesCopied}, חסרות={report.ImagesMissing}, שונו-גודל={report.ImagesResized}, כשלי-Resize={report.ImagesResizeFailed}");
            sb.AppendLine($"שגיאות רשומה: {report.RowErrorCount}");
            if (report.RowErrorCount > 0 || report.ImageFailureCount > 0)
                sb.AppendLine($"דוח שגיאות: {report.CsvPath}");
            sb.AppendLine($"סיכום JSON: {report.JsonPath}");
            return sb.ToString();
        }
    }
}
