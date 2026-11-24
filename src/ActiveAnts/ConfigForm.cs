namespace ActiveAnts;

/// <summary>Config window: same groups and fields as the AHK version, with range checks.</summary>
internal sealed class ConfigForm : Form
{
    private readonly Func<Settings, bool, IWin32Window, bool> apply;
    private readonly Func<IWin32Window, bool> save;
    private readonly SelectingTextBox color, exclude;
    private readonly NumberBox top, bottom, left, right, dash, gap, step, animMs, settle, sync, switchDelay;
    private readonly CheckBox clockwise, debug, startup, menus;

    /// <param name="apply">Takes the new settings and the startup choice; false keeps the window open.</param>
    /// <param name="save">Writes the INI; false keeps the window open.</param>
    /// <param name="showAbout">Opens (or brings forward) the About window.</param>
    public ConfigForm(Settings settings, bool runAtStartup,
                      Func<Settings, bool, IWin32Window, bool> apply, Func<IWin32Window, bool> save, Action showAbout)
    {
        this.apply = apply;
        this.save = save;

        SuspendLayout();
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = "Active ants - Config";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true;
        ClientSize = new Size(472, 340);
        using (Stream? s = typeof(ConfigForm).Assembly.GetManifestResourceStream("ActiveAnts.ant.ico"))
            if (s != null)
                Icon = new Icon(s);

        var style = Group("Style", 10, 8, 220, 182);
        color = Field(style, 0, "Border color (ARGB):", new SelectingTextBox(), $"0x{settings.BorderColor:X8}");
        (top, bottom) = PairField(style, 1, "Top / bottom (px):", settings.TopWidth, settings.BottomWidth);
        (left, right) = PairField(style, 2, "Left / right (px):", settings.LeftWidth, settings.RightWidth);
        dash = Field(style, 3, "Dash length (px):", new NumberBox(), settings.DashLen.ToString());
        gap = Field(style, 4, "Gap length (px):", new NumberBox(), settings.GapLen.ToString());

        var anim = Group("Animation", 242, 8, 220, 182);
        step = Field(anim, 0, "Anim step (px/tick):", new NumberBox(), settings.AnimStep.ToString());
        animMs = Field(anim, 1, "Anim interval (ms):", new NumberBox(), settings.AnimMs.ToString());
        settle = Field(anim, 2, "Settle delay (ms):", new NumberBox(), settings.SettleMs.ToString());
        sync = Field(anim, 3, "Foreground sync (ms):", new NumberBox(), settings.SyncForegroundMs.ToString());
        switchDelay = Field(anim, 4, "Switch delay (ms):", new NumberBox(), settings.SwitchDelayMs.ToString());
        clockwise = new CheckBox { Text = "Walk clockwise", Location = new Point(12, 152), AutoSize = true, Checked = settings.Clockwise };
        anim.Controls.Add(clockwise);

        var general = Group("General", 10, 198, 220, 98);
        debug = new CheckBox { Text = "Enable debug logging", Location = new Point(12, 20), AutoSize = true, Checked = settings.DebugEnabled };
        startup = new CheckBox { Text = "Run at Windows startup", Location = new Point(12, 44), AutoSize = true, Checked = runAtStartup };
        general.Controls.AddRange([debug, startup]);

        var excludeGroup = Group("Exclude", 242, 198, 220, 98);
        menus = new CheckBox { Text = "Menus (border stays on owner)", Location = new Point(12, 20), AutoSize = true,
                               Checked = settings.ExcludeMenus };
        excludeGroup.Controls.Add(menus);
        excludeGroup.Controls.Add(new Label { Text = "Programs (a.exe; b.exe):", Bounds = new Rectangle(12, 46, 196, 18) });
        exclude = new SelectingTextBox { Bounds = new Rectangle(12, 66, 196, 23), Text = settings.ExcludeProcesses };
        excludeGroup.Controls.Add(exclude);

        var applyButton = new Button { Text = "Apply", Bounds = new Rectangle(10, 306, 100, 26) };
        var saveButton = new Button { Text = "Save && Close", Bounds = new Rectangle(122, 306, 100, 26) };
        var aboutButton = new Button { Text = "About...", Bounds = new Rectangle(362, 306, 100, 26) };
        applyButton.Click += (_, _) => Apply();
        saveButton.Click += (_, _) => SaveAndClose();
        aboutButton.Click += (_, _) => showAbout();
        Controls.AddRange([applyButton, saveButton, aboutButton]);
        ResumeLayout(false);
    }

