using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Npgsql;

namespace AeroEase
{
    public partial class Register : Form
    {
        private const string DbConnectionString = "Host=localhost;Port=5432;Database=aeroease_db;Username=postgres;Password=1234;";

        private readonly Color LeftPanelBg = Color.FromArgb(30, 46, 68);
        private readonly Color SurfaceWhite = Color.White;
        private readonly Color TextDark = Color.FromArgb(17, 24, 39);
        private readonly Color TextMuted = Color.FromArgb(107, 114, 128);
        private readonly Color AccentGold = Color.FromArgb(217, 155, 38);
        private readonly Color BorderLight = Color.FromArgb(229, 231, 235);

        private TextBox txtFirstName;
        private TextBox txtLastName;
        private TextBox txtUsername;
        private TextBox txtEmail;
        private TextBox txtContact;
        private TextBox txtPassword;
        private TextBox txtConfirmPassword;

        private Panel leftPanel;
        private Panel rightPanel;
        private Image leftBgImage;

        public Register()
        {
            InitializeComponent();
            SetupForm();
            BuildUI();
        }

        private void SetupForm()
        {
            Text = "AeroEase - Create Account";
            Size = new Size(1366, 768);
            MinimumSize = new Size(1000, 720);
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
            rightPanel = CreateRightRegisterPanel();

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
                Text = "JOIN AEROEASE",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AccentGold,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(46, 235)
            };

            Label headline = new Label
            {
                Text = "Make every journey\r\ncount.",
                Font = new Font("Segoe UI", 30F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(44, 262)
            };

            Label subcopy = new Label
            {
                Text = "Create your passanger account and start planning\r\nyour next trip.",
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(215, 224, 235),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(46, 375)
            };

            Label footer = new Label
            {
                Text = "Your journey. Your destination. Your AeroEase.",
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

        private Panel CreateRightRegisterPanel()
        {
            Panel panel = new Panel
            {
                BackColor = SurfaceWhite,
                AutoScroll = true
            };

            const int colWidth = 225;
            const int gap = 16;
            const int totalWidth = (colWidth * 2) + gap;

            Panel formContainer = new Panel
            {
                Size = new Size(totalWidth, 560),
                BackColor = SurfaceWhite
            };

            Label eyebrow = new Label
            {
                Text = "GET STARTED",
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = AccentGold,
                AutoSize = true,
                Location = new Point(0, 0)
            };

            Label title = new Label
            {
                Text = "Create account",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = TextDark,
                AutoSize = true,
                Location = new Point(0, 22)
            };

            Label subtitle = new Label
            {
                Text = "Complete the form to register.",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(0, 62)
            };

            AddLetterField(formContainer, "FIRST NAME", 0, 98, colWidth, out txtFirstName);
            AddLetterField(formContainer, "LAST NAME", colWidth + gap, 98, colWidth, out txtLastName);
            AddStandardField(formContainer, "USERNAME", 0, 166, colWidth, out txtUsername);
            AddStandardField(formContainer, "EMAIL", colWidth + gap, 166, colWidth, out txtEmail);
            AddPhoneField(formContainer, "CONTACT NUMBER", 0, 234, colWidth, out txtContact);
            AddPasswordField(formContainer, "PASSWORD", colWidth + gap, 234, colWidth, out txtPassword);
            AddPasswordField(formContainer, "CONFIRM PASSWORD", 0, 302, totalWidth, out txtConfirmPassword);

            Button btnCreate = new Button
            {
                Text = "Create Account  →",
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = TextDark,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(totalWidth, 42),
                Location = new Point(0, 382),
                Cursor = Cursors.Hand
            };
            btnCreate.FlatAppearance.BorderSize = 0;
            MakeRounded(btnCreate, 8);
            btnCreate.Click += BtnCreate_Click;

            AttachEnterFlow(txtFirstName, txtLastName, btnCreate);
            AttachEnterFlow(txtLastName, txtUsername, btnCreate);
            AttachEnterFlow(txtUsername, txtEmail, btnCreate);
            AttachEnterFlow(txtEmail, txtContact, btnCreate);
            AttachEnterFlow(txtContact, txtPassword, btnCreate);
            AttachEnterFlow(txtPassword, txtConfirmPassword, btnCreate);
            AttachEnterFlow(txtConfirmPassword, null, btnCreate);

            LinkLabel lnkLogin = new LinkLabel
            {
                Text = "Already registered? Login",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                LinkBehavior = LinkBehavior.HoverUnderline,
                LinkColor = TextMuted,
                ActiveLinkColor = AccentGold,
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            lnkLogin.Click += (s, e) => OpenLogin();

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
            lnkHome.Click += (s, e) =>
            {
                Home homeForm = new Home();
                homeForm.FormClosed += (sender2, args) => Close();
                homeForm.Show();
                Hide();
            };

            formContainer.Controls.AddRange(new Control[]
            {
                eyebrow, title, subtitle, btnCreate, lnkLogin, lnkHome
            });
            lnkLogin.Location = new Point((formContainer.Width - lnkLogin.PreferredWidth) / 2, 438);
            lnkHome.Location = new Point((formContainer.Width - lnkHome.PreferredWidth) / 2, 466);

            panel.Resize += (s, e) =>
            {
                formContainer.Location = new Point(
                    Math.Max(20, (panel.Width - formContainer.Width) / 2),
                    Math.Max(20, (panel.Height - formContainer.Height) / 2)
                );
            };

            panel.Controls.Add(formContainer);
            formContainer.Location = new Point(
                Math.Max(20, (panel.Width - formContainer.Width) / 2),
                Math.Max(20, (panel.Height - formContainer.Height) / 2)
            );
            return panel;
        }

        private void AttachEnterFlow(TextBox currentBox, TextBox nextBox, Button submitButton)
        {
            currentBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode != Keys.Enter) return;
                e.SuppressKeyPress = true;

                if (nextBox != null && string.IsNullOrEmpty(nextBox.Text))
                {
                    nextBox.Focus();
                    return;
                }

                if (HasRequiredFieldsFilled())
                {
                    submitButton.PerformClick();
                }
                else if (nextBox != null)
                {
                    nextBox.Focus();
                }
            };
        }

        private bool HasRequiredFieldsFilled()
        {
            return !string.IsNullOrWhiteSpace(txtFirstName.Text) &&
                   !string.IsNullOrWhiteSpace(txtLastName.Text) &&
                   !string.IsNullOrWhiteSpace(txtUsername.Text) &&
                   !string.IsNullOrWhiteSpace(txtEmail.Text) &&
                   !string.IsNullOrEmpty(txtPassword.Text) &&
                   !string.IsNullOrEmpty(txtConfirmPassword.Text);
        }

        private void AddStandardField(Control parent, string labelText, int x, int y, int width, out TextBox textBox)
        {
            Label lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(x, y)
            };

            Panel box = new Panel
            {
                Location = new Point(x, y + 18),
                Size = new Size(width, 38),
                BackColor = SurfaceWhite
            };

            TextBox tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = TextDark,
                Location = new Point(10, 9),
                Width = width - 20
            };

