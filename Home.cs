using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace AeroEase
{
    public partial class Home : Form
    {
        private readonly Color BgLight = Color.FromArgb(244, 247, 250);
        private readonly Color SurfaceWhite = Color.White;
        private readonly Color TextDark = Color.FromArgb(15, 23, 42);
        private readonly Color TextMuted = Color.FromArgb(100, 116, 139);
        private readonly Color AccentGold = Color.FromArgb(217, 155, 38);
        private readonly Color NavyDark = Color.FromArgb(15, 35, 75);
        private readonly Color BorderLight = Color.FromArgb(226, 232, 240);

        private Panel mainScrollPanel;
        private FlowLayoutPanel contentStack;
        private Panel destinationsSection;
        private Panel servicesSection;
        private Image heroImage;
        private string currentUser;

        private Timer scrollTimer;
        private double targetScrollY;
        private double currentScrollY;
        private bool programmaticScroll;

        private sealed class ButtonRevealState
        {
            public Color BaseColor;
            public Color RevealColor;
            public Color GlowColor;
            public double HoverT;
            public double HoverGoal;
            public double RevealT;
            public bool Revealing;
            public Action OnComplete;
            public Timer Ticker;
        }

        public Home() : this(null) { }

        public Home(string loggedInUser)
        {
            currentUser = loggedInUser;
            InitializeComponent();
            SetupForm();
            BuildUI();
            SetupSmoothScroll();
        }

        private static void SetDoubleBuffered(Control ctrl)
        {
            typeof(Control).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.SetValue(ctrl, true, null);
        }

        private void SetupForm()
        {
            Text = "AeroEase";
            Size = new Size(1366, 768);
            MinimumSize = new Size(1024, 700);
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgLight;
            Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            FormClosed += (s, e) =>
            {
                if (scrollTimer != null)
                {
                    scrollTimer.Stop();
                    scrollTimer.Dispose();
                    scrollTimer = null;
                }
                if (heroImage != null)
                {
                    heroImage.Dispose();
                    heroImage = null;
                }
            };
        }

        private void SetupSmoothScroll()
        {
            scrollTimer = new Timer { Interval = 15 };
            scrollTimer.Tick += (s, e) =>
            {
                if (mainScrollPanel == null || contentStack == null)
                {
                    scrollTimer.Stop();
                    return;
                }

                int maxScroll = Math.Max(0, contentStack.Height - mainScrollPanel.ClientSize.Height);
                targetScrollY = Math.Max(0, Math.Min(targetScrollY, maxScroll));

                double diff = targetScrollY - currentScrollY;
                if (Math.Abs(diff) < 0.8)
                {
                    currentScrollY = targetScrollY;
                    ApplyScrollPosition((int)Math.Round(currentScrollY));
                    scrollTimer.Stop();
                    return;
                }

                currentScrollY += diff * 0.22;
                ApplyScrollPosition((int)Math.Round(currentScrollY));
            };

            AttachWheelHook(mainScrollPanel);
        }

        private void AttachWheelHook(Control root)
        {
            root.MouseWheel += OnSmoothMouseWheel;
            foreach (Control child in root.Controls)
                AttachWheelHook(child);
        }

        private void OnSmoothMouseWheel(object sender, MouseEventArgs e)
        {
            if (mainScrollPanel == null || contentStack == null) return;
            if (!(e is HandledMouseEventArgs hme)) return;

            hme.Handled = true;
            int maxScroll = Math.Max(0, contentStack.Height - mainScrollPanel.ClientSize.Height);
            if (maxScroll <= 0) return;

            if (!scrollTimer.Enabled)
                currentScrollY = -mainScrollPanel.AutoScrollPosition.Y;

            targetScrollY -= (e.Delta / 120.0) * SystemInformation.MouseWheelScrollLines * 28.0;
            targetScrollY = Math.Max(0, Math.Min(targetScrollY, maxScroll));

            if (!scrollTimer.Enabled)
                scrollTimer.Start();
        }

        private void ApplyScrollPosition(int y)
        {
            if (mainScrollPanel == null) return;
            programmaticScroll = true;
            mainScrollPanel.AutoScrollPosition = new Point(0, Math.Max(0, y));
            programmaticScroll = false;
        }

        private void BuildUI()
        {
            Controls.Clear();
            heroImage = LoadImageFile(@"image\bg.png");

            Panel navBar = CreateNavBar();
            Controls.Add(navBar);

            mainScrollPanel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BgLight };
            SetDoubleBuffered(mainScrollPanel);
            mainScrollPanel.Scroll += (s, e) =>
            {
                if (!programmaticScroll && e.ScrollOrientation == ScrollOrientation.VerticalScroll)
                {
                    currentScrollY = e.NewValue;
                    targetScrollY = e.NewValue;
                }
            };
            Controls.Add(mainScrollPanel);
            mainScrollPanel.BringToFront();

            int initialWidth = mainScrollPanel.ClientSize.Width > 0 ? mainScrollPanel.ClientSize.Width : ClientSize.Width;

            contentStack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(0, 0),
                Width = initialWidth,
                BackColor = BgLight
            };
            SetDoubleBuffered(contentStack);

            Panel heroSection = CreateHeroSection(initialWidth);
            destinationsSection = CreateDestinationsSection(initialWidth);
            servicesSection = CreateServicesSection(initialWidth);
            Panel perksSection = CreatePerksSection(initialWidth);
            Panel travelInfoSection = CreateTravelInfoSection(initialWidth);
            Panel ctaSection = CreateCtaSection(initialWidth);
            Panel footerSection = CreateFooterSection(initialWidth);

            var sections = new[] { heroSection, destinationsSection, servicesSection, perksSection, travelInfoSection, ctaSection, footerSection };
            foreach (var sec in sections) SetDoubleBuffered(sec);

            void SyncSectionWidths()
            {
                int w = mainScrollPanel.ClientSize.Width > 0 ? mainScrollPanel.ClientSize.Width : ClientSize.Width;
                if (w <= 0 || contentStack.Width == w) return;
                contentStack.SuspendLayout();
                contentStack.Width = w;
                foreach (var sec in sections) sec.Width = w;
                contentStack.ResumeLayout(true);
                heroSection.Invalidate();
            }

            mainScrollPanel.Resize += (s, e) => SyncSectionWidths();
            Shown += (s, e) => SyncSectionWidths();

            contentStack.Controls.AddRange(sections);
            mainScrollPanel.Controls.Add(contentStack);
        }

        private void NavigateToForm(Form form)
        {
            form.FormClosed += (sender2, args) => Close();
            form.Show();
            Hide();
        }

        private void ScrollToSection(Panel target)
        {
            if (mainScrollPanel == null || contentStack == null) return;
            mainScrollPanel.Visible = true;

            int desiredY = 0;
            if (target != null)
            {
                int y = 0;
                foreach (Control c in contentStack.Controls)
                {
                    if (c == target) break;
                    y += c.Height + c.Margin.Vertical;
                }
                desiredY = y;
            }

            int maxScroll = Math.Max(0, contentStack.Height - mainScrollPanel.ClientSize.Height);
            targetScrollY = Math.Max(0, Math.Min(desiredY, maxScroll));
            currentScrollY = -mainScrollPanel.AutoScrollPosition.Y;
            if (scrollTimer != null && !scrollTimer.Enabled)
                scrollTimer.Start();
        }

        private static double EaseOutBack(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            const double c1 = 1.70158;
            const double c3 = c1 + 1.0;
            return 1.0 + c3 * Math.Pow(t - 1.0, 3.0) + c1 * Math.Pow(t - 1.0, 2.0);
        }

        private static double EaseOutCubic(double t)
        {
            t = Math.Max(0.0, Math.Min(1.0, t));
            return 1.0 - Math.Pow(1.0 - t, 3.0);
        }

        private void StartButtonTicker(Button btn, ButtonRevealState state)
        {
            if (state.Ticker != null) return;

            state.Ticker = new Timer { Interval = 15 };
            state.Ticker.Tick += (s, e) =>
            {
                bool running = false;

                double hDiff = state.HoverGoal - state.HoverT;
                if (Math.Abs(hDiff) > 0.015)
                {
                    state.HoverT += hDiff * 0.25;
                    running = true;
                }
                else
                {
                    state.HoverT = state.HoverGoal;
                }

                if (state.Revealing)
                {
                    state.RevealT = Math.Min(1.0, state.RevealT + 0.085);
                    running = true;
                    if (state.RevealT >= 1.0)
                    {
                        state.Revealing = false;
                        state.RevealT = 0.0;
                        Action act = state.OnComplete;
                        state.OnComplete = null;
                        btn.Invalidate();
                        act?.Invoke();
                        return;
                    }
                }

                btn.Invalidate();

                if (!running)
                {
                    state.Ticker.Stop();
                    state.Ticker.Dispose();
                    state.Ticker = null;
                }
            };
            state.Ticker.Start();
        }

        private Button MakePopRevealButton(string text, Font font, Color foreColor, Color baseColor, Color revealColor, Color glowColor, Size size, Point loc, int radius, Action onClick)
        {
            Button btn = new Button
            {
                Text = text,
                Font = font,
                ForeColor = foreColor,
                BackColor = baseColor,
                FlatStyle = FlatStyle.Flat,
                Size = size,
                Location = loc,
                Cursor = Cursors.Hand
            };
            SetDoubleBuffered(btn);
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = baseColor;
            btn.FlatAppearance.MouseDownBackColor = baseColor;
            MakeRounded(btn, radius);

            ButtonRevealState state = new ButtonRevealState
            {
                BaseColor = baseColor,
                RevealColor = revealColor,
                GlowColor = glowColor,
                HoverT = 0.0,
                HoverGoal = 0.0,
                RevealT = 0.0,
                Revealing = false,
                OnComplete = onClick
            };
            btn.Tag = state;

            btn.MouseEnter += (s, e) =>
            {
                state.HoverGoal = 1.0;
                StartButtonTicker(btn, state);
            };

            btn.MouseLeave += (s, e) =>
            {
                state.HoverGoal = 0.0;
                StartButtonTicker(btn, state);
            };

            btn.Click += (s, e) =>
            {
                state.HoverGoal = 1.0;
                state.Revealing = true;
                state.RevealT = 0.04;
                state.OnComplete = onClick;
                StartButtonTicker(btn, state);
            };

            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                Rectangle rect = btn.ClientRectangle;
                using (SolidBrush baseBrush = new SolidBrush(state.BaseColor))
                    e.Graphics.FillRectangle(baseBrush, rect);

                double hEase = EaseOutCubic(state.HoverT);
                if (hEase > 0.01)
                {
                    int w = (int)Math.Ceiling(rect.Width * (0.35 + 0.65 * hEase));
                    int h = (int)Math.Ceiling(rect.Height * (0.35 + 0.65 * hEase));
                    int x = rect.X + (rect.Width - w) / 2;
                    int y = rect.Y + (rect.Height - h) / 2;
                    int alpha = Math.Min(255, (int)(225 * hEase));

                    using (SolidBrush revBrush = new SolidBrush(Color.FromArgb(alpha, state.RevealColor)))
                    using (GraphicsPath revPath = RoundedPath(new Rectangle(x, y, w, h), Math.Max(4, radius)))
                        e.Graphics.FillPath(revBrush, revPath);
                }

                if (state.Revealing && state.RevealT > 0.0)
                {
                    double pop = EaseOutBack(state.RevealT);
                    double fade = 1.0 - EaseOutCubic(state.RevealT);

                    float scale = 0.72f + 0.42f * (float)Math.Max(0.0, pop);
                    float boxW = rect.Width * scale;
                    float boxH = rect.Height * scale;
                    float boxX = rect.X + (rect.Width - boxW) / 2f;
                    float boxY = rect.Y + (rect.Height - boxH) / 2f;

                    int glowAlpha = Math.Max(0, Math.Min(210, (int)(210 * fade)));
                    if (glowAlpha > 0)
                    {
                        using (Pen glowPen = new Pen(Color.FromArgb(glowAlpha, state.GlowColor), 2.5F))
                        using (GraphicsPath popPath = RoundedPath(new Rectangle(
                            (int)Math.Round(boxX),
                            (int)Math.Round(boxY),
                            Math.Max(8, (int)Math.Round(boxW)),
                            Math.Max(8, (int)Math.Round(boxH))
                        ), Math.Max(5, radius)))
                        {
                            e.Graphics.DrawPath(glowPen, popPath);
                        }
                    }
                }

                using (SolidBrush txtBrush = new SolidBrush(btn.ForeColor))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    e.Graphics.DrawString(btn.Text, btn.Font, txtBrush, new RectangleF(0, 0, rect.Width, rect.Height), sf);
            };

            return btn;
        }

        private Label MakeLabel(string text, float size, FontStyle style, Color foreColor, Point loc, Color? backColor = null)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, style),
                ForeColor = foreColor,
                BackColor = backColor ?? Color.Transparent,
                AutoSize = true,
                Location = loc
            };
        }

        private TableLayoutPanel MakeGrid(int cols, int rows, Point loc, Size size, float colPct, float rowPct)
        {
            TableLayoutPanel grid = new TableLayoutPanel
            {
                ColumnCount = cols,
                RowCount = rows,
                Location = loc,
                Size = size,
                BackColor = Color.Transparent
            };
            SetDoubleBuffered(grid);
            for (int c = 0; c < cols; c++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, colPct));
            for (int r = 0; r < rows; r++) grid.RowStyles.Add(new RowStyle(SizeType.Percent, rowPct));
            return grid;
        }

        private Panel CreateNavBar()
        {
            Panel nav = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = SurfaceWhite,
                Padding = new Padding(48, 0, 48, 0)
            };
            SetDoubleBuffered(nav);

            nav.Paint += (s, e) =>
            {
                using (Pen border = new Pen(BorderLight, 1F))
                    e.Graphics.DrawLine(border, 0, nav.Height - 1, nav.Width, nav.Height - 1);
            };

            Label logoBadge = new Label
            {
                Text = "✈",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 204, 21),
                BackColor = NavyDark,
                Size = new Size(42, 42),
                Location = new Point(48, 17),
                TextAlign = ContentAlignment.MiddleCenter
            };
            MakeRounded(logoBadge, 10);

            Label brandName = MakeLabel("AeroEase", 16F, FontStyle.Bold, TextDark, new Point(98, 14), SurfaceWhite);
            Label brandTagline = MakeLabel("Every Flight, A Better Experience", 9F, FontStyle.Regular, TextMuted, new Point(99, 47), SurfaceWhite);

            LinkLabel lnkHome = CreateNavLink("Home");
            LinkLabel lnkDestinations = CreateNavLink("Destinations");
            LinkLabel lnkServices = CreateNavLink("Services");

            Label lblAuthStatus = MakeLabel(
                string.IsNullOrWhiteSpace(currentUser) ? "" : $"Hi, {currentUser}",
                9F, FontStyle.Bold, AccentGold, Point.Empty, SurfaceWhite
            );

            Button btnLogin = MakePopRevealButton(
                "Login", new Font("Segoe UI", 9.5F, FontStyle.Bold), TextDark,
                Color.FromArgb(241, 245, 249), Color.FromArgb(224, 232, 242), AccentGold,
                new Size(78, 38), Point.Empty, 8,
                () => NavigateToForm(new Login())
            );
            btnLogin.FlatAppearance.BorderColor = BorderLight;
            btnLogin.FlatAppearance.BorderSize = 1;

            Button btnRegister = MakePopRevealButton(
                "Register", new Font("Segoe UI", 9.5F, FontStyle.Bold), SurfaceWhite,
                NavyDark, Color.FromArgb(30, 62, 122), Color.FromArgb(250, 204, 21),
                new Size(94, 38), Point.Empty, 8,
                () => NavigateToForm(new Register())
            );

            lnkHome.Click += (s, e) => ScrollToSection(null);
            lnkDestinations.Click += (s, e) => ScrollToSection(destinationsSection);
            lnkServices.Click += (s, e) => ScrollToSection(servicesSection);

            void LayoutNavItems()
            {
                int rightX = nav.Width - 48;
                btnRegister.Location = new Point(rightX - btnRegister.Width, 19);
                btnLogin.Location = new Point(btnRegister.Left - btnLogin.Width - 10, 19);
                lblAuthStatus.Location = new Point(Math.Max(240, btnLogin.Left - lblAuthStatus.PreferredWidth - 16), 28);

                int centerX = nav.Width / 2;
                lnkHome.Location = new Point(centerX - 125, 27);
                lnkDestinations.Location = new Point(centerX - 52, 27);
                lnkServices.Location = new Point(centerX + 55, 27);
            }

            nav.Resize += (s, e) => LayoutNavItems();
            nav.Controls.AddRange(new Control[]
            {
                logoBadge, brandName, brandTagline,
                lnkHome, lnkDestinations, lnkServices,
                lblAuthStatus, btnLogin, btnRegister
            });
            LayoutNavItems();
            return nav;
        }

        private LinkLabel CreateNavLink(string text)
        {
            LinkLabel link = new LinkLabel
            {
                Text = text,
                AutoSize = true,
                LinkBehavior = LinkBehavior.NeverUnderline,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                LinkColor = TextDark,
                ActiveLinkColor = AccentGold,
                VisitedLinkColor = TextDark,
                Cursor = Cursors.Hand
            };
            link.MouseEnter += (s, e) => link.LinkColor = AccentGold;
            link.MouseLeave += (s, e) => link.LinkColor = TextDark;
            return link;
        }

        private static Rectangle GetCoverRectangle(Size imageSize, Rectangle targetRect)
        {
            if (imageSize.Width <= 0 || imageSize.Height <= 0 || targetRect.Width <= 0 || targetRect.Height <= 0)
                return targetRect;

            float scale = Math.Max((float)targetRect.Width / imageSize.Width, (float)targetRect.Height / imageSize.Height);
            int drawWidth = (int)Math.Ceiling(imageSize.Width * scale);
            int drawHeight = (int)Math.Ceiling(imageSize.Height * scale);
            int drawX = targetRect.X + (targetRect.Width - drawWidth) / 2;
            int drawY = targetRect.Y + (targetRect.Height - drawHeight) / 2;

            return new Rectangle(drawX, drawY, drawWidth, drawHeight);
        }

        private Panel CreateHeroSection(int width)
        {
            Panel hero = new Panel { Width = width, Height = 500, Margin = new Padding(0), BackColor = NavyDark };

            hero.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

                if (heroImage != null)
                {
                    e.Graphics.DrawImage(heroImage, GetCoverRectangle(heroImage.Size, hero.ClientRectangle));
                    using (LinearGradientBrush overlay = new LinearGradientBrush(
                        hero.ClientRectangle, Color.FromArgb(215, 15, 23, 42), Color.FromArgb(110, 15, 35, 75), LinearGradientMode.Horizontal))
                        e.Graphics.FillRectangle(overlay, hero.ClientRectangle);
                }
                else
                {
                    using (LinearGradientBrush brush = new LinearGradientBrush(
                        hero.ClientRectangle, NavyDark, Color.FromArgb(51, 92, 138), LinearGradientMode.Horizontal))
                        e.Graphics.FillRectangle(brush, hero.ClientRectangle);
                }
            };

            Label eyebrow = MakeLabel("A BETTER WAY TO TRAVEL", 9.5F, FontStyle.Bold, Color.FromArgb(250, 204, 21), new Point(90, 98));
            Label headline = MakeLabel("Discover the world.\r\nTravel with ease.", 36F, FontStyle.Bold, SurfaceWhite, new Point(88, 130));
            Label subcopy = MakeLabel(
                "Search flights, reserve your preferred seat, manage your booking,\r\nand explore top destinations effortlessly with AeroEase.",
                10.5F, FontStyle.Regular, Color.FromArgb(226, 232, 240), new Point(90, 260)
            );

            Button btnPrimary = MakePopRevealButton(
                "Explore Destinations  →", new Font("Segoe UI", 10F, FontStyle.Bold), SurfaceWhite,
                AccentGold, Color.FromArgb(240, 178, 56), Color.FromArgb(255, 230, 128),
                new Size(195, 44), new Point(90, 326), 8,
                () => ScrollToSection(destinationsSection)
            );

            Button btnSecondary = MakePopRevealButton(
                "View Services", new Font("Segoe UI", 10F, FontStyle.Bold), SurfaceWhite,
                Color.FromArgb(30, 41, 59), Color.FromArgb(55, 75, 108), Color.FromArgb(250, 204, 21),
                new Size(138, 44), new Point(298, 326), 8,
                () => ScrollToSection(servicesSection)
            );
            btnSecondary.FlatAppearance.BorderColor = Color.FromArgb(148, 163, 184);
            btnSecondary.FlatAppearance.BorderSize = 1;

            Label lblHighlights = MakeLabel("✓  Schedule      ✓  Digital Tickets      ✓  Destination", 9F, FontStyle.Bold, Color.FromArgb(241, 245, 249), new Point(90, 400));

            hero.Controls.AddRange(new Control[] { eyebrow, headline, subcopy, btnPrimary, btnSecondary, lblHighlights });
            return hero;
        }

        private Image LoadImageFile(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return null;

            string[] candidates =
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
                            return new Bitmap(temp);
                    }
                    catch { return null; }
                }
            }
            return null;
        }

        private Panel CreateDestinationsSection(int width)
        {
            int sideMargin = 90;
            Panel section = new Panel
            {
                Width = width,
                Height = 940,
                Padding = new Padding(sideMargin, 36, sideMargin, 36),
                BackColor = BgLight
            };

            Label eyebrow = MakeLabel("EXPLORE SOMEWHERE NEW", 8.5F, FontStyle.Bold, AccentGold, new Point(sideMargin, 34), BgLight);
            Label title = MakeLabel("Popular destinations", 22F, FontStyle.Bold, TextDark, new Point(sideMargin - 2, 56), BgLight);

            var famousPlaces = FamousPlace.GetPlaces();
            TableLayoutPanel grid = MakeGrid(4, 3, new Point(sideMargin, 106), new Size(Math.Max(640, width - (sideMargin * 2)), 785), 25F, 33.33F);

            for (int i = 0; i < famousPlaces.Count; i++)
            {
                FamousPlaceItem place = famousPlaces[i];
                Panel card = CreateDestinationCard(place.Name, place.Tagline, LoadImageFile(place.ImagePath), place.GradientTop, place.GradientBottom);
                int row = i / 4, col = i % 4;
                card.Margin = new Padding(col == 0 ? 0 : 8, row == 0 ? 0 : 8, col == 3 ? 0 : 8, row == 2 ? 0 : 8);
                grid.Controls.Add(card, col, row);
            }

            section.Resize += (s, e) => grid.Width = Math.Max(640, section.Width - (sideMargin * 2));
            section.Controls.AddRange(new Control[] { eyebrow, title, grid });
            return section;
        }

        private Panel CreateDestinationCard(string placeName, string tagline, Image destImage, Color gTop, Color gBot)
        {
            Color borderCurrent = BorderLight;
            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = SurfaceWhite, Cursor = Cursors.Hand };
            SetDoubleBuffered(card);
            MakeRounded(card, 14);

            card.Paint += (s, e) =>
            {
                if (destImage == null)
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(card.ClientRectangle, gTop, gBot, LinearGradientMode.Vertical))
                        e.Graphics.FillRectangle(bg, card.ClientRectangle);
                }

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen borderPen = new Pen(borderCurrent, 1.5F))
                {
                    Rectangle rect = card.ClientRectangle;
                    rect.Width -= 1;
                    rect.Height -= 1;
                    e.Graphics.DrawRectangle(borderPen, rect);
                }
            };

            Panel footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = SurfaceWhite,
                Padding = new Padding(14, 8, 14, 8)
            };
            SetDoubleBuffered(footer);

            Label lblCity = new Label
            {
                Text = placeName,
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                ForeColor = TextDark,
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Size = new Size(200, 24),
                Location = new Point(14, 8)
            };

            Label lblSub = new Label
            {
                Text = tagline,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Size = new Size(200, 20),
                Location = new Point(14, 34)
            };

            footer.Resize += (s, e) =>
            {
                lblCity.Width = Math.Max(40, footer.Width - 28);
                lblSub.Width = Math.Max(40, footer.Width - 28);
            };

            EventHandler onClick = (s, e) =>
            {
                using (FamousPlace famousForm = new FamousPlace(placeName, this))
                    famousForm.ShowDialog(this);
            };
            EventHandler onEnter = (s, e) => { borderCurrent = AccentGold; card.Invalidate(); };
            EventHandler onLeave = (s, e) => { borderCurrent = BorderLight; card.Invalidate(); };

            footer.Controls.AddRange(new Control[] { lblCity, lblSub });
            card.Controls.Add(footer);

            PictureBox pic = null;
            if (destImage != null)
            {
                pic = new PictureBox { Dock = DockStyle.Fill, BackColor = SurfaceWhite, Cursor = Cursors.Hand };
                SetDoubleBuffered(pic);
                pic.Paint += (s, e) =>
                {
                    e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    e.Graphics.DrawImage(destImage, GetCoverRectangle(destImage.Size, pic.ClientRectangle));
                };
                pic.Resize += (s, e) => pic.Invalidate();
                card.Controls.Add(pic);
                pic.BringToFront();
            }

            foreach (Control ctrl in new Control[] { card, footer, lblCity, lblSub })
            {
                ctrl.Click += onClick;
                ctrl.MouseEnter += onEnter;
                ctrl.MouseLeave += onLeave;
            }
            if (pic != null)
            {
                pic.Click += onClick;
                pic.MouseEnter += onEnter;
                pic.MouseLeave += onLeave;
            }

            return card;
        }

        private Panel CreateServicesSection(int width)
        {
            int sideMargin = 90;
            Panel section = new Panel
            {
                Width = width,
                Height = 330,
                Padding = new Padding(sideMargin, 36, sideMargin, 44),
                BackColor = SurfaceWhite
            };

            Label eyebrow = MakeLabel("AEROEASE SERVICES", 8.5F, FontStyle.Bold, AccentGold, new Point(sideMargin, 34), SurfaceWhite);
            Label title = MakeLabel("Travel made simpler", 22F, FontStyle.Bold, TextDark, new Point(sideMargin - 2, 56), SurfaceWhite);
            Label subtitle = MakeLabel("Everything you need from flight discovery to trip planning in one place.", 9.5F, FontStyle.Regular, TextMuted, new Point(sideMargin, 94), SurfaceWhite);

            TableLayoutPanel grid = MakeGrid(4, 1, new Point(sideMargin, 134), new Size(Math.Max(640, width - (sideMargin * 2)), 152), 25F, 100F);

            var services = new[]
            {
                ("✈", "Flight Search", "Find flights and compare schedules easily."),
                ("❖", "Seat Selection", "Choose your preferred available seat."),
                ("🎫", "Digital Ticket", "View and print reservation details."),
                ("📋", "Booking Management", "Monitor reservation statuses and review your past flights anytime.")
            };

            for (int i = 0; i < services.Length; i++)
            {
                var (icon, name, desc) = services[i];
                Panel card = CreateServiceCard(icon, name, desc);
                card.Margin = new Padding(i == 0 ? 0 : 8, 0, i == 3 ? 0 : 8, 0);
                grid.Controls.Add(card, i, 0);
            }

            section.Resize += (s, e) => grid.Width = Math.Max(640, section.Width - (sideMargin * 2));
            section.Controls.AddRange(new Control[] { eyebrow, title, subtitle, grid });
            return section;
        }

        private Panel CreateServiceCard(string icon, string name, string description)
        {
            Color borderCurrent = BorderLight;
            Panel card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(250, 252, 255),
                Padding = new Padding(14),
                Cursor = Cursors.Hand
            };
            SetDoubleBuffered(card);
            MakeRounded(card, 12);

            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen borderPen = new Pen(borderCurrent, 1.5F))
                {
                    Rectangle rect = card.ClientRectangle;
                    rect.Width -= 1;
                    rect.Height -= 1;
                    e.Graphics.DrawRectangle(borderPen, rect);
                }
            };

            Label lblIcon = new Label
            {
                Text = icon,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = AccentGold,
                BackColor = Color.FromArgb(254, 249, 235),
                Size = new Size(32, 32),
                Location = new Point(14, 16),
                TextAlign = ContentAlignment.MiddleCenter
            };
            MakeRounded(lblIcon, 8);

            Label lblTitle = new Label
            {
                Text = name,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = TextDark,
                BackColor = Color.Transparent,
                UseMnemonic = false,
                AutoSize = true,
                Location = new Point(54, 21)
            };

            Label lblDesc = new Label
            {
                Text = description,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = TextMuted,
                BackColor = Color.Transparent,
                UseMnemonic = false,
                Size = new Size(200, 56),
                Location = new Point(14, 60)
            };

            EventHandler onClick = (s, e) => MessageBox.Show($"{name}: {description}", "AeroEase Services");
            EventHandler onEnter = (s, e) => { borderCurrent = AccentGold; card.BackColor = SurfaceWhite; card.Invalidate(); };
            EventHandler onLeave = (s, e) => { borderCurrent = BorderLight; card.BackColor = Color.FromArgb(250, 252, 255); card.Invalidate(); };

            foreach (Control ctrl in new Control[] { card, lblIcon, lblTitle, lblDesc })
            {
                ctrl.Click += onClick;
                ctrl.MouseEnter += onEnter;
                ctrl.MouseLeave += onLeave;
            }

            card.Controls.AddRange(new Control[] { lblIcon, lblTitle, lblDesc });
            return card;
        }

        private Panel CreatePerksSection(int width)
        {
            int sideMargin = 90;
            Panel section = new Panel { Width = width, Height = 350, Margin = Padding.Empty, BackColor = BgLight };

            Label eyebrow = MakeLabel("INCLUDED WITH EVERY BOOKING", 8.5F, FontStyle.Bold, AccentGold, new Point(sideMargin, 34), BgLight);
            Label title = MakeLabel("Everything you need to fly", 22F, FontStyle.Bold, TextDark, new Point(sideMargin - 2, 56), BgLight);
            Label subtitle = MakeLabel("From quick checkout to verified receipts, every trip is covered.", 9.5F, FontStyle.Regular, TextMuted, new Point(sideMargin, 98), BgLight);

            TableLayoutPanel grid = MakeGrid(4, 1, new Point(sideMargin, 138), new Size(Math.Max(640, width - (sideMargin * 2)), 176), 25F, 100F);

            var perks = new[]
            {
                ("🍱", "Free Meal & Water", "Enjoy a complimentary in-flight meal and drinking water during your journey.", "FREE"),
                ("🛏", "Free Comfort Pillow", "Enjoy extra comfort during your flight with a complimentary travel pillow.", "FREE"),
                ("🧳", "Free Baggage Allowance", "Travel with your essential belongings with an included 7 kg carry-on allowance.", "FREE"),
                ("☎", "Free 24/7 Support", "Reach our team any time for booking help and updates.", "FREE")
            };

            for (int i = 0; i < perks.Length; i++)
            {
                var (glyph, name, desc, tag) = perks[i];
                Panel card = CreateInfoCard(glyph, name, desc, tag, false);
                card.Margin = new Padding(i == 0 ? 0 : 8, 0, i == 3 ? 0 : 8, 0);
                grid.Controls.Add(card, i, 0);
            }

            section.Resize += (s, e) => grid.Width = Math.Max(640, section.Width - (sideMargin * 2));
            section.Controls.AddRange(new Control[] { eyebrow, title, subtitle, grid });
            return section;
        }

        private Panel CreateTravelInfoSection(int width)
        {
            int sideMargin = 90;
            Color softText = Color.FromArgb(186, 200, 224);
            Panel section = new Panel { Width = width, Height = 370, Margin = Padding.Empty, BackColor = NavyDark };

            Label eyebrow = MakeLabel("REMINDER FOR ALL PASSENGERS", 8.5F, FontStyle.Bold, Color.FromArgb(250, 204, 21), new Point(sideMargin, 34), NavyDark);
            Label title = MakeLabel("Before you fly", 22F, FontStyle.Bold, Color.White, new Point(sideMargin - 2, 56), NavyDark);
            Label subtitle = MakeLabel("A few quick reminders for everyone who wants to fly with us.", 9.5F, FontStyle.Regular, softText, new Point(sideMargin, 98), NavyDark);

            TableLayoutPanel grid = MakeGrid(3, 1, new Point(sideMargin, 138), new Size(Math.Max(640, width - (sideMargin * 2)), 190), 33.33F, 100F);

            var tips = new[]
            {
                ("1", "Arrive early", "Be at the airport at least 2 hours before your flight so you have time to check in and board."),
                ("2", "Keep your ID ready", "Bring a valid government-issued ID or passport, and your ticket details, for check-in."),
                ("3", "Pack smart", "Keep valuables and essentials in your carry-on, and check your baggage limit before you leave home.")
            };

            for (int i = 0; i < tips.Length; i++)
            {
                var (num, name, desc) = tips[i];
                Panel card = CreateInfoCard(num, name, desc, null, true);
                card.Margin = new Padding(i == 0 ? 0 : 8, 0, i == 2 ? 0 : 8, 0);
                grid.Controls.Add(card, i, 0);
            }

            section.Resize += (s, e) => grid.Width = Math.Max(640, section.Width - (sideMargin * 2));
            section.Controls.AddRange(new Control[] { eyebrow, title, subtitle, grid });
            return section;
        }

        private Panel CreateCtaSection(int width)
        {
            int sideMargin = 90;
            Color softText = Color.FromArgb(186, 200, 224);
            Panel section = new Panel { Width = width, Height = 240, Margin = Padding.Empty, BackColor = NavyDark };

            section.Paint += (s, e) =>
            {
                using (Pen divider = new Pen(Color.FromArgb(48, 78, 134), 1F))
                    e.Graphics.DrawLine(divider, sideMargin, 0, Math.Max(sideMargin, section.Width - sideMargin), 0);
            };

            Label cta = MakeLabel("Ready for your next trip?", 20F, FontStyle.Bold, Color.White, new Point(0, 44));
            Label ctaSub = MakeLabel("Sign in to search flights, choose your seat and get your ticket.", 10F, FontStyle.Regular, softText, new Point(0, 92));

            Button btnBook = MakePopRevealButton(
                "Book Now  →", new Font("Segoe UI", 11F, FontStyle.Bold), NavyDark,
                Color.FromArgb(250, 204, 21), Color.FromArgb(255, 224, 92), Color.White,
                new Size(190, 52), new Point(0, 142), 10,
                () => NavigateToForm(new Login())
            );

            void CenterContent()
            {
                foreach (Control c in new Control[] { cta, ctaSub, btnBook })
                    c.Left = Math.Max(0, (section.Width - c.Width) / 2);
                section.Invalidate();
            }

            section.Resize += (s, e) => CenterContent();
            section.Controls.AddRange(new Control[] { cta, ctaSub, btnBook });
            CenterContent();
            return section;
        }

        private Panel CreateFooterSection(int width)
        {
            Panel footer = new Panel { Width = width, Height = 86, Margin = Padding.Empty, BackColor = Color.FromArgb(7, 20, 46) };

            footer.Paint += (s, e) =>
            {
                using (Pen divider = new Pen(Color.FromArgb(34, 58, 104), 1F))
                    e.Graphics.DrawLine(divider, 0, 0, footer.Width, 0);
            };

            Label lblCenter = new Label
            {
                Text = "AeroEase - 2026",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                AutoSize = true,
                UseMnemonic = false
            };

            Label lblTagline = new Label
            {
                Text = "Every Flight, A Better Experience",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(150, 168, 200),
                BackColor = Color.Transparent,
                AutoSize = true,
                UseMnemonic = false
            };

            void LayoutFooter()
            {
                int totalHeight = lblCenter.Height + 4 + lblTagline.Height;
                int top = Math.Max(0, (footer.Height - totalHeight) / 2);
                lblCenter.Location = new Point(Math.Max(0, (footer.Width - lblCenter.Width) / 2), top);
                lblTagline.Location = new Point(Math.Max(0, (footer.Width - lblTagline.Width) / 2), top + lblCenter.Height + 4);
                footer.Invalidate();
            }

            footer.Resize += (s, e) => LayoutFooter();
            footer.Controls.AddRange(new Control[] { lblCenter, lblTagline });
            LayoutFooter();
            return footer;
        }

        private Panel CreateInfoCard(string glyph, string title, string description, string tag, bool dark)
        {
            Color fill = dark ? Color.FromArgb(24, 48, 96) : SurfaceWhite;
            Color border = dark ? Color.FromArgb(48, 78, 134) : BorderLight;
            Color titleColor = dark ? Color.White : TextDark;
            Color descColor = dark ? Color.FromArgb(186, 200, 224) : TextMuted;
            Color tileColor = dark ? Color.FromArgb(250, 204, 21) : Color.FromArgb(254, 243, 199);
            Color glyphColor = dark ? NavyDark : AccentGold;
            Color borderCurrent = border;

            Panel card = new Panel { Dock = DockStyle.Fill, BackColor = dark ? NavyDark : BgLight, Cursor = Cursors.Default };
            SetDoubleBuffered(card);

            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = titleColor,
                BackColor = Color.Transparent,
                AutoSize = false,
                AutoEllipsis = true,
                UseMnemonic = false,
                Size = new Size(200, 24),
                Location = new Point(20, 78)
            };

            Label lblDesc = new Label
            {
                Text = description,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = descColor,
                BackColor = Color.Transparent,
                AutoSize = false,
                UseMnemonic = false,
                Size = new Size(200, 70),
                Location = new Point(20, 108)
            };

            card.Resize += (s, e) =>
            {
                lblTitle.Width = Math.Max(40, card.Width - 40);
                lblDesc.Width = Math.Max(40, card.Width - 40);
                lblDesc.Height = Math.Max(20, card.Height - 108 - 12);
                card.Invalidate();
            };

            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

                Rectangle body = new Rectangle(0, 0, card.Width - 1, card.Height - 1);
                using (GraphicsPath path = RoundedPath(body, 14))
                using (SolidBrush fillBrush = new SolidBrush(fill))
                using (Pen borderPen = new Pen(borderCurrent, 1.5F))
                {
                    e.Graphics.FillPath(fillBrush, path);
                    e.Graphics.DrawPath(borderPen, path);
                }

                Rectangle tile = new Rectangle(20, 20, 44, 44);
                using (GraphicsPath tilePath = RoundedPath(tile, 11))
                using (SolidBrush tileBrush = new SolidBrush(tileColor))
                    e.Graphics.FillPath(tileBrush, tilePath);

                using (Font glyphFont = new Font("Segoe UI Symbol", 15F, FontStyle.Bold))
                using (SolidBrush glyphBrush = new SolidBrush(glyphColor))
                using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    e.Graphics.DrawString(glyph, glyphFont, glyphBrush, new RectangleF(tile.X, tile.Y + 1, tile.Width, tile.Height), center);

                if (!string.IsNullOrEmpty(tag))
                {
                    Rectangle pill = new Rectangle(card.Width - 20 - 54, 30, 54, 24);
                    using (GraphicsPath pillPath = RoundedPath(pill, 12))
                    using (SolidBrush pillBrush = new SolidBrush(AccentGold))
                    using (Font pillFont = new Font("Segoe UI", 8F, FontStyle.Bold))
                    using (SolidBrush pillText = new SolidBrush(Color.White))
                    using (StringFormat center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        e.Graphics.FillPath(pillBrush, pillPath);
                        e.Graphics.DrawString(tag, pillFont, pillText, pill, center);
                    }
                }
            };

            EventHandler onEnter = (s, e) => { borderCurrent = AccentGold; card.Invalidate(); };
            EventHandler onLeave = (s, e) =>
            {
                if (card.ClientRectangle.Contains(card.PointToClient(Cursor.Position))) return;
                borderCurrent = border;
                card.Invalidate();
            };

            foreach (Control ctrl in new Control[] { card, lblTitle, lblDesc })
            {
                ctrl.MouseEnter += onEnter;
                ctrl.MouseLeave += onLeave;
            }

            card.Controls.AddRange(new Control[] { lblTitle, lblDesc });
            return card;
        }

        private static GraphicsPath RoundedPath(Rectangle r, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static void MakeRounded(Control ctrl, int radius)
        {
            void ApplyRegion()
            {
                if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
                using (GraphicsPath path = RoundedPath(new Rectangle(0, 0, ctrl.Width, ctrl.Height), radius))
                    ctrl.Region = new Region(path);
            }

            ctrl.SizeChanged += (s, e) => ApplyRegion();
            ApplyRegion();
        }
    }
}