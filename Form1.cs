using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ApiCaller
{
    public partial class Form1: Form
    {
        private LogMonitor logMonitor;
        private string path = @"C:\Users\miyuj\Desktop\logput\tes\catalina.log";

        public Form1()
        {
            InitializeComponent();

            logMonitor = new LogMonitor(path);

            logMonitor.AddTarget("開始", line =>
            {
                BeginInvoke(new Action(() =>
                {
                    labelStatus.Text = "start";
                }));
            });

            logMonitor.AddTarget("終了", line =>
            {
                BeginInvoke(new Action(() =>
                {
                    labelStatus.Text = "end";
                }));
            });

            logMonitor.AddTarget("異常", line =>
            {
                BeginInvoke(new Action(() =>
                {
                    MessageBox.Show("異常を検知しました。");
                }));
            });

            logMonitor.Start();
        }

        protected override void OnFormClosing(System.Windows.Forms.FormClosingEventArgs e)
        {
            logMonitor.Dispose();
            base.OnFormClosing(e);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string text = "【開始】";

            File.AppendAllText(path, text + Environment.NewLine, Encoding.UTF8);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string text = "【終了】";

            File.AppendAllText(path, text + Environment.NewLine, Encoding.UTF8);
        }
    }
}