            AttachBorderPaint(box);
            box.Controls.Add(tb);
            parent.Controls.AddRange(new Control[] { lbl, box });
            textBox = tb;
        }

        private void AddLetterField(Control parent, string labelText, int x, int y, int width, out TextBox textBox)
        {
            Label lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(x, y)
            };

            Panel box = new Panel
            {
                Location = new Point(x, y + 18),
                Size = new Size(width, 38),
                BackColor = SurfaceWhite
            };

            TextBox tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = TextDark,
                Location = new Point(10, 9),
                Width = width - 20
            };

            tb.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsLetter(e.KeyChar) && e.KeyChar != ' ')
                {
                    e.Handled = true;
                }
            };

            tb.TextChanged += (s, e) =>
            {
                int selStart = tb.SelectionStart;
                string cleaned = FilterLettersOnly(tb.Text);
                if (cleaned != tb.Text)
                {
                    tb.Text = cleaned;
                    tb.SelectionStart = Math.Min(selStart, tb.Text.Length);
                }
            };

            AttachBorderPaint(box);
            box.Controls.Add(tb);
            parent.Controls.AddRange(new Control[] { lbl, box });
            textBox = tb;
        }

        private void AddPhoneField(Control parent, string labelText, int x, int y, int width, out TextBox digitsBox)
        {
            Label lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(x, y)
            };

            Panel box = new Panel
            {
                Location = new Point(x, y + 18),
                Size = new Size(width, 38),
                BackColor = SurfaceWhite
            };

            Label prefixLbl = new Label
            {
                Text = "+639 -",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = TextDark,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(10, 9)
            };

            int digitsX = 64;
            TextBox tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = TextDark,
                MaxLength = 9,
                Location = new Point(digitsX, 9),
                Width = Math.Max(40, width - digitsX - 10)
            };

            tb.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };

            tb.TextChanged += (s, e) =>
            {
                int selStart = tb.SelectionStart;
                string cleaned = FilterDigitsOnly(tb.Text);
                if (cleaned.Length > 9)
                {
                    cleaned = cleaned.Substring(0, 9);
                }
                if (cleaned != tb.Text)
                {
                    tb.Text = cleaned;
                    tb.SelectionStart = Math.Min(selStart, tb.Text.Length);
                }
            };

            AttachBorderPaint(box);
            box.Controls.AddRange(new Control[] { prefixLbl, tb });
            parent.Controls.AddRange(new Control[] { lbl, box });
            digitsBox = tb;
        }

        private void AddPasswordField(Control parent, string labelText, int x, int y, int width, out TextBox textBox)
        {
            Label lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(x, y)
            };

            Panel box = new Panel
            {
                Location = new Point(x, y + 18),
                Size = new Size(width, 38),
                BackColor = SurfaceWhite
            };

            const int eyeBtnWidth = 34;
            TextBox tb = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = TextDark,
                UseSystemPasswordChar = true,
                Location = new Point(10, 9),
                Width = Math.Max(40, width - 10 - eyeBtnWidth)
            };

            Panel eyeBtn = new Panel
            {
                Size = new Size(eyeBtnWidth, 34),
                Location = new Point(width - eyeBtnWidth - 2, 2),
                BackColor = SurfaceWhite,
                Cursor = Cursors.Hand
            };

            eyeBtn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                bool isHidden = tb.UseSystemPasswordChar;
                DrawEyeIcon(e.Graphics, new Rectangle(6, 7, 22, 20), isHidden, TextMuted);
            };

            eyeBtn.Click += (s, e) =>
            {
                tb.UseSystemPasswordChar = !tb.UseSystemPasswordChar;
                eyeBtn.Invalidate();
            };

            AttachBorderPaint(box);
            box.Controls.AddRange(new Control[] { tb, eyeBtn });
            parent.Controls.AddRange(new Control[] { lbl, box });
            textBox = tb;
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

        private static string FilterLettersOnly(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            StringBuilder sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (char.IsLetter(c) || c == ' ')
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static string FilterDigitsOnly(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            StringBuilder sb = new StringBuilder(input.Length);
            for (int i = 0; i < input.Length; i++)
            {
                char c = input[i];
                if (char.IsDigit(c))
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            string firstName = FilterLettersOnly(txtFirstName.Text).Trim();
            string lastName = FilterLettersOnly(txtLastName.Text).Trim();
            string username = txtUsername.Text.Trim();
            string email = txtEmail.Text.Trim();
            string contactDigits = FilterDigitsOnly(txtContact.Text).Trim();
            string password = txtPassword.Text;

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please fill out all required fields.", "AeroEase Register",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!string.IsNullOrEmpty(contactDigits) && contactDigits.Length != 9)
            {
                MessageBox.Show("Please enter all 9 remaining digits after +639.", "AeroEase Register",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (password != txtConfirmPassword.Text)
            {
                MessageBox.Show("Password and Confirm Password do not match.", "AeroEase Register",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string contactNumber = string.IsNullOrEmpty(contactDigits) ? null : "+639" + contactDigits;
            string role = "client";

            string insertSql = @"INSERT INTO clients
                (first_name, last_name, username, email, contact_number, password, role)
                VALUES (@first_name, @last_name, @username, @email, @contact_number, @password, @role)";

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(DbConnectionString))
                {
                    conn.Open();
                    using (NpgsqlCommand cmd = new NpgsqlCommand(insertSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@first_name", firstName);
                        cmd.Parameters.AddWithValue("@last_name", lastName);
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@contact_number", contactNumber == null ? (object)DBNull.Value : contactNumber);
                        cmd.Parameters.AddWithValue("@password", password);
                        cmd.Parameters.AddWithValue("@role", role);

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(
                    $"Client account created for {firstName} {lastName}! Please log in to continue.",
                    "AeroEase Register",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                OpenLogin();
            }
            catch (NpgsqlException ex)
            {
                MessageBox.Show("Database error: " + ex.Message, "AeroEase Register",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenLogin()
        {
            Login loginForm = new Login();
            loginForm.FormClosed += (s, e) => Close();
            loginForm.Show();
            Hide();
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