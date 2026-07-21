using System.Drawing;
using System.Windows.Forms;

namespace OfflinePackageGenerator
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;
        private Label _status;
        private ProgressBar _progress;
        private ComboBox _addKey;
        private Button _publish;
        private Label _catalogCount;
        private Label _progressPercent;
        private PictureBox _headerIcon;
        private PictureBox _statusIcon;
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _footerStatus;
        private Panel headerPanel;
        private Panel contentPanel;
        private Panel selectionCard;
        private Panel actionCard;
        private Panel progressCard;
        private Label titleLabel;
        private Label subtitleLabel;
        private Label cdLabel;
        private Label catalogLabel;
        private Label actionTitle;
        private Label actionHint;
        private Label progressTitle;
        private Label selectionTitle;
        private Panel buttonHost;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            _status = new Label();
            _progress = new ProgressBar();
            _addKey = new ComboBox();
            _publish = new Button();
            _catalogCount = new Label();
            _progressPercent = new Label();
            _headerIcon = new PictureBox();
            _statusIcon = new PictureBox();
            _statusStrip = new StatusStrip();
            _footerStatus = new ToolStripStatusLabel();
            headerPanel = new Panel();
            contentPanel = new Panel();
            selectionCard = new Panel();
            actionCard = new Panel();
            progressCard = new Panel();
            titleLabel = new Label();
            subtitleLabel = new Label();
            cdLabel = new Label();
            catalogLabel = new Label();
            actionTitle = new Label();
            actionHint = new Label();
            progressTitle = new Label();
            selectionTitle = new Label();
            buttonHost = new Panel();

            SuspendLayout();

            // Form
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(242, 245, 249);
            ClientSize = new Size(900, 540);
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            Name = "MainForm";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Offline Package Generator";

            // Header
            headerPanel.BackColor = Color.FromArgb(24, 55, 105);
            headerPanel.Dock = DockStyle.Top;
            headerPanel.Height = 112;
            headerPanel.Padding = new Padding(28, 20, 28, 18);

            _headerIcon.Dock = DockStyle.Right;
            _headerIcon.Width = 74;
            _headerIcon.SizeMode = PictureBoxSizeMode.CenterImage;
            _headerIcon.Image = IconFactory.CreateHeaderIcon(62);

            titleLabel.Dock = DockStyle.Top;
            titleLabel.Height = 42;
            titleLabel.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            titleLabel.ForeColor = Color.White;
            titleLabel.Text = "הפקת חבילת Offline";
            titleLabel.TextAlign = ContentAlignment.MiddleRight;

            subtitleLabel.Dock = DockStyle.Top;
            subtitleLabel.Height = 30;
            subtitleLabel.Font = new Font("Segoe UI", 10F);
            subtitleLabel.ForeColor = Color.FromArgb(220, 230, 245);
            subtitleLabel.Text = "יצירת קובץ Access, העתקת תמונות והפקת דוחות באופן מרוכז";
            subtitleLabel.TextAlign = ContentAlignment.MiddleRight;

            headerPanel.Controls.Add(subtitleLabel);
            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(_headerIcon);

            // Content
            contentPanel.Dock = DockStyle.Fill;
            contentPanel.Padding = new Padding(24, 20, 24, 18);
            contentPanel.AutoScroll = true;

            // Selection card
            selectionCard.BackColor = Color.White;
            selectionCard.Dock = DockStyle.Top;
            selectionCard.Height = 118;
            selectionCard.Padding = new Padding(22, 16, 22, 16);
            selectionCard.BorderStyle = BorderStyle.FixedSingle;

            selectionTitle.AutoSize = false;
            selectionTitle.Location = new Point(22, 14);
            selectionTitle.Size = new Size(810, 26);
            selectionTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            selectionTitle.ForeColor = Color.FromArgb(32, 45, 64);
            selectionTitle.Text = "בחירת תקליטור";
            selectionTitle.TextAlign = ContentAlignment.MiddleRight;

            cdLabel.Location = new Point(690, 52);
            cdLabel.Size = new Size(142, 30);
            cdLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            cdLabel.ForeColor = Color.FromArgb(62, 73, 89);
            cdLabel.Text = "בחר CD להפקה:";
            cdLabel.TextAlign = ContentAlignment.MiddleRight;

            _addKey.Location = new Point(184, 53);
            _addKey.Size = new Size(500, 30);
            _addKey.DropDownStyle = ComboBoxStyle.DropDownList;
            _addKey.DisplayMember = "Name";
            _addKey.ValueMember = "Key";
            _addKey.RightToLeft = RightToLeft.Yes;
            _addKey.FlatStyle = FlatStyle.System;

            catalogLabel.Location = new Point(690, 85);
            catalogLabel.Size = new Size(142, 22);
            catalogLabel.ForeColor = Color.FromArgb(100, 109, 123);
            catalogLabel.Text = "מספר קטלוגים:";
            catalogLabel.TextAlign = ContentAlignment.MiddleRight;

            _catalogCount.Location = new Point(620, 85);
            _catalogCount.Size = new Size(64, 22);
            _catalogCount.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _catalogCount.ForeColor = Color.FromArgb(20, 103, 181);
            _catalogCount.Text = "-";
            _catalogCount.TextAlign = ContentAlignment.MiddleRight;

            selectionCard.Controls.Add(selectionTitle);
            selectionCard.Controls.Add(cdLabel);
            selectionCard.Controls.Add(_addKey);
            selectionCard.Controls.Add(catalogLabel);
            selectionCard.Controls.Add(_catalogCount);

            // Action card
            actionCard.BackColor = Color.White;
            actionCard.Dock = DockStyle.Top;
            actionCard.Height = 112;
            actionCard.Padding = new Padding(22, 16, 22, 16);
            actionCard.BorderStyle = BorderStyle.FixedSingle;
            actionCard.Margin = new Padding(0, 14, 0, 0);

            actionTitle.Location = new Point(22, 14);
            actionTitle.Size = new Size(810, 26);
            actionTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            actionTitle.ForeColor = Color.FromArgb(32, 45, 64);
            actionTitle.Text = "הפקה";
            actionTitle.TextAlign = ContentAlignment.MiddleRight;

            actionHint.Location = new Point(330, 50);
            actionHint.Size = new Size(502, 42);
            actionHint.ForeColor = Color.FromArgb(94, 104, 118);
            actionHint.Text = "הפעולה תיצור את קובץ ה-Access, תעתיק תמונות ותפיק דוחות סיכום.";
            actionHint.TextAlign = ContentAlignment.MiddleRight;

            buttonHost.Location = new Point(22, 48);
            buttonHost.Size = new Size(286, 48);
            buttonHost.BackColor = Color.Transparent;

            _publish.Dock = DockStyle.Fill;
            _publish.BackColor = Color.FromArgb(21, 105, 183);
            _publish.FlatStyle = FlatStyle.Flat;
            _publish.FlatAppearance.BorderSize = 0;
            _publish.FlatAppearance.MouseOverBackColor = Color.FromArgb(18, 91, 159);
            _publish.FlatAppearance.MouseDownBackColor = Color.FromArgb(14, 76, 136);
            _publish.ForeColor = Color.White;
            _publish.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            _publish.Cursor = Cursors.Hand;
            _publish.Image = IconFactory.CreatePackageIcon(30);
            _publish.ImageAlign = ContentAlignment.MiddleLeft;
            _publish.TextImageRelation = TextImageRelation.ImageBeforeText;
            _publish.Text = "הפקת Offline Package";
            _publish.UseVisualStyleBackColor = false;

            buttonHost.Controls.Add(_publish);
            actionCard.Controls.Add(actionTitle);
            actionCard.Controls.Add(actionHint);
            actionCard.Controls.Add(buttonHost);

            // Progress card
            progressCard.BackColor = Color.White;
            progressCard.Dock = DockStyle.Top;
            progressCard.Height = 130;
            progressCard.Padding = new Padding(22, 16, 22, 16);
            progressCard.BorderStyle = BorderStyle.FixedSingle;

            progressTitle.Location = new Point(22, 14);
            progressTitle.Size = new Size(810, 26);
            progressTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            progressTitle.ForeColor = Color.FromArgb(32, 45, 64);
            progressTitle.Text = "התקדמות ההפקה";
            progressTitle.TextAlign = ContentAlignment.MiddleRight;

            _statusIcon.Location = new Point(794, 49);
            _statusIcon.Size = new Size(38, 38);
            _statusIcon.SizeMode = PictureBoxSizeMode.CenterImage;
            _statusIcon.Image = IconFactory.CreateStatusIcon(30, Color.FromArgb(34, 120, 190), "i");

            _status.Location = new Point(116, 50);
            _status.Size = new Size(670, 32);
            _status.ForeColor = Color.FromArgb(65, 75, 90);
            _status.Text = "מוכן להתחלת ההפקה";
            _status.TextAlign = ContentAlignment.MiddleRight;
            _status.AutoEllipsis = true;

            _progress.Location = new Point(116, 91);
            _progress.Size = new Size(670, 18);
            _progress.Style = ProgressBarStyle.Continuous;

            _progressPercent.Location = new Point(22, 87);
            _progressPercent.Size = new Size(78, 26);
            _progressPercent.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            _progressPercent.ForeColor = Color.FromArgb(21, 105, 183);
            _progressPercent.Text = "0%";
            _progressPercent.TextAlign = ContentAlignment.MiddleCenter;

            progressCard.Controls.Add(progressTitle);
            progressCard.Controls.Add(_statusIcon);
            progressCard.Controls.Add(_status);
            progressCard.Controls.Add(_progress);
            progressCard.Controls.Add(_progressPercent);

            // Spacing panels to keep cards separated while docked
            Panel gap1 = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = BackColor };
            Panel gap2 = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = BackColor };

            contentPanel.Controls.Add(progressCard);
            contentPanel.Controls.Add(gap2);
            contentPanel.Controls.Add(actionCard);
            contentPanel.Controls.Add(gap1);
            contentPanel.Controls.Add(selectionCard);

            // Status strip
            _statusStrip.BackColor = Color.FromArgb(232, 237, 244);
            _statusStrip.Dock = DockStyle.Bottom;
            _statusStrip.SizingGrip = false;
            _footerStatus.Spring = true;
            _footerStatus.Text = "המערכת מוכנה לעבודה";
            _footerStatus.TextAlign = ContentAlignment.MiddleRight;
            _footerStatus.ForeColor = Color.FromArgb(76, 87, 101);
            _statusStrip.Items.Add(_footerStatus);

            Controls.Add(contentPanel);
            Controls.Add(headerPanel);
            Controls.Add(_statusStrip);

            ResumeLayout(false);
            PerformLayout();
        }
    }
}
