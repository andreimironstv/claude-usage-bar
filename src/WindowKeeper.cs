using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace ClaudeUsageBar
{
    /// <summary>
    /// Keeps programs above the bar. By itself, Windows stops only maximized windows at the bar;
    /// those resized by hand or reopened at their old position would stay underneath it.
    /// </summary>
    sealed class WindowKeeper : IDisposable
    {
        const int MaxAttempts = 3;

        sealed class Attempt
        {
            public Rectangle Frame;
            public int Count;
        }

        readonly Dictionary<IntPtr, Attempt> attempts = new Dictionary<IntPtr, Attempt>();
        readonly Native.WinEventProc callback; // kept referenced for as long as Windows uses it
        readonly Func<bool> isActive;
        IntPtr hook;
        IntPtr dragged;
        Size draggedSize;

        public WindowKeeper(Func<bool> isActive)
        {
            this.isActive = isActive;
            callback = OnEvent;
            hook = Native.SetWinEventHook(Native.EVENT_SYSTEM_FOREGROUND, Native.EVENT_SYSTEM_MINIMIZEEND,
                IntPtr.Zero, callback, 0, 0, Native.WINEVENT_SKIPOWNPROCESS);
        }

        public void Dispose()
        {
            if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            hook = IntPtr.Zero;
        }

        void OnEvent(IntPtr source, uint type, IntPtr window, int objectId, int childId, uint thread, uint time)
        {
            if (type == Native.EVENT_SYSTEM_MOVESIZESTART)
            {
                dragged = window;
                draggedSize = Native.FrameOf(window).Size;
            }
            else if (type == Native.EVENT_SYSTEM_MOVESIZEEND)
            {
                dragged = IntPtr.Zero;
                bool onlyMoved = Native.FrameOf(window).Size == draggedSize;
                if (isActive()) Keep(window, onlyMoved);
            }
            else if (type == Native.EVENT_SYSTEM_FOREGROUND || type == Native.EVENT_SYSTEM_MINIMIZEEND) KeepAll();
        }

        public void KeepAll()
        {
            if (!isActive()) return;
            foreach (IntPtr window in Native.TopLevelWindows())
                if (window != dragged) Keep(window, false);
            foreach (IntPtr gone in attempts.Keys.Where(w => !Native.IsWindow(w)).ToList()) attempts.Remove(gone);
        }

        void Keep(IntPtr window, bool keepSize)
        {
            if (!Native.IsProgramOnPrimaryScreen(window)) return;

            Rectangle work = Native.WorkArea();
            Rectangle frame = Native.FrameOf(window);
            Rectangle fitted = Fit(frame, work, keepSize, Native.IsResizable(window));
            if (fitted == frame) return;

            // Some programs refuse (minimum size, running as administrator): do not fight them.
            Attempt attempt;
            if (!attempts.TryGetValue(window, out attempt) || attempt.Frame != frame)
                attempts[window] = attempt = new Attempt { Frame = frame };
            if (attempt.Count++ >= MaxAttempts) return;

            Native.MoveFrame(window, frame, fitted);
        }

        /// <summary>
        /// Where a window must be to end at the bar. One dragged with the mouse is raised
        /// and keeps its size; otherwise it is shortened from the bottom, unless it would lose too much.
        /// </summary>
        public static Rectangle Fit(Rectangle window, Rectangle work, bool keepSize, bool resizable)
        {
            int over = window.Bottom - work.Bottom;
            if (over <= 0) return window;

            bool shorten = resizable && !keepSize && over * 3 <= window.Height;
            if (shorten) return new Rectangle(window.X, window.Y, window.Width, window.Height - over);

            int top = Math.Max(Math.Min(window.Y, work.Y), window.Y - over);
            int height = resizable ? Math.Min(window.Height, work.Bottom - top) : window.Height;
            return new Rectangle(window.X, top, window.Width, height);
        }
    }
}
