using System;
using System.IO;
using System.Threading;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Metamorf is a theme manager for Windows. Its macOS theme replaces the taskbar with a dock: a glass plate that floats
    /// above the edge of the screen. While the dock is there, the bar turns into a smaller plate of the same glass.
    /// </summary>
    public static class Metamorf
    {
        const string ReadyEvent = @"Local\Metamorf.Bar.Ready";

        /// <summary>The dock sets this event once it is on the screen and resets it before it leaves.</summary>
        public static bool IsDockShown
        {
            get { return IsSet(ReadyEvent); }
        }

        public static bool IsSet(string name)
        {
            try
            {
                EventWaitHandle handle;
                if (!EventWaitHandle.TryOpenExisting(name, out handle)) return false;
                using (handle) return handle.WaitOne(0);
            }
            catch (UnauthorizedAccessException) { return false; }
            catch (IOException) { return false; }
        }
    }
}
