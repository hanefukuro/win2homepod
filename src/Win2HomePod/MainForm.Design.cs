namespace Win2HomePod;

internal sealed partial class MainForm
{
    private static readonly Color Ink = Color.FromArgb(27, 45, 53);
    private static readonly Color Muted = Color.FromArgb(91, 110, 119);
    private static readonly Color Accent = Color.FromArgb(8, 112, 125);
    private readonly Label selectionLabel = new() { AutoSize = true };
    private readonly Label emptyTargets = new() { Text = "接続先はここに表示されます。\n同じネットワークのHomePodを探しています。", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = Muted };
    private readonly Label statusBadge = new() { AutoSize = true, Padding = new Padding(10, 5, 10, 5) };
    private readonly Label latencyHint = new() { AutoSize = true, ForeColor = Muted };
    private Icon? windowIcon;

    private void BuildLayout()
    {
        SuspendLayout();
        Text = "Win2HomePod";
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Yu Gothic UI", 10);
        ForeColor = Ink;
        BackColor = Color.FromArgb(243, 247, 248);
        ClientSize = new Size(760, 774);
        MinimumSize = new Size(740, 790);
        StartPosition = FormStartPosition.CenterScreen;
        windowIcon = AppIcon.Load(48);
        Icon = windowIcon;
        FormClosed += (_, _) => windowIcon.Dispose();

        var layout = Stack(4, new Padding(24));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var picture = new PictureBox { Image = windowIcon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(48, 48), Margin = new Padding(0, 4, 16, 0), TabStop = false };
        picture.Disposed += (_, _) => picture.Image?.Dispose();
        header.Controls.Add(picture, 0, 0);
        var heading = Stack(2, Padding.Empty);
        heading.Controls.Add(Caption("Win2HomePod", 21, true));
        heading.Controls.Add(Caption("Windowsの音を、HomePodへ。", 10, false, Muted));
        header.Controls.Add(heading, 1, 0);
        layout.Controls.Add(header, 0, 0);

        var receivers = Card(3);
        receivers.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        receivers.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        receivers.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var receiverHeader = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty };
        receiverHeader.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        receiverHeader.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        receiverHeader.Controls.Add(Caption("接続先", 12, true), 0, 0);
        StyleButton(refresh);
        refresh.Text = "再検出";
        refresh.Margin = Padding.Empty;
        receiverHeader.Controls.Add(refresh, 1, 0);
        receivers.Controls.Add(receiverHeader, 0, 0);
        selectionLabel.ForeColor = Muted;
        selectionLabel.Margin = new Padding(0, 0, 0, 8);
        receivers.Controls.Add(selectionLabel, 0, 1);
        targets.BorderStyle = BorderStyle.None;
        targets.BackColor = Color.White;
        targets.ForeColor = Ink;
        targets.Font = new Font(Font.FontFamily, 12);
        targets.IntegralHeight = false;
        targets.HorizontalScrollbar = true;
        targets.AccessibleName = "接続先（複数選択）";
        targets.Margin = Padding.Empty;
        var listHost = new Panel { Dock = DockStyle.Fill, MinimumSize = new Size(0, 88), Margin = Padding.Empty };
        listHost.Controls.Add(targets);
        listHost.Controls.Add(emptyTargets);
        receivers.Controls.Add(listHost, 0, 2);
        layout.Controls.Add(receivers, 0, 1);

