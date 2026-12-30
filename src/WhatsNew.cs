using System;
using System.Drawing;
using System.Windows.Forms;

namespace JuleHygge
{
    partial class Controller
    {
        Form newsWindow;

        void ShowNews()
        {
            if (newsWindow != null && !newsWindow.IsDisposed)
            {
                newsWindow.Activate();
                return;
            }
            newsWindow = CreateNewsWindow(Ui.ScaleAt(Cursor.Position));
            newsWindow.Show();
        }

        Form CreateNewsWindow(float scale)
        {
            Func<int, int> px = n => (int)Math.Round(n * scale);
            var form = new Form {
                Text = Lang.T("Nyheder"), Icon = AppIcon, StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                AutoScaleMode = AutoScaleMode.None, BackColor = Color.White,
                ForeColor = Color.FromArgb(31, 48, 53), Font = new Font("Segoe UI", px(15), GraphicsUnit.Pixel)
            };
            var green = Color.FromArgb(18, 83, 68);
            var title = new Font("Segoe UI", px(23), FontStyle.Bold, GraphicsUnit.Pixel);
            var heading = new Font("Segoe UI", px(17), FontStyle.Bold, GraphicsUnit.Pixel);
            int width = px(488), pad = px(24), y = px(18);
            Action<Control> add = control =>
            {
                control.Location = new Point(pad, y);
                control.Width = width - 2*pad;
                form.Controls.Add(control);
                control.Height = control.GetPreferredSize(new Size(control.Width, 0)).Height + px(4);
                y += control.Height + px(5);
            };
            add(new Label { Text = Lang.T("Nyheder") + "  ·  " + Updater.Display(Updater.Current),
                Font = title, ForeColor = green });
            y += px(9);
            add(new Label { Text = Lang.T("Vælg Nytår eller Vinter direkte her i Nyheder. Du kan også slå skiløberne til og fra.") });
            y += px(8);
            Func<string, int, RadioButton> themeChoice = (key, theme) =>
            {
                var choice = new RadioButton { Text = Lang.T(key), Font = heading, ForeColor = green,
                    Checked = Cfg.Theme == theme, AutoSize = true };
                choice.Click += delegate { SelectTheme(theme); };
                add(choice);
                return choice;
            };
            var newYear = themeChoice("Nytår", 4);
            add(new Label { Text = Lang.T("Følg nedtællingen under uret, og se fyrværkeriet ved midnat.") });
            y += px(8);
            var winter = themeChoice("Vinter", 6);
            add(new Label { Text = Lang.T("Børnene leger i sneen, mens skiløberne krydser dine skærme i skiftende rækkefølge.") });
            var skiers = new CheckBox { Text = Lang.T("Langrendsløbere"), Checked = Cfg.Skiers };
            skiers.CheckedChanged += delegate
            {
                if (Cfg.Skiers == skiers.Checked) return;
                Cfg.Skiers = skiers.Checked;
                Cfg.Save();
                if (settings != null && !settings.IsDisposed) settings.ApplyTexts();
            };
            add(skiers);
            form.Activated += delegate
            {
                newYear.Checked = Nytaar;
                winter.Checked = Winter;
                skiers.Checked = Cfg.Skiers;
            };
            y += px(12);
            form.Controls.Add(new Panel { BackColor = Color.Gainsboro, Bounds = new Rectangle(pad, y, width - 2*pad, 1) });
            y += px(12);
            var once = new CheckBox { Text = Lang.T("Vis ikke igen før næste opdatering"), Checked = !Cfg.RepeatNews };
            once.CheckedChanged += delegate { Cfg.RepeatNews = !once.Checked; Cfg.Save(); };
            add(once);
            var close = new Button { Text = Lang.T("Luk"), BackColor = green, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Bounds = new Rectangle(width - pad - px(100), y + px(6), px(100), px(36)) };
            close.Click += delegate { form.Close(); };
            form.Controls.Add(close);
            form.AcceptButton = form.CancelButton = close;
            form.ClientSize = new Size(width, close.Bottom + px(18));
            form.Disposed += delegate { title.Dispose(); heading.Dispose(); form.Font.Dispose(); };
            return form;
        }
    }
}
