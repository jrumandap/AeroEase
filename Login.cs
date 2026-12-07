using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Npgsql;

namespace AeroEase
{
    public partial class Login : Form
    {
        private const string DbConnectionString = "Host=localhost;Port=5432;Database=aeroease_db;Username=postgres;Password=1234;";

        private readonly Color LeftPanelBg = Color.FromArgb(30, 46, 68);
        private readonly Color SurfaceWhite = Color.White;
        private readonly Color TextDark = Color.FromArgb(17, 24, 39);
        private readonly Color TextMuted = Color.FromArgb(107, 114, 128);
        private readonly Color AccentGold = Color.FromArgb(217, 155, 38);
        private readonly Color BorderLight = Color.FromArgb(229, 231, 235);

        private TextBox txtUsername;
        private TextBox txtPassword;
        private Panel leftPanel;
        private Panel rightPanel;
        private Image leftBgImage;

        public Login()
        {
            InitializeComponent();
            SetupForm();
            BuildUI();
        }

        private void SetupForm()
        {
            Text = "AeroEase - Login";
            Size = new Size(1366, 768);
            MinimumSize = new Size(960, 680);
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = SurfaceWhite;
            Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            FormClosed += (s, e) =>
            {
                if (leftBgImage != null)
                {
                    leftBgImage.Dispose();
                    leftBgImage = null;
                }
            };
        }

        private void BuildUI()
        {
            Controls.Clear();

            leftBgImage = LoadImageFile(@"image\1.png");

            leftPanel = CreateLeftBrandPanel();
            rightPanel = CreateRightLoginPanel();

            Resize += (s, e) => LayoutSplitPanels();
            Controls.AddRange(new Control[] { leftPanel, rightPanel });
            LayoutSplitPanels();
        }

        private void LayoutSplitPanels()
        {
            int halfWidth = ClientSize.Width / 2;
            leftPanel.SetBounds(0, 0, halfWidth, ClientSize.Height);
            rightPanel.SetBounds(halfWidth, 0, ClientSize.Width - halfWidth, ClientSize.Height);
            leftPanel.Invalidate();
        }

        private Image LoadImageFile(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            string[] candidates = new[]
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..", relativePath))
            };

            foreach (string candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    try
                    {
                        using (Image temp = Image.FromFile(candidate))
                        {
                            return new Bitmap(temp);
                        }
                    }
                    catch
                    {
                        return null;
                    }
                }
            }

