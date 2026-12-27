using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ClaudeUsageBar
{
    /// <summary>
    /// The context menu. Works from the keyboard (arrows, Enter, Esc, first letter) too and is exposed to screen readers.
    /// </summary>
    sealed class GlassMenu : GlassPanel
    {
        const int BlinkMs = 60;

        readonly List<MenuEntry> entries;
        readonly Timer blink = new Timer { Interval = BlinkMs };
        IntPtr previousWindow;
        int selected = -1;
        int chosen = -1;
        int blinks;

        public GlassMenu(List<MenuEntry> entries)
        {
            this.entries = entries;
            Text = "Claude Usage Menu";
            AccessibleRole = AccessibleRole.MenuPopup;
            KeyPreview = true;
            blink.Tick += delegate { Blink(); };
        }

        protected override Surface Surface
        {
            get { return Theme.Panel.Menu; }
        }

        /// <summary>Opens upwards, with its bottom left corner at the mouse, without covering the bar, whose visible part starts at top.</summary>
        public void ShowAbove(Form bar, int top, int mouseX, float scale)
        {
            Size size = MenuRenderer.Measure(entries, Theme.Style, scale);
            int gap = Style.Px(Theme.Style.Gap, scale);
            int x = Math.Max(bar.Left + gap, Math.Min(bar.Right - gap - size.Width, mouseX));
            selected = chosen = -1;
            previousWindow = Native.GetForegroundWindow();
            Open(new Rectangle(new Point(x, top - gap - size.Height), size), scale);
            Native.SetForegroundWindow(Handle); // to receive keys and to close on a click elsewhere
        }

        protected override void Render(Canvas canvas, Rectangle panel)
        {
            MenuRenderer.Paint(canvas, panel, entries, blinks % 2 == 1 ? -1 : selected, Theme, Zoom);
        }

        public override void Dismiss()
        {
            if (!IsOpen) return;
            base.Dismiss();
            if (Native.GetForegroundWindow() == Handle && Native.IsWindow(previousWindow)) Native.SetForegroundWindow(previousWindow);
        }

        void Select(int index)
        {
            if (index == selected || chosen >= 0 || !IsOpen) return;
            selected = index;
            Repaint();
            if (index >= 0) AccessibilityNotifyClients(AccessibleEvents.Focus, index);
        }

        void Choose(int index)
        {
            if (index < 0 || chosen >= 0 || !IsOpen) return;
            Select(index);
            chosen = index;
            if (!Theme.Style.Blinks)
            {
                Run();
                return;
            }
            blinks = 1;
            Repaint();
            blink.Start();
        }

        void Blink()
        {
            blinks++;
            Repaint();
            if (blinks < 3) return;
            blink.Stop();
            blinks = 0;
            Run();
        }

        void Run()
        {
            Action action = entries[chosen].Action;
            Dismiss();
            BeginInvoke(action);
        }

        // ---- Mouse ----

        int EntryAt(Point point)
        {
            if (!Panel.Contains(point)) return -1;
            point.Offset(-Panel.X, -Panel.Y);
            for (int i = 0; i < entries.Count; i++)
                if (!entries[i].IsSeparator && RowOf(i).Contains(point)) return i;
            return -1;
        }

        Rectangle RowOf(int index)
        {
            return MenuRenderer.RowOf(entries, index, Panel.Width, Theme.Style, Zoom);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Select(EntryAt(e.Location));
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Select(-1);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Panel.Contains(e.Location)) Dismiss(); // click on the shadow
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Choose(EntryAt(e.Location));
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (chosen < 0) Dismiss();
        }

        // ---- Keyboard ----

        protected override bool ProcessCmdKey(ref Message message, Keys key)
        {
            switch (key)
            {
                case Keys.Escape: Dismiss(); return true;
                case Keys.Enter:
                case Keys.Space: Choose(selected); return true;
                case Keys.Down: Step(selected, 1); return true;
                case Keys.Up: Step(selected < 0 ? entries.Count : selected, -1); return true;
                case Keys.Home: Step(-1, 1); return true;
                case Keys.End: Step(entries.Count, -1); return true;
            }
            return base.ProcessCmdKey(ref message, key);
        }

        void Step(int from, int direction)
        {
            int index = from + direction;
            while (index >= 0 && index < entries.Count && entries[index].IsSeparator) index += direction;
            if (index >= 0 && index < entries.Count) Select(index);
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            int index = entries.FindIndex(m => !m.IsSeparator && char.ToUpperInvariant(m.Text[0]) == char.ToUpperInvariant(e.KeyChar));
            if (index >= 0) Select(index);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) blink.Dispose();
            base.Dispose(disposing);
        }

        // ---- Accessibility ----

        protected override AccessibleObject CreateAccessibilityInstance()
        {
            return new MenuAccess(this);
        }

        sealed class MenuAccess : ControlAccessibleObject
        {
            readonly GlassMenu menu;
            readonly EntryAccess[] items;

            public MenuAccess(GlassMenu menu) : base(menu)
            {
                this.menu = menu;
                items = Enumerable.Range(0, menu.entries.Count).Select(i => new EntryAccess(menu, this, i)).ToArray();
            }

            public override int GetChildCount()
            {
                return items.Length;
            }

            public override AccessibleObject GetChild(int index)
            {
                return index >= 0 && index < items.Length ? items[index] : null;
            }

            public override AccessibleObject GetFocused()
            {
                return GetChild(menu.selected) ?? this;
            }
        }

        sealed class EntryAccess : AccessibleObject
        {
            readonly GlassMenu menu;
            readonly AccessibleObject parent;
            readonly int index;

            public EntryAccess(GlassMenu menu, AccessibleObject parent, int index)
            {
                this.menu = menu;
                this.parent = parent;
                this.index = index;
            }

            MenuEntry Entry
            {
                get { return menu.entries[index]; }
            }

            public override string Name
            {
                get { return Entry.Text; }
            }

            public override AccessibleObject Parent
            {
                get { return parent; }
            }

            public override AccessibleRole Role
            {
                get { return Entry.IsSeparator ? AccessibleRole.Separator : AccessibleRole.MenuItem; }
            }

            public override AccessibleStates State
            {
                get
                {
                    AccessibleStates state = Entry.IsSeparator ? AccessibleStates.None : AccessibleStates.Focusable;
                    if (index == menu.selected) state |= AccessibleStates.Focused | AccessibleStates.HotTracked;
                    if (Entry.IsChecked != null && Entry.IsChecked()) state |= AccessibleStates.Checked;
                    return state;
                }
            }

            public override Rectangle Bounds
            {
                get
                {
                    Rectangle row = menu.RowOf(index);
                    row.Offset(menu.Panel.Location);
                    return menu.RectangleToScreen(row);
                }
            }

            public override string DefaultAction
            {
                get { return Entry.IsSeparator ? null : "Press"; }
            }

            public override void DoDefaultAction()
            {
                if (!Entry.IsSeparator) menu.Choose(index);
            }
        }
    }
}
