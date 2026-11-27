using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Garage.Data;
using Garage.Logic;

namespace Garage.App
{
    public class LoginForm : Form
    {
        private TextBox _txtLogin;
        private TextBox _txtPassword;
        private Label _lblError;

        public LoginForm()
        {
            Text = "ПС «Автомобильный гараж» — Вход в систему";
            Size = new Size(450, 360);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(242, 244, 247);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            var card = new Panel
            {
                Location = new Point(25, 22),
                Size = new Size(385, 275),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblTitle = new Label
            {
                Text = "ПС «Автомобильный гараж»",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(18, 16),
                AutoSize = true
            };

            var lblSub = new Label
            {
                Text = "ГСК · вход (chairman или guard1, пароль 12345678)",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.DimGray,
                Location = new Point(18, 46),
                AutoSize = true
            };

            var lblL = new Label { Text = "Логин:", Font = new Font("Segoe UI", 10), Location = new Point(18, 78), AutoSize = true };
            _txtLogin = new TextBox { Text = "chairman", Font = new Font("Segoe UI", 11), Location = new Point(18, 100), Width = 345 };

            var lblP = new Label { Text = "Пароль:", Font = new Font("Segoe UI", 10), Location = new Point(18, 138), AutoSize = true };
            _txtPassword = new TextBox { Text = "12345678", PasswordChar = '●', Font = new Font("Segoe UI", 11), Location = new Point(18, 160), Width = 345 };

            _lblError = new Label
            {
                Text = "Неверный логин или пароль.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(197, 48, 48),
                Location = new Point(18, 194),
                AutoSize = true,
                Visible = false
            };

            var btnLogin = new Button
            {
                Text = "Войти",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.FromArgb(29, 95, 191),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(18, 220),
                Size = new Size(345, 38)
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += OnLoginClick;

            card.Controls.AddRange(new Control[] { lblTitle, lblSub, lblL, _txtLogin, lblP, _txtPassword, _lblError, btnLogin });
            Controls.Add(card);
            AcceptButton = btnLogin;
        }

        private void OnLoginClick(object sender, EventArgs e)
        {
            var login = (_txtLogin.Text ?? "").Trim();
            var pass = _txtPassword.Text ?? "";
            var user = GarageDbContext.Users.FirstOrDefault(u => u.Login == login && u.PasswordHash == pass);
            if (user == null)
            {
                _lblError.Text = "Неверный логин или пароль.";
                _lblError.Visible = true;
                return;
            }
            if (user.IsBlocked)
            {
                _lblError.Text = "Учётная запись заблокирована.";
                _lblError.Visible = true;
                return;
            }

            AppSession.CurrentUser = user;
            AppSession.AddAudit("users", "Вход в систему (" + user.Login + ")");
            Hide();
            var main = new MainForm();
            main.FormClosed += (s, args) => Close();
            main.Show();
        }
    }
}
