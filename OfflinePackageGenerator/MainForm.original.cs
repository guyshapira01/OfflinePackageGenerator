using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace OfflinePackageGenerator
{
    internal sealed partial class MainForm : Form
    {
        private enum StatusIconKind
        {
            Info,
            Warning,
            Error,
            Success
        }

        private readonly CommandLine _command;

        public int ExitCode { get; private set; } = 1;

        public MainForm(CommandLine command)
        {
            _command = command;
            InitializeComponent();

            AcceptButton = _publish;
            _addKey.SelectedIndexChanged += async (s, e) => await UpdateCatalogCountAsync().ConfigureAwait(true);
            _publish.Click += async (s, e) => await RunAsync().ConfigureAwait(true);

            Shown += async (s, e) =>
            {
                if (_command.AddKeyProvided)
                {
                    _addKey.Items.Add(new SqlRepository.CdListItem { Key = _command.AddKey, Name = _command.AddKey });
                    _addKey.SelectedIndex = 0;
                    await UpdateCatalogCountAsync().ConfigureAwait(true);
                    await RunAsync().ConfigureAwait(true);
                }
                else
                {
                    await LoadCdListAsync().ConfigureAwait(true);
                }
            };
        }

        private async Task LoadCdListAsync()
        {
            try
            {
                SetStatus("טוען רשימת CD...", StatusIconKind.Info);
                var cfg = AppConfiguration.Load(_command.IniPath);
                var sql = new SqlRepository(cfg.SqlConnectionString);
                var list = await sql.LoadCdListAsync().ConfigureAwait(true);

                _addKey.Items.Clear();
                foreach (var item in list)
                {
                    _addKey.Items.Add(item);
                }

                if (_addKey.Items.Count > 0)
                {
                    _addKey.SelectedIndex = 0;
                }

                await UpdateCatalogCountAsync().ConfigureAwait(true);
                SetStatus($"נטענו {list.Count} רשומות CD.", StatusIconKind.Success);
                _footerStatus.Text = "הרשימה נטענה בהצלחה";
            }
            catch (Exception ex)
            {
                SetStatus("שגיאה בטעינת רשימת CD.", StatusIconKind.Error);
                _footerStatus.Text = "שגיאה בטעינת הנתונים";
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
                    _catalogCount.Text = "-";
                    return;
                }

                var cfg = AppConfiguration.Load(_command.IniPath);
                var sql = new SqlRepository(cfg.SqlConnectionString);
                var count = await sql.GetCatalogCountForCdAsync(addKey).ConfigureAwait(true);
                _catalogCount.Text = count.ToString();
            }
            catch (Exception ex)
            {
                _catalogCount.Text = "-";
                Debug.WriteLine("Failed to update catalog count: " + ex.Message);
            }
        }

        private async Task RunAsync()
        {
            var addKey = GetSelectedAddKey();
            if (string.IsNullOrWhiteSpace(addKey))
            {
                MessageBox.Show("יש לבחור CD.", "שגיאה", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _publish.Enabled = false;
            SetProgress(0, "מתחיל הפקה...", StatusIconKind.Info);

            try
            {
                using (var log = new FileLogger(addKey))
                {
                    var report = new ErrorReport(addKey, log.LogPath);
                    var cfg = AppConfiguration.Load(_command.IniPath);
                    var pub = new PackagePublisher(cfg, log, report);
                    var progress = new Progress<PublishProgress>(x =>
                    {
                        var p = Math.Max(0, Math.Min(100, x.Percent));
                        SetProgress(p, x.Message, StatusIconKind.Info);
                    });

                    PublishResult result = null;
                    try
                    {
                        result = await pub.PublishAsync(addKey, progress).ConfigureAwait(true);
                        ExitCode = (result.FailedCatalogs == 0 && !report.HasFatal && report.RowErrorCount == 0) ? 0 : 2;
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

                    if (result != null && !string.IsNullOrWhiteSpace(result.OutputDirectory))
                    {
                        Process.Start(new ProcessStartInfo("explorer.exe", "\"" + result.OutputDirectory + "\"") { UseShellExecute = true });
                    }

                    if (_command.AutoClose && _command.AddKeyProvided)
                    {
                        Close();
                    }
                }
            }
            catch (Exception ex)
            {
                ExitCode = 1;
                SetStatus("שגיאה בהפקה.", StatusIconKind.Error);
                MessageBox.Show(ex.Message, "שגיאה בהפקה", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _publish.Enabled = true;
            }
        }

        private void SetStatus(string message, StatusIconKind kind)
        {
            _status.Text = message;
            _footerStatus.Text = message;
            _statusIcon.Image = GetStatusIcon(kind).ToBitmap();
        }

        private void SetProgress(int percent, string message, StatusIconKind kind)
        {
            _progress.Value = percent;
            _progressPercent.Text = percent + "%";
            SetStatus(message, kind);
        }

        private static Icon GetStatusIcon(StatusIconKind kind)
        {
            switch (kind)
            {
                case StatusIconKind.Warning:
                    return SystemIcons.Warning;
                case StatusIconKind.Error:
                    return SystemIcons.Error;
                case StatusIconKind.Success:
                    return SystemIcons.Application;
                default:
                    return SystemIcons.Information;
            }
        }

        private static string BuildSummary(PublishResult result, ErrorReport report)
        {
            if (result == null) return "ההפקה נכשלה. ראה את קובץ הלוג.";

            var sb = new StringBuilder();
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