            return null;
        }

        private static Rectangle GetCoverRectangle(Size imageSize, Rectangle targetRect)
        {
            if (imageSize.Width <= 0 || imageSize.Height <= 0 || targetRect.Width <= 0 || targetRect.Height <= 0)
                return targetRect;

            float scale = Math.Max(
                (float)targetRect.Width / imageSize.Width,
                (float)targetRect.Height / imageSize.Height
            );

            int drawWidth = (int)Math.Ceiling(imageSize.Width * scale);
            int drawHeight = (int)Math.Ceiling(imageSize.Height * scale);
            int drawX = targetRect.X + (targetRect.Width - drawWidth) / 2;
            int drawY = targetRect.Y + (targetRect.Height - drawHeight) / 2;

            return new Rectangle(drawX, drawY, drawWidth, drawHeight);
        }

        private Panel CreateLeftBrandPanel()
        {
            Panel panel = new Panel { BackColor = LeftPanelBg };

            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

                if (leftBgImage != null)
                {
                    Rectangle coverRect = GetCoverRectangle(leftBgImage.Size, panel.ClientRectangle);
                    e.Graphics.DrawImage(leftBgImage, coverRect);

                    using (LinearGradientBrush overlay = new LinearGradientBrush(
                        panel.ClientRectangle,
                        Color.FromArgb(205, 22, 34, 52),
                        Color.FromArgb(155, 30, 46, 68),
                        LinearGradientMode.Vertical))
                    {
                        e.Graphics.FillRectangle(overlay, panel.ClientRectangle);
                    }
                }
                else
                {
                    using (SolidBrush solid = new SolidBrush(LeftPanelBg))
                    {
                        e.Graphics.FillRectangle(solid, panel.ClientRectangle);
                    }
                }
            };

            Label logoBadge = new Label
            {
                Text = "✈",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 68, 98),
                Size = new Size(34, 34),
                Location = new Point(44, 36),
                TextAlign = ContentAlignment.MiddleCenter
            };
            MakeRounded(logoBadge, 8);

            Label brandTitle = new Label
            {
                Text = "AeroEase",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(86, 32)
            };

            Label brandTagline = new Label
            {
                Text = "YOUR JOURNEY, REDEFINED",
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 192, 208),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(87, 54)
            };

            Label eyebrow = new Label
            {
                Text = "WELCOME ABOARD",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AccentGold,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(46, 235)
            };

            Label headline = new Label
            {
                Text = "Your next journey\r\nstarts here.",
                Font = new Font("Segoe UI", 30F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(44, 262)
            };

            Label subcopy = new Label
            {
                Text = "Sign in to explore flights, manage reservations, and\r\naccess your AeroEase portal.",
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(215, 224, 235),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(46, 375)
            };

            Label footer = new Label
            {
                Text = "A smoother way to plan every journey.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(175, 188, 204),
                BackColor = Color.Transparent,
                AutoSize = true
            };

            panel.Resize += (s, e) => footer.Location = new Point(46, Math.Max(450, panel.Height - 45));

            panel.Controls.AddRange(new Control[]
            {
                logoBadge, brandTitle, brandTagline,
                eyebrow, headline, subcopy, footer
            });
            footer.Location = new Point(46, Math.Max(450, panel.Height - 45));
            return panel;
        }

        private Panel CreateRightLoginPanel()
        {
            Panel panel = new Panel { BackColor = SurfaceWhite };

            Panel formContainer = new Panel
            {
                Size = new Size(420, 440),
                BackColor = SurfaceWhite
            };

            Label eyebrow = new Label
            {
                Text = "AEROEASE ACCOUNT",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AccentGold,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            Label title = new Label
            {
                Text = "Welcome back",
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                ForeColor = TextDark,
                AutoSize = true,
                Location = new Point(0, 24)
            };

            Label subtitle = new Label
            {
                Text = "Enter your username and password.",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(0, 68)
            };

            Label lblUser = new Label
            {
                Text = "USERNAME",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(0, 112)
            };

            Panel userBoxWrap = CreateInputBox(out txtUsername, 420, 42);
            userBoxWrap.Location = new Point(0, 132);

            Label lblPass = new Label
            {
                Text = "PASSWORD",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(0, 188)
            };

            Panel passBoxWrap = CreatePasswordBox(out txtPassword, 420, 42);
            passBoxWrap.Location = new Point(0, 208);

            Button btnLogin = new Button
            {
                Text = "Login  →",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = TextDark,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(420, 44),
                Location = new Point(0, 272),
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            MakeRounded(btnLogin, 8);
            btnLogin.Click += BtnLogin_Click;

            txtUsername.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;

                if (string.IsNullOrEmpty(txtPassword.Text))
                {
                    txtPassword.Focus();
                    return;
                }

                if (!string.IsNullOrWhiteSpace(txtUsername.Text))
                    btnLogin.PerformClick();
            };

            txtPassword.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;

                if (string.IsNullOrWhiteSpace(txtUsername.Text))
                {
                    txtUsername.Focus();
                    return;
                }

                if (!string.IsNullOrEmpty(txtPassword.Text))
                    btnLogin.PerformClick();
            };

            LinkLabel lnkRegister = new LinkLabel
            {
                Text = "Don't have an account? Register here",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = TextMuted,
                ActiveLinkColor = AccentGold,
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            lnkRegister.Click += (s, e) =>
            {
                Register regForm = new Register();
                regForm.FormClosed += (sender2, args) => Close();
                regForm.Show();
                Hide();
            };

            LinkLabel lnkHome = new LinkLabel
            {
                Text = "Back to homepage",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                LinkBehavior = LinkBehavior.NeverUnderline,
                LinkColor = TextDark,
                ActiveLinkColor = AccentGold,
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            lnkHome.Click += (s, e) => OpenHome(null);

            formContainer.Controls.AddRange(new Control[]
            {
                eyebrow, title, subtitle,
                lblUser, userBoxWrap,
                lblPass, passBoxWrap,
                btnLogin, lnkRegister, lnkHome
            });

            lnkRegister.Location = new Point((formContainer.Width - lnkRegister.PreferredWidth) / 2, 332);
            lnkHome.Location = new Point((formContainer.Width - lnkHome.PreferredWidth) / 2, 362);

            panel.Resize += (s, e) =>
            {
                formContainer.Location = new Point(
                    Math.Max(24, (panel.Width - formContainer.Width) / 2),
                    Math.Max(24, (panel.Height - formContainer.Height) / 2)
                );
            };

            panel.Controls.Add(formContainer);
            formContainer.Location = new Point(
                Math.Max(24, (panel.Width - formContainer.Width) / 2),
                Math.Max(24, (panel.Height - formContainer.Height) / 2)
            );
            return panel;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.", "AeroEase Login",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string adminQuery = "SELECT password, role FROM admins WHERE username = @username LIMIT 1";
            string clientQuery = "SELECT password, role FROM clients WHERE username = @username LIMIT 1";

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(DbConnectionString))
                {
                    conn.Open();

                    string dbPassword = null;
                    string role = null;
                    bool found = false;

                    using (NpgsqlCommand adminCmd = new NpgsqlCommand(adminQuery, conn))
                    {
                        adminCmd.Parameters.AddWithValue("@username", username);
                        using (NpgsqlDataReader reader = adminCmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                found = true;
                                dbPassword = reader["password"] == DBNull.Value ? string.Empty : reader["password"].ToString();
                                role = reader["role"] == DBNull.Value ? "admin" : reader["role"].ToString();
                            }
                        }
                    }

                    if (!found)
                    {
                        using (NpgsqlCommand clientCmd = new NpgsqlCommand(clientQuery, conn))
                        {
                            clientCmd.Parameters.AddWithValue("@username", username);
                            using (NpgsqlDataReader reader = clientCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    found = true;
                                    dbPassword = reader["password"] == DBNull.Value ? string.Empty : reader["password"].ToString();
                                    role = reader["role"] == DBNull.Value ? "client" : reader["role"].ToString();
                                }
                            }
                        }
                    }

                    if (!found)
                    {
                        MessageBox.Show("No account found. Register first.", "AeroEase Login",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (password != dbPassword)
                    {
                        MessageBox.Show("Invalid password.", "AeroEase Login",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    if (string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase))
                    {
                        OpenAdmin(username);
                    }
                    else
                    {
                        OpenPassanger(username);
                    }
                }
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "AeroEase Login",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenAdmin(string username)
        {
            Admin adminForm = new Admin(username);
            adminForm.FormClosed += (s, e) => Close();
            adminForm.Show();
            Hide();
        }

        private void OpenPassanger(string username)
        {
            Passenger passangerForm = new Passenger(username);
            passangerForm.FormClosed += (s, e) => Close();
            passangerForm.Show();
            Hide();
        }

        private void OpenHome(string username)
        {
            Home homeForm = new Home(username);
            homeForm.FormClosed += (s, e) => Close();
            homeForm.Show();
            Hide();
        }

        private Panel CreateInputBox(out TextBox textBox, int width, int height)
        {
            Panel box = new Panel
            {
                Size = new Size(width, height),
                BackColor = SurfaceWhite
            };

            TextBox tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = TextDark,
                Location = new Point(12, 11),
                Width = width - 24
            };

            AttachBorderPaint(box);
            box.Controls.Add(tb);
            textBox = tb;
            return box;
        }

        private Panel CreatePasswordBox(out TextBox textBox, int width, int height)
        {
            Panel box = new Panel
            {
                Size = new Size(width, height),
                BackColor = SurfaceWhite
            };

            const int eyeBtnWidth = 36;
            TextBox tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = TextDark,
                UseSystemPasswordChar = true,
                Location = new Point(12, 11),
                Width = Math.Max(40, width - 12 - eyeBtnWidth)
            };

            Panel eyeBtn = new Panel
            {
                Size = new Size(eyeBtnWidth, height - 4),
                Location = new Point(width - eyeBtnWidth - 2, 2),
                BackColor = SurfaceWhite,
                Cursor = Cursors.Hand
            };

            eyeBtn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool isHidden = tb.UseSystemPasswordChar;
                DrawEyeIcon(e.Graphics, new Rectangle(7, 9, 22, 20), isHidden, TextMuted);
            };

            eyeBtn.Click += (s, e) =>
            {
                tb.UseSystemPasswordChar = !tb.UseSystemPasswordChar;
                eyeBtn.Invalidate();
            };

            AttachBorderPaint(box);
            box.Controls.AddRange(new Control[] { tb, eyeBtn });
            textBox = tb;
            return box;
        }

        private static void DrawEyeIcon(Graphics g, Rectangle bounds, bool hidden, Color color)
        {
            using (Pen pen = new Pen(color, 1.6F))
            {
                int cx = bounds.X + bounds.Width / 2;
                int cy = bounds.Y + bounds.Height / 2;
                int rx = 8;
                int ry = 5;

                Point pLeft = new Point(cx - rx, cy);
                Point pRight = new Point(cx + rx, cy);
                Point pTopControl1 = new Point(cx - rx / 2, cy - ry - 2);
                Point pTopControl2 = new Point(cx + rx / 2, cy - ry - 2);
                Point pBotControl1 = new Point(cx + rx / 2, cy + ry + 2);
                Point pBotControl2 = new Point(cx - rx / 2, cy + ry + 2);

                using (GraphicsPath eyePath = new GraphicsPath())
                {
                    eyePath.AddBezier(pLeft, pTopControl1, pTopControl2, pRight);
                    eyePath.AddBezier(pRight, pBotControl1, pBotControl2, pLeft);
                    g.DrawPath(pen, eyePath);
                }

                using (SolidBrush pupil = new SolidBrush(color))
                {
                    g.FillEllipse(pupil, cx - 2.2F, cy - 2.2F, 4.4F, 4.4F);
                }

                if (hidden)
                {
                    g.DrawLine(pen, cx - 7, cy + 5, cx + 7, cy - 5);
                }
            }
        }

        private void AttachBorderPaint(Panel box)
        {
            box.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen pen = new Pen(BorderLight, 1.5F))
                {
                    Rectangle r = box.ClientRectangle;
                    r.Width -= 1;
                    r.Height -= 1;
                    e.Graphics.DrawRectangle(pen, r);
                }
            };
        }

        private static void MakeRounded(Control ctrl, int radius)
        {
            void ApplyRegion()
            {
                if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
                using (GraphicsPath path = new GraphicsPath())
                {
                    int d = radius * 2;
                    Rectangle r = new Rectangle(0, 0, ctrl.Width, ctrl.Height);
                    path.AddArc(r.X, r.Y, d, d, 180, 90);
                    path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                    path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                    path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();
                    ctrl.Region = new Region(path);
                }
            }

            ctrl.SizeChanged += (s, e) => ApplyRegion();
            ApplyRegion();
        }
    }
}