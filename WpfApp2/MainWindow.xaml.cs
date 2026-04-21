using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

using System.Windows;
using System.Windows.Forms; // WinForms
using System.Drawing;      // Icon

namespace WpfApp2
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private NotifyIcon notifyIcon;
        public MainWindow()
        {
            InitializeComponent();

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

    }
}
