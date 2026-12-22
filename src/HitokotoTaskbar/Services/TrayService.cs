using System.Drawing;
using System.Windows;
using HitokotoTaskbar.UI;
using Forms = System.Windows.Forms;

namespace HitokotoTaskbar.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly Icon _ownedIcon;
    private readonly Forms.ContextMenuStrip _menu;
    public event Action? SettingsRequested;
    public TrayService(Func<IEnumerable<MenuAction>> actions)
    {
        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"))!.Stream;
        _ownedIcon = new Icon(stream);
        _menu = CreateContextMenu(actions);
        _icon = new Forms.NotifyIcon { Icon = _ownedIcon, Text = "Hitokoto Taskbar", ContextMenuStrip = _menu };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) SettingsRequested?.Invoke();
        };
    }
    public static Forms.ContextMenuStrip CreateContextMenu(Func<IEnumerable<MenuAction>> actions)
    {
        var menu = new Forms.ContextMenuStrip();
        void Populate()
        {
            var old = menu.Items.Cast<Forms.ToolStripItem>().ToArray();
            menu.Items.Clear();
            foreach (var item in old) item.Dispose();
            foreach (var action in actions())
            {
                var item = new Forms.ToolStripMenuItem(action.Text) { Checked = action.Checked };
                item.Click += (_, _) => action.Execute();
                menu.Items.Add(item);
            }
        }
        Populate();
        menu.Opening += (_, e) => { Populate(); e.Cancel = menu.Items.Count == 0; };
        return menu;
    }
    public void SetVisible(bool visible) => _icon.Visible = visible;
    public void SetText(string text) => _icon.Text = text.Length > 63 ? text[..63] : text;
    public void Notify(string text)
    {
        if (!_icon.Visible) return;
        _icon.ShowBalloonTip(2500, "Hitokoto Taskbar", text, Forms.ToolTipIcon.Info);
    }
    public void Dispose() { _icon.Visible = false; _icon.Dispose(); _menu.Dispose(); _ownedIcon.Dispose(); }
}
