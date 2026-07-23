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
            ApplyRuntimeVisuals();

            // Load source CD list into second combo box when available
            _sourceAddKey.SelectedIndexChanged += async (s, e) => await UpdateSourceCatalogCountAsync().ConfigureAwait(true);
            // Toggle source combo enabled when full publish checkbox changes
            _fullPublish.CheckedChanged += (s, e) =>
            {
                _sourceAddKey.Enabled = !_fullPublish.Checked;
                // also disable the label so UI clearly indicates it's inactive
                try { cdSourceLabel.Enabled = !_fullPublish.Checked; } catch { }
            };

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
                    // copy items also into source combo so user can pick a source CD
                    _sourceAddKey.Items.Clear();
                    foreach (var it in _addKey.Items) _sourceAddKey.Items.Add(it);
                    if (_sourceAddKey.Items.Count > 0) _sourceAddKey.SelectedIndex = 0;
                    // by default full publish checked
                    _fullPublish.Checked = true;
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
                // SetStatus($"נטענו {list.Count} תקליטורים שזמינים להפקה", StatusIconKind.Success);
                SetStatus($"", StatusIconKind.Info);
                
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

        private string GetSelectedSourceAddKey()
        {
            var selected = _sourceAddKey.SelectedItem as SqlRepository.CdListItem;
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

        private async Task UpdateSourceCatalogCountAsync()
        {
            try
            {
                var addKey = GetSelectedSourceAddKey();
                // no UI element currently shows source count; harmless no-op
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Failed to update source catalog count: " + ex.Message);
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

            var fullPublish = _fullPublish.Checked;

            _publish.Enabled = false;
            _publish.Text = "מפיק חבילה...";
            _publish.Image = IconFactory.CreateStatusIcon(28, Color.FromArgb(255, 255, 255), "…");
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
                        var sourceKey = GetSelectedSourceAddKey();
                        if (fullPublish)
                            result = await pub.PublishAsync(addKey, progress, null).ConfigureAwait(true);
                        else
                            result = await pub.PublishAsync(addKey, progress, sourceKey).ConfigureAwait(true);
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
               // MessageBox.Show(ex.Message, "שגיאה בהפקה", MessageBoxButtons.OK, MessageBoxIcon.Error);
                MessageBox.Show(
                    ex.Message,
                    "שגיאה בהפקה",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information,
                    MessageBoxDefaultButton.Button1,
                    MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading);
            }
            finally
            {
                _publish.Enabled = true;
                _publish.Text = "הפקת Offline Package";
                _publish.Image = IconFactory.CreatePackageIcon(30);
            }
        }

        private void SetStatus(string message, StatusIconKind kind)
        {
            _status.Text = message;
            _footerStatus.Text = message;
            //_statusIcon.Image = GetStatusIcon(kind);
        }

        private void SetProgress(int percent, string message, StatusIconKind kind)
        {
            _progress.Value = percent;
            _progressPercent.Text = percent + "%";
            SetStatus(message, kind);
        }

        private static Bitmap GetStatusIcon(StatusIconKind kind)
        {
            switch (kind)
            {
                case StatusIconKind.Warning:
                    return IconFactory.CreateStatusIcon(30, Color.FromArgb(229, 151, 32), "!");
                case StatusIconKind.Error:
                    return IconFactory.CreateStatusIcon(30, Color.FromArgb(206, 62, 62), "×");
                case StatusIconKind.Success:
                    return IconFactory.CreateStatusIcon(30, Color.FromArgb(48, 157, 92), "✓");
                default:
                    return IconFactory.CreateStatusIcon(30, Color.FromArgb(34, 120, 190), "i");
            }
        }


        private void ApplyRuntimeVisuals()
        {
            _publish.MouseEnter += (s, e) =>
            {
                if (_publish.Enabled) _publish.BackColor = Color.FromArgb(18, 91, 159);
            };
            _publish.MouseLeave += (s, e) =>
            {
                if (_publish.Enabled) _publish.BackColor = Color.FromArgb(21, 105, 183);
            };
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
