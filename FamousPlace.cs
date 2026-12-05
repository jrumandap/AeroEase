using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Npgsql;

namespace AeroEase
{
    public class FamousPlaceItem
    {
        public int Number { get; set; }
        public string Name { get; set; }
        public string Location { get; set; }
        public string Tagline { get; set; }
        public string Description { get; set; }
        public string BestTimeToVisit { get; set; }
        public string TopActivities { get; set; }
        public string Highlights { get; set; }
        public string TravelTips { get; set; }
        public string GettingThere { get; set; }
        public string BudgetLevel { get; set; }
        public string ImagePath { get; set; }
        public Color GradientTop { get; set; }
        public Color GradientBottom { get; set; }
    }

    public partial class FamousPlace : Form
    {
        private static readonly (Color Top, Color Bottom)[] FallbackGradients =
        {
            (Color.FromArgb(20, 95, 115), Color.FromArgb(45, 135, 155)),
            (Color.FromArgb(24, 92, 114), Color.FromArgb(38, 122, 146)),
            (Color.FromArgb(30, 100, 62), Color.FromArgb(52, 138, 86)),
            (Color.FromArgb(26, 134, 130), Color.FromArgb(88, 184, 212)),
            (Color.FromArgb(112, 74, 48), Color.FromArgb(156, 112, 78)),
            (Color.FromArgb(82, 88, 98), Color.FromArgb(128, 136, 148))
        };

        public static List<FamousPlaceItem> GetPlaces()
        {
            List<FamousPlaceItem> dbPlaces = LoadPlacesFromDb();
            return dbPlaces.Count > 0 ? dbPlaces : BuildPlacesList();
        }

        private static List<FamousPlaceItem> LoadPlacesFromDb()
        {
            List<FamousPlaceItem> list = new List<FamousPlaceItem>();
            const string sql = @"
                SELECT place_number, name, location, tagline, description,
                       best_time_to_visit, top_activities, highlights,
                       travel_tips, getting_there, budget_level, image_path
                FROM famous_places
                ORDER BY place_number ASC, place_id ASC;";

            try
            {
                using (var conn = DbConfig.CreateConnection())
                using (var cmd = new NpgsqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    int idx = 0;
                    while (reader.Read())
                    {
                        var palette = FallbackGradients[idx % FallbackGradients.Length];
                        list.Add(new FamousPlaceItem
                        {
                            Number = reader.IsDBNull(0) ? idx + 1 : reader.GetInt32(0),
                            Name = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            Location = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            Tagline = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            Description = reader.IsDBNull(4) ? "" : reader.GetString(4),
                            BestTimeToVisit = reader.IsDBNull(5) ? "" : reader.GetString(5),
                            TopActivities = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            Highlights = reader.IsDBNull(7) ? "" : reader.GetString(7),
                            TravelTips = reader.IsDBNull(8) ? "" : reader.GetString(8),
                            GettingThere = reader.IsDBNull(9) ? "" : reader.GetString(9),
                            BudgetLevel = reader.IsDBNull(10) ? "" : reader.GetString(10),
                            ImagePath = reader.IsDBNull(11) ? "" : reader.GetString(11),
                            GradientTop = palette.Top,
                            GradientBottom = palette.Bottom
                        });
                        idx++;
                    }
                }
            }
            catch
            {
                // Falls back to BuildPlacesList() if DB is unreachable or table is not yet seeded.
            }

            return list;
        }

        private List<FamousPlaceItem> places;
        private Panel pnlGridContainer;
        private FlowLayoutPanel flpCards;
        private Panel pnlDetailOverlay;
        private PictureBox pbDetailImage;
        private Label lblDetailTitle;
        private Label lblDetailLocation;
        private Label lblDetailDesc;
        private Label lblDetailBestTime;
        private Label lblDetailActivities;
        private Label lblDetailHighlights;
        private Label lblDetailTips;
        private Label lblDetailGettingThere;
        private Label lblDetailBudget;
        private Form ownerForm;
        private Panel pnlNavbar;
        private Panel pnlModalCard;
        private Button btnBack;
        private bool dialogMode;

        public FamousPlace() : this(null, null)
        {
        }

        public FamousPlace(string selectedPlaceName) : this(selectedPlaceName, null)
        {
        }

        public FamousPlace(string selectedPlaceName, Form parentForm)
        {
            ownerForm = parentForm;
            InitializeData();
            InitializeUI();
            dialogMode = ownerForm != null && !string.IsNullOrWhiteSpace(selectedPlaceName);
            if (dialogMode)
            {
                ApplyDialogMode();
            }
            PopulateCards();

            if (!string.IsNullOrWhiteSpace(selectedPlaceName))
            {
                SelectPlaceByName(selectedPlaceName);
            }
        }