    private bool Apply() => TryRead(out Settings? s) && apply(s!, startup.Checked, this);

    private void SaveAndClose()
    {
        if (Apply() && save(this))
            Close();
    }

    private bool TryRead(out Settings? settings)
    {
        settings = null;
        if (!Settings.TryParseColor(color.Text, out uint c))
            return Error("Border color (ARGB) must be a 32-bit hex value, for example 0xFFFFFF00.");
        if (!ReadInt(top, "Top width", Settings.MinEdgeWidth, out int wt, Settings.MaxEdgeWidth) ||
            !ReadInt(bottom, "Bottom width", Settings.MinEdgeWidth, out int wb, Settings.MaxEdgeWidth) ||
            !ReadInt(left, "Left width", Settings.MinEdgeWidth, out int wl, Settings.MaxEdgeWidth) ||
            !ReadInt(right, "Right width", Settings.MinEdgeWidth, out int wr, Settings.MaxEdgeWidth) ||
            !ReadInt(dash, "Dash length", Settings.MinDashLen, out int d) ||
            !ReadInt(gap, "Gap length", Settings.MinGapLen, out int g) ||
            !ReadInt(step, "Anim step", Settings.MinAnimStep, out int st) ||
            !ReadInt(animMs, "Anim interval", Settings.MinAnimMs, out int am) ||
            !ReadInt(settle, "Settle delay", Settings.MinSettleMs, out int se) ||
            !ReadInt(sync, "Foreground sync", Settings.MinSyncForegroundMs, out int sy) ||
            !ReadInt(switchDelay, "Switch delay", Settings.MinSwitchDelayMs, out int sd))
            return false;

        settings = new Settings
        {
            BorderColor = c,
            TopWidth = wt,
            RightWidth = wr,
            BottomWidth = wb,
            LeftWidth = wl,
            DashLen = d,
            GapLen = g,
            AnimStep = st,
            AnimMs = am,
            SettleMs = se,
            SyncForegroundMs = sy,
            SwitchDelayMs = sd,
            Clockwise = clockwise.Checked,
            DebugEnabled = debug.Checked,
            ExcludeMenus = menus.Checked,
            ExcludeProcesses = WindowFilter.NormalizeList(exclude.Text),
        };
        return true;
    }

    private bool ReadInt(TextBox box, string name, int min, out int value, int max = int.MaxValue)
    {
        if (Settings.TryParseInt(box.Text, out value) && value >= min && value <= max)
            return true;
        box.Focus();
        return Error(max == int.MaxValue
            ? $"{name} must be a whole number of at least {min}."
            : $"{name} must be a whole number from {min} to {max}.");
    }

    private bool Error(string message)
    {
        MessageBox.Show(this, message, "Config", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
    }

    private GroupBox Group(string text, int x, int y, int w, int h)
    {
        var box = new GroupBox { Text = text, Bounds = new Rectangle(x, y, w, h) };
        Controls.Add(box);
        return box;
    }

    private static T Field<T>(GroupBox group, int row, string label, T box, string value) where T : TextBox
    {
        int y = 22 + row * 26;
        group.Controls.Add(new Label { Text = label, Bounds = new Rectangle(12, y + 3, 116, 20) });
        box.Bounds = new Rectangle(128, y, 80, 23);
        box.Text = value;
        group.Controls.Add(box);
        return box;
    }

    /// <summary>Two narrow edits on one row; a width of 0 hides that edge.</summary>
    private static (NumberBox, NumberBox) PairField(GroupBox group, int row, string label, int first, int second)
    {
        int y = 22 + row * 26;
        group.Controls.Add(new Label { Text = label, Bounds = new Rectangle(12, y + 3, 116, 20) });
        var a = new NumberBox { Bounds = new Rectangle(128, y, 38, 23), Text = first.ToString() };
        var b = new NumberBox { Bounds = new Rectangle(170, y, 38, 23), Text = second.ToString() };
        group.Controls.AddRange([a, b]);
        return (a, b);
    }

    /// <summary>Edit that selects its whole content when it gets focus, by keyboard or mouse.</summary>
    private class SelectingTextBox : TextBox
    {
        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            // Deferred: a mouse click sets the caret after Enter, which would undo the selection.
            BeginInvoke(SelectAll);
        }
    }

    /// <summary>Edit that accepts digits only, like AHK's Number option.</summary>
    private sealed class NumberBox : SelectingTextBox
    {
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= Native.ES_NUMBER;
                return cp;
            }
        }
    }
}
