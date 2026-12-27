using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Claude Usage Bar")]
[assembly: AssemblyProduct("Claude Usage Bar")]
[assembly: AssemblyDescription("Claude subscription limits, right above the taskbar")]
[assembly: AssemblyCopyright("Copyright © 2026 andreimironstv. MIT License.")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace ClaudeUsageBar
{
    static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--open-at-login")
            {
                Settings.StartWithWindows = true;
                return 0;
            }

            bool isFirst;
            using (new Mutex(true, @"Local\ClaudeUsageBar", out isFirst))
            {
                if (!isFirst) return 0;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new BarWindow());
            }
            return 0;
        }
    }
}
