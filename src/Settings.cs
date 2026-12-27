using System;
using System.IO;
using System.Reflection;
using Microsoft.Win32;

namespace ClaudeUsageBar
{
    /// <summary>Settings: reserved space in a file next to the exe, automatic startup in the registry.</summary>
    static class Settings
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunName = "ClaudeUsageBar";
        const string ReserveOff = "reserve-space=no";
        const string ReserveOn = "reserve-space=yes";

        static readonly string ExePath = Assembly.GetExecutingAssembly().Location;
        static readonly string FilePath = Path.ChangeExtension(ExePath, ".ini");

        public static bool ReserveSpace
        {
            get
            {
                try { return !File.Exists(FilePath) || File.ReadAllText(FilePath).IndexOf(ReserveOff, StringComparison.OrdinalIgnoreCase) < 0; }
                catch (IOException) { return true; }
                catch (UnauthorizedAccessException) { return true; }
            }
            set { File.WriteAllText(FilePath, (value ? ReserveOn : ReserveOff) + Environment.NewLine); }
        }

        public static bool StartWithWindows
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    string command = key == null ? null : key.GetValue(RunName) as string;
                    return string.Equals(command, Command, StringComparison.OrdinalIgnoreCase);
                }
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(RunName, Command);
                    else key.DeleteValue(RunName, false);
                }
            }
        }

        static string Command
        {
            get { return "\"" + ExePath + "\""; }
        }
    }
}
