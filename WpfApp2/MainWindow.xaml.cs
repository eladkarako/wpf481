using System;
using System.Drawing;      // Icon
using System.Management;
using System.Windows;
using System.Windows.Forms; // WinForms
using System.Windows.Forms.DataVisualization.Charting;


namespace WpfApp2
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private NotifyIcon notifyIcon;
        private Chart chart; 
        private System.Timers.Timer refreshTimer;
        public MainWindow()
        {
            InitializeComponent();
            InitializeIcon();
            try
            {
                InitializeChart();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw;
            }
            
            startRefresh();
        }
        private void InitializeIcon() { 

            var exePath = System.Reflection.Assembly.GetEntryAssembly().Location;
            Icon appIcon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);

            notifyIcon = new NotifyIcon
            {
                Icon = (appIcon == null ? SystemIcons.Application : appIcon),
                Text = "My WPF App",
                Visible = true,
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add(new ToolStripMenuItem("Open", null, (s, ev) => Dispatcher.Invoke(showWindow)));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Exit", null, (s, ev) => Dispatcher.Invoke(exitWindow)));

            notifyIcon.ContextMenuStrip = menu;
            notifyIcon.DoubleClick += (s, ev) => Dispatcher.Invoke(showWindow);
        }

        private void showWindow()
        {
            WindowState = WindowState.Normal;
            Show();
            Activate();
        }

        private void exitWindow()
        {
            if (notifyIcon != null)
            {
                notifyIcon.Dispose();
            }
            Hide();
            Close();
        }
        private void InitializeChart()
        {
            chart = new System.Windows.Forms.DataVisualization.Charting.Chart();
            chart.Dock = System.Windows.Forms.DockStyle.Fill;
            var area = new ChartArea("MainArea"); 
            area.AxisX.MajorGrid.Enabled = false; 
            area.AxisY.Title = "Bytes"; 
            chart.ChartAreas.Add(area);

            //enable high quality rendering of chart.
            chart.AntiAliasing = AntiAliasingStyles.All;
            chart.TextAntiAliasingQuality = TextAntiAliasingQuality.High;
            chart.ChartAreas[0].Area3DStyle.Enable3D = false;

            // Series: Used and Free
            var usedRam = new Series("UsedRam") {ChartType = SeriesChartType.StackedColumn,IsValueShownAsLabel = true,Color = Color.OrangeRed};
            chart.Series.Add(usedRam);
            chart.Series["UsedRam"].Points.AddXY("RAM", 0);
            chart.Series["UsedRam"]["PointWidth"] = "0.6";  // Optional: spacing/width tweaks

            var freeRam = new Series("FreeRam") { ChartType = SeriesChartType.StackedColumn, IsValueShownAsLabel = true, Color = Color.LightGreen };
            chart.Series.Add(freeRam);
            chart.Series["FreeRam"].Points.AddXY("RAM", 0);
            chart.Series["FreeRam"]["PointWidth"] = "0.6";  // Optional: spacing/width tweaks

            formsHost.Child = chart;
        }
        private void startRefresh()
        {
            refreshTimer = new System.Timers.Timer(2000); // update every 2s
            refreshTimer.Elapsed += (s, e) => Dispatcher.Invoke(UpdateRamChart);
            refreshTimer.Start();
            UpdateRamChart();
        }

        private void UpdateRamChart()
        {
            (ulong totalRam, ulong freeRamKb) = QueryRamWmi(); // returns bytes for RAM; adjust below
            ulong freeRamBytes = freeRamKb; // if QueryRamWmi returns bytes; else freeRamKb*1024
            ulong usedRamBytes = totalRam > freeRamBytes ? totalRam - freeRamBytes : 0;
            chart.Series["UsedRam"].Points[0].YValues[0] = (double)usedRamBytes;
            chart.Series["FreeRam"].Points[0].YValues[0] = (double)freeRamBytes;
            // Labels: show absolute + percent of their respective totals
            double ramTotalD = (double)totalRam;
            if (ramTotalD > 0)
            {
                chart.Series["FreeRam"].Points[0].Label = $"Free\n{FormatBytes(freeRamBytes)}\n{(freeRamBytes / ramTotalD * 100):F1}%";
                chart.Series["UsedRam"].Points[0].Label = $"Used\n{FormatBytes(usedRamBytes)}\n{(usedRamBytes / ramTotalD * 100):F1}%";
            }

            chart.ChartAreas[0].AxisY.Minimum = 0;
            chart.ChartAreas[0].AxisY.Maximum = RoundUpNice( (double)totalRam );
            chart.ChartAreas[0].AxisY.Interval = (double)totalRam / 8.0;
        }
        double RoundUpNice(double value)
        {
            double pow = Math.Pow(10, Math.Floor(Math.Log10(value)));
            double[] units = { 1, 2, 5 };
            foreach (var u in units) { var cand = u * pow; if (cand >= value) return cand; }
            return 10 * pow;
        }

        private static (ulong totalBytes, ulong freeBytes) QueryRamWmi()
        {
            try
            {
                var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem");
                foreach (ManagementObject m in searcher.Get())
                {
                    ulong totalKb = Convert.ToUInt64(m["TotalVisibleMemorySize"]);
                    ulong freeKb = Convert.ToUInt64(m["FreePhysicalMemory"]);
                    return (totalKb * 1024UL, freeKb * 1024UL);
                }
            }
            catch
            {
                // fallthrough
            }
            return (0UL, 0UL);
        }


        private static string FormatBytes(ulong bytes)
        {
            const ulong KB = 1024;
            const ulong MB = KB * 1024;
            const ulong GB = MB * 1024;
            if (bytes >= GB) return $"{(bytes / (double)GB):F2} GB";
            if (bytes >= MB) return $"{(bytes / (double)MB):F2} MB";
            if (bytes >= KB) return $"{(bytes / (double)KB):F2} KB";
            return $"{bytes} B";
        }

        protected override void OnClosed(EventArgs e)
        {
            if (refreshTimer != null) { 
                refreshTimer.Stop();
                refreshTimer.Dispose();
            }
            base.OnClosed(e);
        }
    }
}
