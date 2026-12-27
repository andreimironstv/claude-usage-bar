using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ClaudeUsageBar
{
    /// <summary>The bar itself, docked above the taskbar on the primary screen.</summary>
    sealed class BarWindow : StripWindow
    {
        static readonly TimeSpan RefreshEvery = TimeSpan.FromSeconds(60);
        static readonly TimeSpan MaxRetryDelay = TimeSpan.FromMinutes(10);
        static readonly TimeSpan StaleAfter = TimeSpan.FromMinutes(5);

        readonly int appBarMessage = Native.RegisterWindowMessage("ClaudeUsageBar.AppBar");
        readonly int taskbarCreatedMessage = Native.RegisterWindowMessage("TaskbarCreated");
        readonly Timer clock = new Timer { Interval = 1000 };
        readonly Timer animation = new Timer { Interval = 16 };
        readonly Timer hoverDelay = new Timer { Interval = 280 };
        readonly DetailsCard card;
        readonly GlassMenu menu;

        UsageSnapshot usage;
        DateTime usageReadUtc;
        string error;
        int failures;
        bool stopped;
        bool reading;
        bool askedByUser;
        bool locked;
        DateTime nextReadUtc = DateTime.MinValue;
        DateTime lastResetHandled;

        double shownSession, shownWeek;
        double hover;
        bool hovered;
        bool reserveSpace = Settings.ReserveSpace;
        bool registered;
        bool docking;
        bool hiddenForFullscreen;
        WindowKeeper keeper;

        public BarWindow()
        {
            Text = "Claude Usage Bar";
            AccessibleName = L.T("Claude Usage", "Limite Claude");
            AccessibleRole = AccessibleRole.ProgressBar;
            card = new DetailsCard(this);
            menu = BuildMenu();
            hoverDelay.Tick += delegate { hoverDelay.Stop(); if (hovered && !menu.IsOpen) card.ShowAbove(Plate.Top, Cursor.Position.X, ScaleFactor); };
            clock.Tick += delegate { OnClock(); };
            animation.Tick += delegate { Animate(); };
        }

        void ReloadTheme()
        {
            Theme theme = Theme.Current();
            ApplyTheme(theme);
            card.Theme = menu.Theme = theme;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            ReloadTheme();
            DockAboveTaskbar();
            SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
            SystemEvents.SessionSwitch += OnSessionSwitch;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            keeper = new WindowKeeper(delegate { return reserveSpace && registered && !hiddenForFullscreen && !locked; });
            clock.Start();
            OnClock();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            clock.Stop();
            animation.Stop();
            hoverDelay.Stop();
            card.Dispose();
            menu.Dispose();
            keeper.Dispose();
            Unregister();
            base.OnFormClosed(e);
        }

        // ---- Reading usage ----

        void OnClock()
        {
            UpdateFullscreen();
            FollowDock();

            DateTime now = DateTime.Now;
            if (usage != null && usage.Session.ResetsAt != null)
            {
                // When the 5-hour window resets, ask for the new numbers right away instead of at the next minute.
                DateTime reset = usage.Session.ResetsAt.Value;
                if (now >= reset.AddSeconds(3) && lastResetHandled != reset)
                {
                    lastResetHandled = reset;
                    nextReadUtc = DateTime.MinValue;
                }
            }

            if (!locked && !stopped && DateTime.UtcNow >= nextReadUtc) BeginRead();
            RefreshView();
            keeper.KeepAll();
        }

        /// <summary>The Metamorf dock comes and goes with its theme, while the bar runs.</summary>
        void FollowDock()
        {
            if (Metamorf.IsDockShown == IsFloating) return;
            SetHovered(false);
            card.HideNow();
            menu.HideNow();
            ReloadTheme();
            DockAboveTaskbar();
        }

        void RequestRead()
        {
            stopped = false;
            askedByUser = true;
            BeginRead();
            RefreshView();
        }

        void BeginRead()
        {
            if (reading) return;
            reading = true;
            Task.Factory.StartNew<ReadResult>(UsageReader.Read).ContinueWith(
                delegate(Task<ReadResult> task) { EndRead(task.Result); },
                TaskScheduler.FromCurrentSynchronizationContext());
        }

        void EndRead(ReadResult result)
        {
            if (IsDisposed) return;
            reading = false;
            askedByUser = false;
            if (result.Snapshot != null)
            {
                usage = result.Snapshot;
                usageReadUtc = DateTime.UtcNow;
                error = null;
                failures = 0;
                nextReadUtc = DateTime.UtcNow + RefreshEvery;
                animation.Start();
            }
            else
            {
                error = result.Error;
                stopped = result.MustStop;
                failures++;
                double seconds = RefreshEvery.TotalSeconds * Math.Pow(2, Math.Min(failures - 1, 5));
                nextReadUtc = DateTime.UtcNow + TimeSpan.FromSeconds(Math.Min(seconds, MaxRetryDelay.TotalSeconds));
            }
            RefreshView();
        }

        void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            if (e.Reason == SessionSwitchReason.SessionLock) locked = true;
            else if (e.Reason == SessionSwitchReason.SessionUnlock)
            {
                locked = false;
                nextReadUtc = DateTime.MinValue;
            }
        }

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            // A few seconds for the network to come back after sleep.
            if (e.Mode == PowerModes.Resume) nextReadUtc = DateTime.UtcNow.AddSeconds(8);
        }

        // ---- Drawing ----

        double? sessionPace, weekPace;
        string lastView = "";

        bool IsStale
        {
            get { return stopped || DateTime.UtcNow - usageReadUtc > StaleAfter; }
        }

        void RefreshView()
        {
            DateTime now = DateTime.Now;
            var model = new CardModel { Message = error };
            if (usage == null)
            {
                model.Status = error == null || askedByUser ? L.T("Loading…", "Se încarcă…") : L.T("Click to retry", "Clic pentru reîncercare");
                AccessibleDescription = error ?? model.Status;
            }
            else
            {
                sessionPace = Pace.Elapsed(usage.Session, Limit.Session, now);
                weekPace = Pace.Elapsed(usage.Week, Limit.Week, now);
                TimeSpan age = DateTime.UtcNow - usageReadUtc;
                if (askedByUser) model.Status = L.T("Updating…", "Se actualizează…");
                else if (age.TotalMinutes >= 2) model.Status = L.T("Updated " + BarText.Remaining(age) + " ago", "Actualizat acum " + BarText.Remaining(age));
                model.Sections.Add(CardModel.Section(Limit.Session, usage.Session, IsStale, now));
                model.Sections.Add(CardModel.Section(Limit.Week, usage.Week, IsStale, now));
                AccessibleDescription = BarText.Summary(model.Sections[0]) + Environment.NewLine + BarText.Summary(model.Sections[1]);
            }
            card.SetModel(model);

            // Redraw only when a marker reaches another pixel or the numbers go stale.
            string view = BarRenderer.MarkerX(sessionPace ?? -1, Width) + "|"
                + BarRenderer.MarkerX(weekPace ?? -1, Width) + "|" + IsStale;
            if (view != lastView)
            {
                lastView = view;
                Redraw();
            }
        }

        void Animate()
        {
            bool done = Step(ref hover, hovered ? 1 : 0, 0.3, 0.02);
            if (usage != null)
                done &= Step(ref shownSession, usage.Session.Percent, 0.12, 0.03) & Step(ref shownWeek, usage.Week.Percent, 0.12, 0.03);
            if (done) animation.Stop();
            Redraw();
        }

        static bool Step(ref double shown, double target, double speed, double tolerance)
        {
            shown += (target - shown) * speed;
            if (Math.Abs(target - shown) > tolerance) return false;
            shown = target;
            return true;
        }

        protected override void Render(Canvas canvas)
        {
            bool stale = IsStale;
            BarRenderer.Paint(canvas,
                new BarRow { Limit = Limit.Session, Percent = shownSession, Pace = sessionPace, Stale = stale },
                new BarRow { Limit = Limit.Week, Percent = shownWeek, Pace = weekPace, Stale = stale },
                Theme, ScaleFactor, (float)hover);
        }

        // ---- Mouse ----

        void SetHovered(bool value)
        {
            if (hovered == value) return;
            hovered = value;
            hoverDelay.Stop();
            if (value) hoverDelay.Start();
            else card.Dismiss();
            animation.Start();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            SetHovered(true);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            SetHovered(false);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left) RequestRead();
            else if (e.Button == MouseButtons.Right) ShowMenu();
        }

        // ---- Docking ----

        void DockAboveTaskbar()
        {
            if (docking) return;
            docking = true;
            try
            {
                Screen screen = Screen.PrimaryScreen;
                int height = Theme.Layout.HeightFor(ScaleFactor);
                Rectangle target;
                if (reserveSpace)
                {
                    if (!registered)
                    {
                        Native.APPBARDATA add = AppBarData();
                        registered = Native.SHAppBarMessage(Native.ABM_NEW, ref add) != IntPtr.Zero;
                    }
                    // Windows pushes the requested rectangle up until it clears the taskbar.
                    Native.APPBARDATA data = AppBarData();
                    data.uEdge = Native.ABE_BOTTOM;
                    data.rc = Native.RECT.From(screen.Bounds);
                    data.rc.Top = data.rc.Bottom - height;
                    Native.SHAppBarMessage(Native.ABM_QUERYPOS, ref data);
                    data.rc.Top = data.rc.Bottom - height;
                    Native.SHAppBarMessage(Native.ABM_SETPOS, ref data);
                    data.rc.Top = data.rc.Bottom - height;
                    target = data.rc.ToRectangle();
                }
                else
                {
                    Rectangle work = Native.WorkArea();
                    target = new Rectangle(work.Left, work.Bottom - height, work.Width, height);
                }
                if (Bounds != target) Bounds = target;
                if (!hiddenForFullscreen) SetShown(true);
            }
            finally { docking = false; }
        }

        void Unregister()
        {
            if (!registered) return;
            Native.APPBARDATA data = AppBarData();
            Native.SHAppBarMessage(Native.ABM_REMOVE, ref data);
            registered = false;
        }

        Native.APPBARDATA AppBarData()
        {
            return new Native.APPBARDATA
            {
                cbSize = Marshal.SizeOf(typeof(Native.APPBARDATA)),
                hWnd = Handle,
                uCallbackMessage = (uint)appBarMessage
            };
        }

        void DockSoon()
        {
            if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(DockAboveTaskbar));
        }

        void OnDisplayChanged(object sender, EventArgs e)
        {
            DockSoon();
        }

        void UpdateFullscreen()
        {
            bool fullscreen = Native.IsFullscreenAppOn(Screen.PrimaryScreen.Bounds);
            if (fullscreen == hiddenForFullscreen) return;
            hiddenForFullscreen = fullscreen;
            if (fullscreen)
            {
                SetHovered(false);
                menu.Dismiss();
            }
            SetShown(!fullscreen);
        }

        void SetShown(bool visible)
        {
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE
                | (visible ? Native.SWP_SHOWWINDOW : Native.SWP_HIDEWINDOW));
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == appBarMessage)
            {
                if ((int)m.WParam == Native.ABN_POSCHANGED && !docking) DockSoon();
                return;
            }
            if (m.Msg == taskbarCreatedMessage)
            {
                // Explorer restarted and forgot about the bar.
                registered = false;
                DockSoon();
            }

            base.WndProc(ref m);

            if (m.Msg == Native.WM_SETTINGCHANGE && Marshal.PtrToStringUni(m.LParam) == "ImmersiveColorSet") ReloadTheme();
            else if (m.Msg == Native.WM_DPICHANGED) DockSoon();
            else if (registered && !docking && (m.Msg == Native.WM_ACTIVATE || m.Msg == Native.WM_WINDOWPOSCHANGED))
            {
                Native.APPBARDATA data = AppBarData();
                Native.SHAppBarMessage(m.Msg == Native.WM_ACTIVATE ? Native.ABM_ACTIVATE : Native.ABM_WINDOWPOSCHANGED, ref data);
            }
        }

        // ---- Menu ----

        GlassMenu BuildMenu()
        {
            return new GlassMenu(new List<MenuEntry>
            {
                new MenuEntry { Text = L.T("Refresh", "Reîmprospătează"), Action = RequestRead },
                new MenuEntry(),
                new MenuEntry { Text = L.T("Keep Windows Above Bar", "Oprește ferestrele la bară"), IsChecked = () => reserveSpace, Action = ToggleReserve },
                new MenuEntry { Text = L.T("Open at Login", "Deschide la autentificare"), IsChecked = () => Settings.StartWithWindows, Action = ToggleStartup },
                new MenuEntry(),
                new MenuEntry { Text = L.T("Quit Claude Usage Bar", "Închide Claude Usage Bar"), Action = Close }
            });
        }

        void ShowMenu()
        {
            SetHovered(false);
            card.HideNow(); // or it would show through the glass of the menu
            menu.ShowAbove(this, Plate.Top, Cursor.Position.X, ScaleFactor);
        }

        void ToggleReserve()
        {
            reserveSpace = !reserveSpace;
            Try(delegate { Settings.ReserveSpace = reserveSpace; });
            if (!reserveSpace) Unregister();
            DockSoon();
        }

        void ToggleStartup()
        {
            Try(delegate { Settings.StartWithWindows = !Settings.StartWithWindows; });
        }

        static void Try(Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                MessageBox.Show(L.T("The setting could not be saved: ", "Setarea nu s-a putut salva: ") + e.Message, "Claude Usage Bar",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
