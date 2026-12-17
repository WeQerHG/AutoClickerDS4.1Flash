using System;
using System.IO;
using System.Windows.Forms;

namespace AutoClicker.Tests
{
    internal static class ClickTargetMain
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string log = Path.Combine(Path.GetTempPath(), "AutoClickerTest", "clicktarget-events.log");
            Application.Run(new ClickTargetForm(true, log));
        }
    }
}
