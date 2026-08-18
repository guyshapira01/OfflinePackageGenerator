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
        private Label cdSourceLabel;
        private ComboBox _sourceAddKey;
        private CheckBox _fullPublish;
        private Label catalogLabel;
        private Label actionTitle;
        private Label actionHint;
        private Label progressTitle;
        private Label selectionTitle;
        private Panel buttonHost;
        private Panel gap1;
        private Panel gap2;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this._status = new System.Windows.Forms.Label();
            this._progress = new System.Windows.Forms.ProgressBar();
            this._addKey = new System.Windows.Forms.ComboBox();
            this._sourceAddKey = new System.Windows.Forms.ComboBox();
            this._publish = new System.Windows.Forms.Button();
            this._catalogCount = new System.Windows.Forms.Label();
            this._progressPercent = new System.Windows.Forms.Label();
            this._headerIcon = new System.Windows.Forms.PictureBox();
            this._statusIcon = new System.Windows.Forms.PictureBox();
            this._statusStrip = new System.Windows.Forms.StatusStrip();
            this._footerStatus = new System.Windows.Forms.ToolStripStatusLabel();
            this.headerPanel = new System.Windows.Forms.Panel();
            this.subtitleLabel = new System.Windows.Forms.Label();
            this.titleLabel = new System.Windows.Forms.Label();
            this.contentPanel = new System.Windows.Forms.Panel();
            this.progressCard = new System.Windows.Forms.Panel();
            this.progressTitle = new System.Windows.Forms.Label();
            this.gap2 = new System.Windows.Forms.Panel();
            this.actionCard = new System.Windows.Forms.Panel();
            this.actionTitle = new System.Windows.Forms.Label();
            this.actionHint = new System.Windows.Forms.Label();
            this.buttonHost = new System.Windows.Forms.Panel();
            this.gap1 = new System.Windows.Forms.Panel();
            this.selectionCard = new System.Windows.Forms.Panel();
            this.selectionTitle = new System.Windows.Forms.Label();
            this.cdSourceLabel = new System.Windows.Forms.Label();
            this._fullPublish = new System.Windows.Forms.CheckBox();
            this.cdLabel = new System.Windows.Forms.Label();
            this.catalogLabel = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this._headerIcon)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this._statusIcon)).BeginInit();
            this._statusStrip.SuspendLayout();
            this.headerPanel.SuspendLayout();
            this.contentPanel.SuspendLayout();
            this.progressCard.SuspendLayout();
            this.actionCard.SuspendLayout();
            this.buttonHost.SuspendLayout();
            this.selectionCard.SuspendLayout();
            this.SuspendLayout();
            // 
            // _status
            // 
            this._status.AutoEllipsis = true;
            this._status.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(65)))), ((int)(((byte)(75)))), ((int)(((byte)(90)))));
            this._status.Location = new System.Drawing.Point(182, 46);
            this._status.Name = "_status";
            this._status.Size = new System.Drawing.Size(670, 32);
            this._status.TabIndex = 2;
            this._status.Text = "מוכן להתחלת ההפקה";
            this._status.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _progress
            // 
            this._progress.Location = new System.Drawing.Point(224, 97);
            this._progress.Name = "_progress";
            this._progress.Size = new System.Drawing.Size(670, 18);
            this._progress.Style = System.Windows.Forms.ProgressBarStyle.Continuous;
            this._progress.TabIndex = 3;
            // 
            // _addKey
            // 
            this._addKey.DisplayMember = "Name";
            this._addKey.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._addKey.FlatStyle = System.Windows.Forms.FlatStyle.System;
            this._addKey.Location = new System.Drawing.Point(22, 86);
            this._addKey.Name = "_addKey";
            this._addKey.RightToLeft = System.Windows.Forms.RightToLeft.Yes;
            this._addKey.Size = new System.Drawing.Size(750, 31);
            this._addKey.TabIndex = 2;
            this._addKey.ValueMember = "Key";
            // 
            // _sourceAddKey
            // 
            this._sourceAddKey.DisplayMember = "Name";
            this._sourceAddKey.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this._sourceAddKey.Enabled = false;
            this._sourceAddKey.FlatStyle = System.Windows.Forms.FlatStyle.System;
            this._sourceAddKey.Location = new System.Drawing.Point(22, 50);
            this._sourceAddKey.Name = "_sourceAddKey";
            this._sourceAddKey.RightToLeft = System.Windows.Forms.RightToLeft.Yes;
            this._sourceAddKey.Size = new System.Drawing.Size(750, 31);
            this._sourceAddKey.TabIndex = 3;
            this._sourceAddKey.ValueMember = "Key";
            // 
            // _publish
            // 
            this._publish.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(21)))), ((int)(((byte)(105)))), ((int)(((byte)(183)))));
            this._publish.Cursor = System.Windows.Forms.Cursors.Hand;
            this._publish.Dock = System.Windows.Forms.DockStyle.Fill;
            this._publish.FlatAppearance.BorderSize = 0;
            this._publish.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(76)))), ((int)(((byte)(136)))));
            this._publish.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(18)))), ((int)(((byte)(91)))), ((int)(((byte)(159)))));
            this._publish.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._publish.Font = new System.Drawing.Font("Segoe UI", 10.5F, System.Drawing.FontStyle.Bold);
            this._publish.ForeColor = System.Drawing.Color.White;
            this._publish.Image = ((System.Drawing.Image)(resources.GetObject("_publish.Image")));
            this._publish.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this._publish.Location = new System.Drawing.Point(0, 0);
            this._publish.Name = "_publish";
            this._publish.Size = new System.Drawing.Size(286, 48);
            this._publish.TabIndex = 0;
            this._publish.Text = "הפקת Offline Package";
            this._publish.TextImageRelation = System.Windows.Forms.TextImageRelation.TextBeforeImage;
            this._publish.UseVisualStyleBackColor = false;
            // 
            // _catalogCount
            // 
            this._catalogCount.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._catalogCount.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this._catalogCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(103)))), ((int)(((byte)(181)))));
            this._catalogCount.Location = new System.Drawing.Point(398, 21);
            this._catalogCount.Name = "_catalogCount";
            this._catalogCount.Size = new System.Drawing.Size(53, 22);
            this._catalogCount.TabIndex = 4;
            this._catalogCount.Text = "-";
            this._catalogCount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _progressPercent
            // 
            this._progressPercent.Font = new System.Drawing.Font("Segoe UI", 10F, System.Drawing.FontStyle.Bold);
            this._progressPercent.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(21)))), ((int)(((byte)(105)))), ((int)(((byte)(183)))));
            this._progressPercent.Location = new System.Drawing.Point(140, 89);
            this._progressPercent.Name = "_progressPercent";
            this._progressPercent.Size = new System.Drawing.Size(78, 26);
            this._progressPercent.TabIndex = 4;
            this._progressPercent.Text = "0%";
            this._progressPercent.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _headerIcon
            // 
            this._headerIcon.Dock = System.Windows.Forms.DockStyle.Left;
            this._headerIcon.Image = ((System.Drawing.Image)(resources.GetObject("_headerIcon.Image")));
            this._headerIcon.Location = new System.Drawing.Point(28, 20);
            this._headerIcon.Name = "_headerIcon";
            this._headerIcon.Size = new System.Drawing.Size(74, 74);
            this._headerIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.CenterImage;
            this._headerIcon.TabIndex = 2;
            this._headerIcon.TabStop = false;
            // 
            // _statusIcon
            // 
            this._statusIcon.Image = ((System.Drawing.Image)(resources.GetObject("_statusIcon.Image")));
            this._statusIcon.Location = new System.Drawing.Point(856, 46);
            this._statusIcon.Name = "_statusIcon";
            this._statusIcon.Size = new System.Drawing.Size(38, 38);
            this._statusIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this._statusIcon.TabIndex = 1;
            this._statusIcon.TabStop = false;
            // 
            // _statusStrip
            // 
            this._statusStrip.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(244)))));
            this._statusStrip.ImageScalingSize = new System.Drawing.Size(20, 20);
            this._statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this._footerStatus});
            this._statusStrip.Location = new System.Drawing.Point(0, 545);
            this._statusStrip.Name = "_statusStrip";
            this._statusStrip.Size = new System.Drawing.Size(953, 26);
            this._statusStrip.SizingGrip = false;
            this._statusStrip.TabIndex = 2;
            // 
            // _footerStatus
            // 
            this._footerStatus.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(76)))), ((int)(((byte)(87)))), ((int)(((byte)(101)))));
            this._footerStatus.Name = "_footerStatus";
            this._footerStatus.Size = new System.Drawing.Size(938, 20);
            this._footerStatus.Spring = true;
            this._footerStatus.Text = "המערכת מוכנה לעבודה";
            this._footerStatus.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // headerPanel
            // 
            this.headerPanel.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(55)))), ((int)(((byte)(105)))));
            this.headerPanel.Controls.Add(this.subtitleLabel);
            this.headerPanel.Controls.Add(this.titleLabel);
            this.headerPanel.Controls.Add(this._headerIcon);
            this.headerPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.headerPanel.Location = new System.Drawing.Point(0, 0);
            this.headerPanel.Name = "headerPanel";
            this.headerPanel.Padding = new System.Windows.Forms.Padding(28, 20, 28, 18);
            this.headerPanel.Size = new System.Drawing.Size(953, 112);
            this.headerPanel.TabIndex = 1;
            // 
            // subtitleLabel
            // 
            this.subtitleLabel.Dock = System.Windows.Forms.DockStyle.Top;
            this.subtitleLabel.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.subtitleLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(220)))), ((int)(((byte)(230)))), ((int)(((byte)(245)))));
            this.subtitleLabel.Location = new System.Drawing.Point(102, 62);
            this.subtitleLabel.Name = "subtitleLabel";
            this.subtitleLabel.Size = new System.Drawing.Size(823, 30);
            this.subtitleLabel.TabIndex = 0;
            this.subtitleLabel.Text = "יצירת קובץ Access, העתקת תמונות והפקת דוחות באופן מרוכז";
            this.subtitleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // titleLabel
            // 
            this.titleLabel.Dock = System.Windows.Forms.DockStyle.Top;
            this.titleLabel.Font = new System.Drawing.Font("Segoe UI", 18F, System.Drawing.FontStyle.Bold);
            this.titleLabel.ForeColor = System.Drawing.Color.White;
            this.titleLabel.Location = new System.Drawing.Point(102, 20);
            this.titleLabel.Name = "titleLabel";
            this.titleLabel.Size = new System.Drawing.Size(823, 42);
            this.titleLabel.TabIndex = 1;
            this.titleLabel.Text = "הפקת חבילת Offline";
            this.titleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // contentPanel
            // 
            this.contentPanel.AutoScroll = true;
            this.contentPanel.Controls.Add(this.progressCard);
            this.contentPanel.Controls.Add(this.gap2);
            this.contentPanel.Controls.Add(this.actionCard);
            this.contentPanel.Controls.Add(this.gap1);
            this.contentPanel.Controls.Add(this.selectionCard);
            this.contentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.contentPanel.Location = new System.Drawing.Point(0, 112);
            this.contentPanel.Name = "contentPanel";
            this.contentPanel.Padding = new System.Windows.Forms.Padding(24, 20, 24, 18);
            this.contentPanel.Size = new System.Drawing.Size(953, 433);
            this.contentPanel.TabIndex = 0;
            // 
            // progressCard
            // 
            this.progressCard.BackColor = System.Drawing.Color.White;
            this.progressCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.progressCard.Controls.Add(this.progressTitle);
            this.progressCard.Controls.Add(this._statusIcon);
            this.progressCard.Controls.Add(this._status);
            this.progressCard.Controls.Add(this._progress);
            this.progressCard.Controls.Add(this._progressPercent);
            this.progressCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.progressCard.Location = new System.Drawing.Point(24, 278);
            this.progressCard.Name = "progressCard";
            this.progressCard.Padding = new System.Windows.Forms.Padding(22, 16, 22, 16);
            this.progressCard.Size = new System.Drawing.Size(905, 130);
            this.progressCard.TabIndex = 0;
            // 
            // progressTitle
            // 
            this.progressTitle.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.progressTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(45)))), ((int)(((byte)(64)))));
            this.progressTitle.Location = new System.Drawing.Point(84, 11);
            this.progressTitle.Name = "progressTitle";
            this.progressTitle.Size = new System.Drawing.Size(810, 26);
            this.progressTitle.TabIndex = 0;
            this.progressTitle.Text = "התקדמות ההפקה";
            this.progressTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // gap2
            // 
            this.gap2.BackColor = this.BackColor;
            this.gap2.Dock = System.Windows.Forms.DockStyle.Top;
            this.gap2.Location = new System.Drawing.Point(24, 264);
            this.gap2.Name = "gap2";
            this.gap2.Size = new System.Drawing.Size(905, 14);
            this.gap2.TabIndex = 1;
            // 
            // actionCard
            // 
            this.actionCard.BackColor = System.Drawing.Color.White;
            this.actionCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.actionCard.Controls.Add(this.actionTitle);
            this.actionCard.Controls.Add(this.actionHint);
            this.actionCard.Controls.Add(this.buttonHost);
            this.actionCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.actionCard.Location = new System.Drawing.Point(24, 152);
            this.actionCard.Margin = new System.Windows.Forms.Padding(0, 14, 0, 0);
            this.actionCard.Name = "actionCard";
            this.actionCard.Padding = new System.Windows.Forms.Padding(22, 16, 22, 16);
            this.actionCard.Size = new System.Drawing.Size(905, 112);
            this.actionCard.TabIndex = 2;
            // 
            // actionTitle
            // 
            this.actionTitle.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.actionTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(45)))), ((int)(((byte)(64)))));
            this.actionTitle.Location = new System.Drawing.Point(88, 16);
            this.actionTitle.Name = "actionTitle";
            this.actionTitle.Size = new System.Drawing.Size(810, 26);
            this.actionTitle.TabIndex = 0;
            this.actionTitle.Text = "הפקה";
            this.actionTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // actionHint
            // 
            this.actionHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(104)))), ((int)(((byte)(118)))));
            this.actionHint.Location = new System.Drawing.Point(396, 48);
            this.actionHint.Name = "actionHint";
            this.actionHint.Size = new System.Drawing.Size(502, 42);
            this.actionHint.TabIndex = 1;
            this.actionHint.Text = "הפעולה תיצור את קובץ ה-Access, תעתיק תמונות ותפיק דוחות סיכום.";
            this.actionHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // buttonHost
            // 
            this.buttonHost.BackColor = System.Drawing.Color.Transparent;
            this.buttonHost.Controls.Add(this._publish);
            this.buttonHost.Location = new System.Drawing.Point(22, 48);
            this.buttonHost.Name = "buttonHost";
            this.buttonHost.Size = new System.Drawing.Size(286, 48);
            this.buttonHost.TabIndex = 2;
            // 
            // gap1
            // 
            this.gap1.BackColor = this.BackColor;
            this.gap1.Dock = System.Windows.Forms.DockStyle.Top;
            this.gap1.Location = new System.Drawing.Point(24, 138);
            this.gap1.Name = "gap1";
            this.gap1.Size = new System.Drawing.Size(905, 14);
            this.gap1.TabIndex = 3;
            // 
            // selectionCard
            // 
            this.selectionCard.BackColor = System.Drawing.Color.White;
            this.selectionCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.selectionCard.Controls.Add(this.selectionTitle);
            this.selectionCard.Controls.Add(this.cdSourceLabel);
            this.selectionCard.Controls.Add(this._sourceAddKey);
            this.selectionCard.Controls.Add(this._fullPublish);
            this.selectionCard.Controls.Add(this.cdLabel);
            this.selectionCard.Controls.Add(this._addKey);
            this.selectionCard.Controls.Add(this.catalogLabel);
            this.selectionCard.Controls.Add(this._catalogCount);
            this.selectionCard.Dock = System.Windows.Forms.DockStyle.Top;
            this.selectionCard.Location = new System.Drawing.Point(24, 20);
            this.selectionCard.Name = "selectionCard";
            this.selectionCard.Padding = new System.Windows.Forms.Padding(22, 16, 22, 16);
            this.selectionCard.Size = new System.Drawing.Size(905, 118);
            this.selectionCard.TabIndex = 4;
            // 
            // selectionTitle
            // 
            this.selectionTitle.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold);
            this.selectionTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(45)))), ((int)(((byte)(64)))));
            this.selectionTitle.Location = new System.Drawing.Point(711, 16);
            this.selectionTitle.Name = "selectionTitle";
            this.selectionTitle.Size = new System.Drawing.Size(183, 26);
            this.selectionTitle.TabIndex = 0;
            this.selectionTitle.Text = "בחירת תקליטור";
            this.selectionTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // cdSourceLabel
            // 
            this.cdSourceLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.cdSourceLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(62)))), ((int)(((byte)(73)))), ((int)(((byte)(89)))));
            this.cdSourceLabel.Location = new System.Drawing.Point(790, 50);
            this.cdSourceLabel.Name = "cdSourceLabel";
            this.cdSourceLabel.Size = new System.Drawing.Size(111, 30);
            this.cdSourceLabel.TabIndex = 5;
            this.cdSourceLabel.Text = "בחר CD מקור (אופציונלי):";
            this.cdSourceLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _fullPublish
            // 
            this._fullPublish.AutoSize = true;
            this._fullPublish.Checked = true;
            this._fullPublish.CheckState = System.Windows.Forms.CheckState.Checked;
            this._fullPublish.Location = new System.Drawing.Point(581, 21);
            this._fullPublish.Name = "_fullPublish";
            this._fullPublish.Size = new System.Drawing.Size(126, 27);
            this._fullPublish.TabIndex = 6;
            this._fullPublish.Text = "הפקה מלאה";
            this._fullPublish.UseVisualStyleBackColor = true;
            // 
            // cdLabel
            // 
            this.cdLabel.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Bold);
            this.cdLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(62)))), ((int)(((byte)(73)))), ((int)(((byte)(89)))));
            this.cdLabel.Location = new System.Drawing.Point(772, 80);
            this.cdLabel.Name = "cdLabel";
            this.cdLabel.Size = new System.Drawing.Size(129, 30);
            this.cdLabel.TabIndex = 1;
            this.cdLabel.Text = "בחר CD להפקה:";
            this.cdLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // catalogLabel
            // 
            this.catalogLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(109)))), ((int)(((byte)(123)))));
            this.catalogLabel.Location = new System.Drawing.Point(466, 19);
            this.catalogLabel.Name = "catalogLabel";
            this.catalogLabel.Size = new System.Drawing.Size(107, 22);
            this.catalogLabel.TabIndex = 3;
            this.catalogLabel.Text = "מס קטלוגים:";
            this.catalogLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 23F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(245)))), ((int)(((byte)(249)))));
            this.ClientSize = new System.Drawing.Size(953, 571);
            this.Controls.Add(this.contentPanel);
            this.Controls.Add(this.headerPanel);
            this.Controls.Add(this._statusStrip);
            this.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.RightToLeft = System.Windows.Forms.RightToLeft.Yes;
            this.RightToLeftLayout = true;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Offline Package Generator";
            ((System.ComponentModel.ISupportInitialize)(this._headerIcon)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this._statusIcon)).EndInit();
            this._statusStrip.ResumeLayout(false);
            this._statusStrip.PerformLayout();
            this.headerPanel.ResumeLayout(false);
            this.contentPanel.ResumeLayout(false);
            this.progressCard.ResumeLayout(false);
            this.actionCard.ResumeLayout(false);
            this.buttonHost.ResumeLayout(false);
            this.selectionCard.ResumeLayout(false);
            this.selectionCard.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}
