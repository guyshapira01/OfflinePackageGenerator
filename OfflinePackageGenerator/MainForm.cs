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
                    var cfg=AppConfiguration.Load(_command.IniPath); var pub=new PackagePublisher(cfg,log);
                    var progress=new Progress<PublishProgress>(x=>{_progress.Value=Math.Max(0,Math.Min(100,x.Percent));_status.Text=x.Message;});
                    var result=await pub.PublishAsync(_addKey.Text.Trim(),progress); ExitCode=0;
                    MessageBox.Show($"ההפקה הסתיימה בהצלחה.\r\n\r\nהתיקייה: {result.OutputDirectory}","Offline Package",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    Process.Start(new ProcessStartInfo("explorer.exe", "\""+result.OutputDirectory+"\"") { UseShellExecute=true });
                    if(_command.AutoClose) Close();
                }
            }
            catch(Exception ex){ExitCode=1;MessageBox.Show(ex.Message,"שגיאה בהפקה",MessageBoxButtons.OK,MessageBoxIcon.Error);}
            finally{_publish.Enabled=true;}
        }
    }
}