        public void SelectPlaceByName(string placeName)
        {
            if (places == null || string.IsNullOrWhiteSpace(placeName))
                return;

            foreach (FamousPlaceItem item in places)
            {
                if (string.Equals(item.Name, placeName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    ShowPlaceDetails(item);
                    return;
                }
            }
        }

        private void InitializeData()
        {
            places = GetPlaces();
        }

        private static List<FamousPlaceItem> BuildPlacesList()
        {
            return new List<FamousPlaceItem>
            {
                new FamousPlaceItem
                {
                    Number = 1,
                    Name = "El Nido",
                    Location = "Palawan",
                    Tagline = "Natural wonders",
                    Description = "El Nido is famous for its towering limestone cliffs, crystal-clear lagoons, and hidden white-sand beaches.",
                    BestTimeToVisit = "November to May (dry season).",
                    TopActivities = "Island-hopping tours, kayaking in Big Lagoon, snorkeling, and beach relaxation.",
                    Highlights = "Big Lagoon, Small Lagoon, Nacpan Beach, and Cadlao Island.",
                    TravelTips = "Book Big Lagoon kayak permits in advance and bring reef-safe sunscreen.",
                    GettingThere = "Fly from Manila to El Nido Airport (LIO) or fly to Puerto Princesa and travel north.",
                    BudgetLevel = "Mid-range to high.",
                    ImagePath = @"image\El Nido.png",
                    GradientTop = FallbackGradients[0].Top,
                    GradientBottom = FallbackGradients[0].Bottom
                },
                new FamousPlaceItem
                {
                    Number = 2,
                    Name = "Boracay Island",
                    Location = "Malay, Aklan",
                    Tagline = "Island escapes",
                    Description = "Boracay Island is known for the powdery white sands of White Beach and calm, turquoise waters.",
                    BestTimeToVisit = "November to April.",
                    TopActivities = "Parasailing, sunset paraw sailing, paddleboarding, and beachfront dining.",
                    Highlights = "White Beach, Puka Shell Beach, and Willy's Rock.",
                    TravelTips = "Prepare valid IDs and confirmed travel details for port and environmental fees.",
                    GettingThere = "Fly to Caticlan Airport (MPH) or Kalibo and transfer to the jetty port.",
                    BudgetLevel = "Budget-friendly to luxury.",
                    ImagePath = @"image\Boracay Island.png",
                    GradientTop = FallbackGradients[1].Top,
                    GradientBottom = FallbackGradients[1].Bottom
                }
            };
        }

        private void InitializeUI()
        {
            this.Text = "AeroEase - Famous Destinations";
            this.Size = new Size(1060, 820);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(244, 247, 250);
            this.Font = new Font("Segoe UI", 9.5f);

            pnlNavbar = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.White };
            pnlNavbar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(230, 234, 240)))
                    e.Graphics.DrawLine(p, 0, pnlNavbar.Height - 1, pnlNavbar.Width, pnlNavbar.Height - 1);
            };
            this.Controls.Add(pnlNavbar);

            Panel pnlLogoBox = new Panel
            {
                Size = new Size(34, 34),
                Location = new Point(40, 15),
                BackColor = Color.FromArgb(10, 28, 80)
            };
            Label lblLogoIcon = new Label
            {
                Text = "✈",
                ForeColor = Color.Gold,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlLogoBox.Controls.Add(lblLogoIcon);
            pnlNavbar.Controls.Add(pnlLogoBox);

            pnlNavbar.Controls.Add(new Label
            {
                Text = "AeroEase",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 25, 35),
                Location = new Point(82, 11),
                AutoSize = true
            });

            pnlNavbar.Controls.Add(new Label
            {
                Text = "Every Flight, A Better Experience",
                Font = new Font("Segoe UI", 8, FontStyle.Regular),
                ForeColor = Color.DimGray,
                Location = new Point(83, 35),
                AutoSize = true
            });

            pnlNavbar.Controls.Add(new Label
            {
                Text = "Home      Destinations      Services",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 35, 45),
                Location = new Point(410, 23),
                AutoSize = true
            });

            pnlGridContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 247, 250),
                Padding = new Padding(60, 25, 60, 20),
                AutoScroll = true
            };
            this.Controls.Add(pnlGridContainer);
            pnlGridContainer.BringToFront();

            pnlGridContainer.Controls.Add(new Label
            {
                Text = "EXPLORE SOMEWHERE NEW",
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.FromArgb(212, 154, 42),
                Location = new Point(65, 22),
                AutoSize = true
            });

            pnlGridContainer.Controls.Add(new Label
            {
                Text = "Popular destinations",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 28, 36),
                Location = new Point(62, 40),
                AutoSize = true
            });

            pnlGridContainer.Controls.Add(new Label
            {
                Text = "Click any destination card to view image and details",
                Font = new Font("Segoe UI", 9, FontStyle.Italic),
                ForeColor = Color.Gray,
                Location = new Point(65, 76),
                AutoSize = true
            });

            flpCards = new FlowLayoutPanel
            {
                Location = new Point(60, 105),
                Size = new Size(920, 520),
                AutoSize = true,
                WrapContents = true,
                FlowDirection = FlowDirection.LeftToRight,
                BackColor = Color.Transparent
            };
            pnlGridContainer.Controls.Add(flpCards);

            BuildDetailOverlay();
        }

        private void BuildDetailOverlay()
        {
            pnlDetailOverlay = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 247, 250),
                Visible = false,
                AutoScroll = true
            };
            this.Controls.Add(pnlDetailOverlay);

            pnlModalCard = new Panel
            {
                Width = 780,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(Math.Max(20, (this.ClientSize.Width - 780) / 2), 20),
                Padding = new Padding(25, 16, 25, 24),
                BackColor = Color.White
            };
            pnlModalCard.Paint += (s, e) =>
            {
                ControlPaint.DrawBorder(e.Graphics, pnlModalCard.ClientRectangle, Color.LightGray, ButtonBorderStyle.Solid);
            };
            pnlDetailOverlay.Controls.Add(pnlModalCard);
            pnlDetailOverlay.Resize += (s, e) => CenterModalCard();

            FlowLayoutPanel flpDetailContent = new FlowLayoutPanel
            {
                Location = new Point(25, 16),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.White
            };
            pnlModalCard.Controls.Add(flpDetailContent);

            btnBack = new Button
            {
                Text = "← Back to Destinations",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(22, 28, 36),
                FlatStyle = FlatStyle.Flat,
                Size = new Size(185, 36),
                Margin = new Padding(0, 0, 0, 12),
                Cursor = Cursors.Hand
            };
            btnBack.FlatAppearance.BorderSize = 0;
            btnBack.Click += (s, e) =>
            {
                if (ownerForm != null && !ownerForm.IsDisposed)
                {
                    ownerForm.Show();
                    this.Close();
                }
                else
                {
                    pnlDetailOverlay.Visible = false;
                    pnlGridContainer.Visible = true;
                }
            };
            flpDetailContent.Controls.Add(btnBack);

            pbDetailImage = new PictureBox
            {
                Size = new Size(730, 195),
                SizeMode = PictureBoxSizeMode.StretchImage,
                Margin = new Padding(0, 0, 0, 12),
                BackColor = Color.LightGray
            };
            flpDetailContent.Controls.Add(pbDetailImage);

            lblDetailTitle = MakeDetailLabel(new Font("Segoe UI", 16, FontStyle.Bold), Color.FromArgb(22, 28, 36), 4);
            lblDetailLocation = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Bold), Color.FromArgb(212, 154, 42), 8);
            lblDetailDesc = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Regular), Color.FromArgb(55, 65, 81), 10);
            lblDetailBestTime = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Bold), Color.FromArgb(20, 95, 115), 8);
            lblDetailActivities = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Regular), Color.FromArgb(30, 35, 45), 10);
            lblDetailHighlights = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Bold), Color.FromArgb(30, 100, 62), 8);
            lblDetailGettingThere = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Regular), Color.FromArgb(24, 92, 114), 8);
            lblDetailBudget = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Bold), Color.FromArgb(112, 74, 48), 8);
            lblDetailTips = MakeDetailLabel(new Font("Segoe UI", 9.5f, FontStyle.Italic), Color.FromArgb(75, 85, 99), 4);

            flpDetailContent.Controls.AddRange(new Control[]
            {
                lblDetailTitle, lblDetailLocation, lblDetailDesc, lblDetailBestTime,
                lblDetailActivities, lblDetailHighlights, lblDetailGettingThere,
                lblDetailBudget, lblDetailTips
            });
        }

        private static Label MakeDetailLabel(Font font, Color color, int bottomMargin)
        {
            return new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = font,
                ForeColor = color,
                Margin = new Padding(0, 0, 0, bottomMargin)
            };
        }

        private void ApplyDialogMode()
        {
            pnlNavbar.Visible = false;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "AeroEase - Destination Details";

            Rectangle workArea = Screen.FromControl(ownerForm).WorkingArea;
            ClientSize = new Size(830, Math.Min(830, workArea.Height - 60));

            btnBack.Text = "✕ Close";
            btnBack.Width = 110;
        }

        private void CenterModalCard()
        {
            if (pnlModalCard == null || pnlDetailOverlay == null)
                return;

            pnlModalCard.Left = Math.Max(20, (pnlDetailOverlay.ClientSize.Width - pnlModalCard.Width) / 2);
        }

        private Image LoadPlaceImage(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
                return null;

            string[] candidates =
            {
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..", relativePath)),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath.Replace(@"image\", "images/")),
                Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..", relativePath.Replace(@"image\", "images/")))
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
                    catch
                    {
                        return null;
                    }
                }
            }

            return null;
        }

        private void PopulateCards()
        {
            flpCards.Controls.Clear();

            foreach (FamousPlaceItem place in places)
            {
                Panel card = new Panel
                {
                    Size = new Size(212, 252),
                    BackColor = Color.White,
                    Margin = new Padding(0, 0, 16, 18),
                    Cursor = Cursors.Hand
                };
                card.Paint += (s, e) =>
                {
                    using (Pen borderPen = new Pen(Color.FromArgb(228, 232, 238)))
                        e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                };

                PictureBox pbThumb = new PictureBox
                {
                    Location = new Point(0, 0),
                    Size = new Size(212, 182),
                    SizeMode = PictureBoxSizeMode.StretchImage,
                    Cursor = Cursors.Hand
                };

                Image loadedThumb = LoadPlaceImage(place.ImagePath);
                if (loadedThumb != null)
                {
                    pbThumb.Image = loadedThumb;
                }
                else
                {
                    pbThumb.Paint += (s, e) =>
                    {
                        using (LinearGradientBrush brush = new LinearGradientBrush(
                            pbThumb.ClientRectangle, place.GradientTop, place.GradientBottom, LinearGradientMode.Vertical))
                            e.Graphics.FillRectangle(brush, pbThumb.ClientRectangle);
                    };
                }

                Label lblCardTitle = new Label
                {
                    Text = place.Name,
                    Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                    ForeColor = Color.FromArgb(22, 28, 36),
                    Location = new Point(12, 192),
                    Size = new Size(188, 22),
                    Cursor = Cursors.Hand
                };

                Label lblCardSub = new Label
                {
                    Text = place.Tagline,
                    Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                    ForeColor = Color.Gray,
                    Location = new Point(12, 215),
                    Size = new Size(188, 20),
                    Cursor = Cursors.Hand
                };

                EventHandler openDetails = (s, e) => ShowPlaceDetails(place);
                card.Click += openDetails;
                pbThumb.Click += openDetails;
                lblCardTitle.Click += openDetails;
                lblCardSub.Click += openDetails;

                card.Controls.Add(pbThumb);
                card.Controls.Add(lblCardTitle);
                card.Controls.Add(lblCardSub);
                flpCards.Controls.Add(card);
            }
        }

        private void ShowPlaceDetails(FamousPlaceItem place)
        {
            lblDetailTitle.Text = place.Number + ". " + place.Name;
            lblDetailLocation.Text = "LOCATION: " + place.Location.ToUpper() + "  •  " + place.Tagline.ToUpper();
            lblDetailDesc.Text = place.Description;
            lblDetailBestTime.Text = "Best Time to Visit: " + place.BestTimeToVisit;
            lblDetailActivities.Text = "Top Activities: " + place.TopActivities;
            lblDetailHighlights.Text = "Must-See Highlights: " + place.Highlights;
            lblDetailGettingThere.Text = "Getting There: " + place.GettingThere;
            lblDetailBudget.Text = "Budget Level: " + place.BudgetLevel;
            lblDetailTips.Text = "Travel Tip: " + place.TravelTips;

            if (pbDetailImage.Image != null)
            {
                pbDetailImage.Image.Dispose();
                pbDetailImage.Image = null;
            }

            Image loadedDetail = LoadPlaceImage(place.ImagePath);
            if (loadedDetail != null)
            {
                pbDetailImage.Image = loadedDetail;
            }
            else
            {
                Bitmap banner = new Bitmap(pbDetailImage.Width, pbDetailImage.Height);
                using (Graphics g = Graphics.FromImage(banner))
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    new Rectangle(0, 0, banner.Width, banner.Height),
                    place.GradientTop, place.GradientBottom, LinearGradientMode.Vertical))
                {
                    g.FillRectangle(brush, 0, 0, banner.Width, banner.Height);
                    using (Font f = new Font("Segoe UI", 16, FontStyle.Bold))
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString(place.Name + "\n(" + place.ImagePath + ")", f, textBrush, new RectangleF(0, 0, banner.Width, banner.Height), sf);
                    }
                }
                pbDetailImage.Image = banner;
            }

            pnlGridContainer.Visible = false;
            pnlDetailOverlay.Visible = true;
            pnlDetailOverlay.BringToFront();
            pnlDetailOverlay.AutoScrollPosition = new Point(0, 0);
            CenterModalCard();
        }
    }
}