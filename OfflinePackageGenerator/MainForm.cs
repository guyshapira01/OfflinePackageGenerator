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
        private readonly Label _status = new Label(); private readonly ProgressBar _progress = new ProgressBar(); private readonly ComboBox _addKey = new ComboBox(); private readonly Button _publish = new Button();
        private readonly Label _catalogCount = new Label();
        private readonly Label _progressPercent = new Label();
        public int ExitCode { get; private set; } = 1;
        public MainForm(CommandLine command)
        {
            _command=command; Text="Offline Package Generator"; Width=620; Height=220; StartPosition=FormStartPosition.CenterScreen; Font=new Font("Segoe UI",10);
            // Right-to-left layout for Hebrew UI
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            var keyLabel=new Label{Text="CD:",Left=20,Top=25,Width=120};
            _addKey.SetBounds(145,20,300,28);
            _addKey.RightToLeft = RightToLeft.Yes;
            _addKey.DropDownStyle=ComboBoxStyle.DropDownList;
            _addKey.DisplayMember="Name";
            _addKey.ValueMember="Key";
            _addKey.SelectedIndexChanged += async (s, e) => await UpdateCatalogCountAsync();
            _publish.Text="הפקת Offline Package"; _publish.SetBounds(455,18,140,32); _publish.Click+=async(s,e)=>await RunAsync();
            _status.SetBounds(20,70,575,30); _status.Text="מוכן"; _progress.SetBounds(20,110,520,25);
            _progressPercent.SetBounds(545,110,50,25); _progressPercent.Text = string.Empty; _progressPercent.TextAlign = ContentAlignment.MiddleCenter; _progressPercent.AutoSize = false;
            _catalogCount.SetBounds(455,55,140,28); _catalogCount.Text = string.Empty;
            Controls.AddRange(new Control[]{keyLabel,_addKey,_publish,_status,_progress,_progressPercent});
            Controls.Add(_catalogCount);
            Shown += async (s, e) =>
            {
                if (_command.AddKeyProvided)
                {
                    // Preselect and run immediately when a specific key was requested from the command line.
                    _addKey.Items.Add(new SqlRepository.CdListItem { Key = _command.AddKey, Name = _command.AddKey });
                    _addKey.SelectedIndex = 0;
                    await UpdateCatalogCountAsync();
                    await RunAsync();
                }
                else
                {
                    await LoadCdListAsync();
                }
            };
        }

        private async Task LoadCdListAsync()
        {
            try
            {
                _status.Text = "טוען רשימת CD...";
                var cfg = AppConfiguration.Load(_command.IniPath);
                var sql = new SqlRepository(cfg.SqlConnectionString);
                var list = await sql.LoadCdListAsync();
                _addKey.Items.Clear();
                foreach (var item in list) _addKey.Items.Add(item);
                if (_addKey.Items.Count > 0) _addKey.SelectedIndex = 0;
                await UpdateCatalogCountAsync();
                _status.Text = $"נטענו {list.Count} רשומות CD.";
            }
            catch (Exception ex)
            {
                _status.Text = "שגיאה בטעינת רשימת CD.";
                MessageBox.Show(ex.Message, "שגיאה", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetSelectedAddKey()
        {
            var selected = _addKey.SelectedItem as SqlRepository.CdListItem;
            return selected?.Key;
        }

        private async Task UpdateCatalogCountAsync()
        {
            try
            {
                var addKey = GetSelectedAddKey();
                if (string.IsNullOrWhiteSpace(addKey))
                {
                    _catalogCount.Text = string.Empty;
                    return;
                }
                var cfg = AppConfiguration.Load(_command.IniPath);
                var sql = new SqlRepository(cfg.SqlConnectionString);
                var count = await sql.GetCatalogCountForCdAsync(addKey);
                _catalogCount.Text = $"{count} קטלוגים ב CD";
            }
            catch (Exception ex)
            {
                _catalogCount.Text = string.Empty;
                // Do not interrupt the user for non-fatal UI update failures.
                Debug.WriteLine("Failed to update catalog count: " + ex.Message);
            }
        }

        private async Task RunAsync()
        {
            var addKey = GetSelectedAddKey();
            if(string.IsNullOrWhiteSpace(addKey)){MessageBox.Show("יש לבחור CD.");return;}
            _publish.Enabled=false;
            try
            {
                using(var log=new FileLogger(addKey))
                {
                    var report = new ErrorReport(addKey, log.LogPath);
                    var cfg=AppConfiguration.Load(_command.IniPath); var pub=new PackagePublisher(cfg,log,report);
                    var progress=new Progress<PublishProgress>(x=>{var p=Math.Max(0,Math.Min(100,x.Percent));_progress.Value=p;_progressPercent.Text=p+"%";_status.Text=x.Message;});
                    PublishResult result = null;
                    try
                    {
                        result = await pub.PublishAsync(addKey, progress);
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
                    // Auto-close only when the user invoked with an --add-key argument and asked for it.
                    if(_command.AutoClose && _command.AddKeyProvided) Close();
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