        var settingsCard = Card(7);
        settingsCard.AutoSize = true;
        settingsCard.Controls.Add(Caption("音声設定", 12, true));
        sourceLabel.Text = "入力: Windowsの既定の再生デバイス";
        sourceLabel.MaximumSize = new Size(640, 0);
        sourceLabel.Margin = new Padding(0, 8, 0, 6);
        settingsCard.Controls.Add(sourceLabel);
        virtualOutput.Text = "VB-CABLEへ切り替えて、PC側の二重再生を防ぐ";
        virtualOutput.Enabled = false;
        virtualOutput.Margin = new Padding(0, 0, 0, 3);
        settingsCard.Controls.Add(virtualOutput);
        localPlayback.Text = "使わない場合はPC側でも再生します。切り替えた出力は停止時に戻ります。";
        localPlayback.Font = new Font(Font.FontFamily, 9);
        localPlayback.ForeColor = Muted;
        localPlayback.Margin = new Padding(0, 0, 0, 12);
        settingsCard.Controls.Add(localPlayback);
        var latencyRow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, Margin = Padding.Empty };
        var latencyTitle = Caption("再生待ち時間", 10);
        latencyTitle.Margin = new Padding(0, 5, 16, 0);
        latency.Width = 230;
        latency.AccessibleName = "再生待ち時間";
        latency.Margin = Padding.Empty;
        latencyRow.Controls.AddRange([latencyTitle, latency]);
        settingsCard.Controls.Add(latencyRow);
        latencyHint.Font = new Font(Font.FontFamily, 9);
        latencyHint.Margin = new Padding(0, 5, 0, 12);
        settingsCard.Controls.Add(latencyHint);
        var volumeRow = new TableLayoutPanel { ColumnCount = 3, AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        volumeRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        volumeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        volumeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
        var volumeTitle = Caption("HomePod音量", 10);
        volumeTitle.Margin = new Padding(0, 7, 12, 0);
        volumeRow.Controls.Add(volumeTitle, 0, 0);
        volume.AutoSize = false;
        volume.Height = 36;
        volume.TickStyle = TickStyle.None;
        volume.SmallChange = 1;
        volume.LargeChange = 5;
        volume.BackColor = Color.White;
        volume.AccessibleName = "HomePod音量（dB）";
        volume.Margin = Padding.Empty;
        volumeRow.Controls.Add(volume, 1, 0);
        volumeLabel.Dock = DockStyle.Fill;
        volumeLabel.TextAlign = ContentAlignment.MiddleRight;
        volumeLabel.ForeColor = Accent;
        volumeLabel.Font = new Font(Font.FontFamily, 11, FontStyle.Bold);
        volumeRow.Controls.Add(volumeLabel, 2, 0);
        settingsCard.Controls.Add(volumeRow);
        layout.Controls.Add(settingsCard, 0, 2);

        var footer = Stack(4, Padding.Empty);
        footer.AutoSize = true;
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0, 0, 0, 12) };
        StyleButton(connect, true);
        StyleButton(stop);
        StyleButton(test);
        connect.Enabled = test.Enabled = false;
        actions.Controls.AddRange([connect, stop, test]);
        footer.Controls.Add(actions);
        var statusHeader = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = Padding.Empty };
        statusHeader.Controls.Add(statusBadge);
        footer.Controls.Add(statusHeader);
        state.AutoSize = true;
        state.MaximumSize = new Size(660, 0);
        state.Margin = new Padding(0, 7, 0, 3);
        stats.ForeColor = Muted;
        stats.Font = new Font(Font.FontFamily, 9);
        stats.Margin = new Padding(0, 0, 0, 10);
        footer.Controls.Add(state);
        footer.Controls.Add(stats);
        footer.Controls.Add(Caption("最小化でトレイへ  ·  閉じると送信を停止して出力を復元", 9, false, Muted));
        layout.Controls.Add(footer, 0, 3);
        Controls.Add(layout);
        ResumeLayout(true);
    }

    private static TableLayoutPanel Stack(int rows, Padding padding) => new()
    {
        Dock = DockStyle.Fill, ColumnCount = 1, RowCount = rows, Padding = padding,
        Margin = Padding.Empty
    };

    private static TableLayoutPanel Card(int rows)
    {
        var panel = Stack(rows, new Padding(18, 14, 18, 14));
        panel.BackColor = Color.White;
        panel.Margin = new Padding(0, 0, 0, 14);
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return panel;
    }

    private Label Caption(string text, float size, bool bold = false, Color? color = null) => new()
    {
        Text = text, AutoSize = true, ForeColor = color ?? Ink, Margin = Padding.Empty,
        Font = new Font(Font.FontFamily, size, bold ? FontStyle.Bold : FontStyle.Regular)
    };

    private static void StyleButton(Button button, bool primary = false)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = primary ? 0 : 1;
        button.FlatAppearance.BorderColor = Color.FromArgb(204, 216, 221);
        button.BackColor = primary ? Accent : Color.White;
        button.ForeColor = primary ? Color.White : Ink;
        button.Padding = new Padding(16, 6, 16, 6);
        button.Margin = new Padding(0, 0, 10, 0);
        button.Cursor = Cursors.Hand;
        button.UseVisualStyleBackColor = false;
        if (primary)
        {
            button.EnabledChanged += (_, _) =>
            {
                button.BackColor = button.Enabled ? Accent : Color.FromArgb(221, 230, 233);
                button.ForeColor = button.Enabled ? Color.White : Muted;
            };
        }
    }

    private void UpdateSelection()
    {
        selectionLabel.Text = $"複数選択できます  ·  {targets.CheckedItems.Count}台を選択 / {targets.Items.Count}台を検出";
        emptyTargets.Visible = targets.Items.Count == 0;
        emptyTargets.Text = busy
            ? "接続先はここに表示されます。\n同じネットワークのHomePodを探しています。"
            : "HomePodが見つかりません。\n同じネットワークに接続して「再検出」を押してください。";
        if (!busy && !stopping && audio is null)
        {
            connect.Enabled = test.Enabled = targets.CheckedItems.Count > 0;
            tray.SetActions(connect.Enabled, false);
        }
    }

    private void UpdateLatencyHint()
    {
        bool experimental = latency.SelectedItem is LatencyItem { Milliseconds: < 250 };
        latencyHint.Text = experimental
            ? "250 ms未満は実験設定です。音切れする場合は500 ms以上へ。"
            : "音切れする場合は待ち時間を増やしてください。設定値は総遅延の実測ではありません。";
        latencyHint.ForeColor = experimental ? Color.FromArgb(142, 87, 17) : Muted;
    }

    private void UpdateStatusAppearance()
    {
        bool sending = audio is not null && !busy && !stopping;
        statusBadge.Text = stopping ? "停止処理中" : busy ? "準備中" : sending ? "送信中" : "停止中";
        statusBadge.BackColor = sending ? Color.FromArgb(221, 243, 237) : Color.FromArgb(228, 236, 239);
        statusBadge.ForeColor = sending ? Color.FromArgb(17, 104, 79) : Muted;
    }
}
