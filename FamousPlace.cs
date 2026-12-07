using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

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
        private static List<FamousPlaceItem> sharedPlaces;

        public static List<FamousPlaceItem> GetPlaces()
        {
            if (sharedPlaces == null)
            {
                sharedPlaces = BuildPlacesList();
            }
            return sharedPlaces;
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
                    Description = "El Nido is famous for its towering limestone cliffs, crystal-clear lagoons, and hidden white-sand beaches. It sits in northern Palawan and is consistently ranked among the top island-hopping destinations in the world. Visitors come here for dramatic coastal scenery, calm turquoise water, and a laid-back island town vibe. Every tour reveals new rock formations, quiet coves, and marine life. Its natural beauty makes it a favorite stop for travelers exploring Palawan.",
                    BestTimeToVisit = "November to May (dry season).",
                    TopActivities = "You can join island-hopping tours (Tours A, B, C, and D) to explore hidden coves and lagoons. Paddling a kayak through the calm waters of Big Lagoon is a must-do experience for nature lovers. Snorkeling around coral gardens lets you see vibrant marine life up close. You can also unwind on secluded beaches or watch the sunset by the bay. Many travelers also rent a scooter or tricycle to visit inland beaches at their own pace.",
                    Highlights = "Big Lagoon, Small Lagoon, Nacpan Beach, and Cadlao Island.",
                    TravelTips = "Book Big Lagoon kayak permits in advance and bring reef-safe sunscreen and dry bags.",
                    GettingThere = "Fly from Manila to El Nido Airport (LIO) or fly to Puerto Princesa and take a van north.",
                    BudgetLevel = "Mid-range to high (tour fees, permits, and boat rentals apply).",
                    ImagePath = @"image\El Nido.png",
                    GradientTop = Color.FromArgb(20, 95, 115),
                    GradientBottom = Color.FromArgb(45, 135, 155)
                },
                new FamousPlaceItem
                {
                    Number = 2,
                    Name = "Boracay Island",
                    Location = "Malay, Aklan",
                    Tagline = "Island escapes",
                    Description = "Boracay Island is known for the powdery white sands of White Beach and calm, turquoise waters. Located in Malay, Aklan, it is ideal for travelers seeking both beach relaxation and vibrant nightlife. Its long shoreline offers easy walks, clear swimming areas, and unforgettable sunsets. Both solo travelers and groups enjoy its lively restaurants, shops, and water sports. Even a short stay feels eventful thanks to its easy access and varied attractions.",
                    BestTimeToVisit = "November to April.",
                    TopActivities = "Parasailing high above the coastline gives you a wide view of the island's turquoise waters. Riding a traditional paraw sailboat at sunset offers a peaceful and scenic cruise. Paddleboarding and swimming along White Beach are great ways to enjoy the calm waves. In the evening, you can stroll, shop, and dine at D'Mall or beachfront spots. You can also visit quieter coves like Puka Shell Beach for a calmer beach day.",
                    Highlights = "Station 1 & Station 2 White Beach, Puka Shell Beach, and Willy's Rock.",
                    TravelTips = "Prepare valid IDs and confirmed hotel/flight details for port and environmental fees.",
                    GettingThere = "Fly to Caticlan Airport (MPH) for a short boat ride to the island, or fly to Kalibo and travel by van.",
                    BudgetLevel = "Budget-friendly to luxury (wide range of resorts and dining).",
                    ImagePath = @"image\Boracay Island.png",
                    GradientTop = Color.FromArgb(24, 92, 114),
                    GradientBottom = Color.FromArgb(38, 122, 146)
                },
                new FamousPlaceItem
                {
                    Number = 3,
                    Name = "Chocolate Hills",
                    Location = "Carmen, Bohol",
                    Tagline = "Geological wonders",
                    Description = "The Chocolate Hills consist of over 1,200 symmetrical, dome-shaped hills that turn chocolate brown during the dry summer months. Found in Carmen, Bohol, it is one of the most iconic natural geological formations in the country. During rainy or wet periods, the grassy mounds look rich green across the rolling landscape. The sheer number and uniform shape of the hills make the view look almost unreal. It remains a centerpiece of any Bohol sightseeing itinerary.",
                    BestTimeToVisit = "December to May (when the grass turns brown).",
                    TopActivities = "Sightseeing at the main viewing deck lets you take in panoramic views of hundreds of dome-shaped hills. Riding an ATV along designated adventure trails adds an exciting outdoor thrill. You can also visit the nearby Tarsier Sanctuary to see Philippine tarsiers in a protected setting. Pairing the trip with a countryside tour makes for a full day of exploration. Taking photos from elevated viewpoints gives the clearest look at the spread of the hills.",
                    Highlights = "Carmen Viewing Deck, Sagbayan Peak, and Loboc River area.",
                    TravelTips = "Visit early in the morning or late afternoon to avoid harsh midday heat and crowds.",
                    GettingThere = "Fly to Bohol-Panglao International Airport (TAG) and travel overland to Carmen.",
                    BudgetLevel = "Budget-friendly (affordable entrance fees and day tours).",
                    ImagePath = @"image\Chocolate Hills.png",
                    GradientTop = Color.FromArgb(30, 100, 62),
                    GradientBottom = Color.FromArgb(52, 138, 86)
                },
                new FamousPlaceItem
                {
                    Number = 4,
                    Name = "Siargao Island",
                    Location = "Surigao del Norte",
                    Tagline = "Surfing capital",
                    Description = "Siargao Island is dubbed the \"Surfing Capital of the Philippines,\" featuring a laid-back island vibe and vast coconut palm forests. It draws surfers, backpackers, and nature enthusiasts from across the globe. Beyond its famous wave breaks, the island offers lagoons, rock pools, rivers, and white sandbars. Its relaxed atmosphere makes it easy to slow down and explore at your own pace. Many visitors end up extending their stay once they settle into the island rhythm.",
                    BestTimeToVisit = "August to November (for big surfing swells) or March to October (for sunny weather).",
                    TopActivities = "Surfing at Cloud 9 is a top draw for both beginners taking lessons and seasoned wave riders. Swimming in the natural rock pools of Magpupungko is best enjoyed during low tide. Taking a boat and paddleboard tour around Sugba Lagoon showcases emerald waters framed by hills. You can also go on an island-hopping trip to nearby Guyam, Daku, and Naked Islands. Cruising past palm-lined roads and scenic rivers adds extra variety to your day.",
                    Highlights = "Cloud 9 Boardwalk, Sugba Lagoon, Maasin River, and Guyam/Daku/Naked Islands.",
                    TravelTips = "Check low-tide schedules before heading to Magpupungko Rock Pools and wear proper footwear.",
                    GettingThere = "Fly directly to Sayak Airport (IAO) on Siargao Island from Manila or Cebu.",
                    BudgetLevel = "Budget-friendly to mid-range (scooter rentals and island tours).",
                    ImagePath = @"image\Siargao Island.png",
                    GradientTop = Color.FromArgb(26, 134, 130),
                    GradientBottom = Color.FromArgb(88, 184, 212)
                },
                new FamousPlaceItem
                {
                    Number = 5,
                    Name = "Banaue Rice Terraces",
                    Location = "Ifugao",
                    Tagline = "Heritage and culture",
                    Description = "The Banaue Rice Terraces are 2,000-year-old agricultural terraces hand-carved into the mountains by indigenous Ifugao ancestors. They are recognized as a UNESCO World Heritage Site and a national cultural treasure. Built along steep mountain slopes, the terraces reflect deep engineering knowledge and harmony with nature. Visiting them gives travelers a glimpse into living highland heritage and mountain life. The cool mountain air and sweeping elevations make the journey feel distinct from coastal trips.",
                    BestTimeToVisit = "April to May (lush green terraces) or June to July (harvest season).",
                    TopActivities = "Viewpoint sightseeing lets you admire the vast mountain terraces rising into the clouds. Trekking through Batad and down to Tappiyah Falls offers a rewarding active adventure. Local cultural immersion lets you learn about traditional Ifugao farming and woodcarving. Taking photos of the stone walls and lush ridges is a favorite activity for visitors. Exploring nearby highland villages lets you experience local hospitality and crafts.",
                    Highlights = "Banaue View Point, Batad Amphitheatre Terraces, and Ifugao woodcarving shops.",
                    TravelTips = "Pack a light jacket for cool mountain air and wear sturdy shoes for steep stone steps.",
                    GettingThere = "Ride an overnight bus from Metro Manila to Banaue, then take a tricycle or jeepney to viewpoints and Batad.",
                    BudgetLevel = "Budget-friendly (low entry fees and local homestays).",
                    ImagePath = @"image\Banaue Rice Terraces.png",
                    GradientTop = Color.FromArgb(34, 108, 66),
                    GradientBottom = Color.FromArgb(62, 146, 92)
                },
                new FamousPlaceItem
                {
                    Number = 6,
                    Name = "Mayon Volcano",
                    Location = "Albay, Bicol",
                    Tagline = "Nature adventures",
                    Description = "Mayon Volcano is an active stratovolcano celebrated worldwide for its near-perfect symmetrical cone shape. Its dramatic silhouette dominates the Albay skyline, especially when framed by the historic Cagsawa Ruins. Travelers visit Albay to witness its commanding presence and explore surrounding volcanic landscapes. Clear skies reveal the smooth slopes rising high above nearby towns and fields. It is one of the most recognizable natural landmarks in the Philippines.",
                    BestTimeToVisit = "March to May.",
                    TopActivities = "ATV lava trail adventures take you across rugged volcanic terrain with views of the cone. Sightseeing at Cagsawa Ruins pairs historic bell tower remnants with a dramatic volcano backdrop. Trying local sili (chili) ice cream offers a unique sweet-and-spicy Bicol treat. You can also visit nearby viewpoints for sunrise or sunset photography. Exploring local parks and cafes around Legazpi and Daraga rounds out the trip.",
                    Highlights = "Cagsawa Ruins Park, Lignon Hill Nature Park, and Mayon Rest House viewpoint.",
                    TravelTips = "Monitor local volcanic alert levels and weather advisories before booking off-road tours.",
                    GettingThere = "Fly to Bicol International Airport (DRP) in Daraga, Albay, then take a short ride to Legazpi or Cagsawa.",
                    BudgetLevel = "Budget-friendly to mid-range (ATV rentals and local transport).",
                    ImagePath = @"image\Mayon Volcano.png",
                    GradientTop = Color.FromArgb(24, 92, 114),
                    GradientBottom = Color.FromArgb(46, 132, 152)
                },
                new FamousPlaceItem
                {
                    Number = 7,
                    Name = "Vigan Heritage Village",
                    Location = "Ilocos Sur",
                    Tagline = "Heritage and culture",
                    Description = "Vigan Heritage Village is a preserved Spanish-colonial town famous for its cobblestone streets and ancestral bahay na bato houses. It is listed as a UNESCO World Heritage Site and one of the New7Wonders Cities. Historic architecture blends Filipino and European influences throughout its old district. Walking through Vigan feels like stepping back into a classic Philippine town. Its preserved streets keep local history alive for every generation of visitors.",
                    BestTimeToVisit = "November to April.",
                    TopActivities = "Riding a kalesa (horse-drawn carriage) along Calle Crisologo brings old-world charm to life. Touring Syquia Mansion and heritage homes lets you see antique furniture and colonial architecture. Tasting Vigan empanada and bagnet gives you a true taste of Ilocano cuisine. Evening walks along the cobblestone street are especially memorable when the lamps glow. You can also watch traditional pottery making or buy local woven goods nearby.",
                    Highlights = "Calle Crisologo, Plaza Salcedo, Bantay Bell Tower, and pottery workshops.",
                    TravelTips = "Walk or ride a kalesa during evening hours to see the heritage streetlamps lit up.",
                    GettingThere = "Take a bus from Manila to Vigan or fly to Laoag and travel south by land.",
                    BudgetLevel = "Budget-friendly (affordable kalesa rides and local food).",
                    ImagePath = @"image\Vigan Heritage Village.png",
                    GradientTop = Color.FromArgb(112, 74, 48),
                    GradientBottom = Color.FromArgb(156, 112, 78)
                },
                new FamousPlaceItem
                {
                    Number = 8,
                    Name = "Intramuros",
                    Location = "Manila",
                    Tagline = "Historic walled city",
                    Description = "Intramuros is the historic \"Walled City\" of Manila that served as the seat of government during the Spanish colonial period. It is filled with centuries-old churches, museums, plazas, and thick stone fortifications. Thick walls and gates enclose a compact district packed with heritage landmarks. It offers an accessible cultural stop right in the heart of Metro Manila. Every corner holds stories from centuries of local and colonial history.",
                    BestTimeToVisit = "December to February (cooler weather).",
                    TopActivities = "Bamboo bike tours make exploring the historic streets and ramparts fun and eco-friendly. Visiting Fort Santiago and San Agustin Church lets you discover centuries of Philippine history. Dining at heritage cafes inside the walled district gives you a relaxing break between stops. Walking along the stone walls and gardens is great for history enthusiasts. You can also visit museums and galleries inside the district to learn more about art and heritage.",
                    Highlights = "Fort Santiago, San Agustin Church & Museum, Casa Manila, and Baluarte de San Diego.",
                    TravelTips = "Bring an umbrella or hat and stay hydrated when exploring outdoor courtyards and walls.",
                    GettingThere = "Located in central Manila; accessible via ride-hailing, jeepney, or LRT/MRT plus short transfer.",
                    BudgetLevel = "Budget-friendly (low museum entrance fees and bike rentals).",
                    ImagePath = @"image\Intramuros.png",
                    GradientTop = Color.FromArgb(82, 88, 98),
                    GradientBottom = Color.FromArgb(128, 136, 148)
                },
                new FamousPlaceItem
                {
                    Number = 9,
                    Name = "Taal Volcano and Lake",
                    Location = "Batangas",
                    Tagline = "Scenic crater lake",
                    Description = "Taal Volcano and Lake feature one of the world's smallest active volcanoes set within a scenic crater lake. Located in Batangas, it is best admired from the elevated ridge of neighboring Tagaytay City. The contrast of calm lake water, lush slopes, and highland air creates a relaxing getaway. It is a popular weekend escape for travelers coming from nearby provinces and Manila. Its panoramic views remain memorable in both clear mornings and misty afternoons.",
                    BestTimeToVisit = "December to May.",
                    TopActivities = "Ridge sightseeing and dining in Tagaytay offer cool breezes and sweeping views of the lake. Visiting Picnic Grove is a classic way to relax outdoors with family or friends. Eating hot bulalo is a favorite comfort meal in the cool highland weather. Taking photos of the crater lake and volcano island from ridge viewpoints is a must. You can also stop by local coffee shops and parks along the ridge to unwind.",
                    Highlights = "Tagaytay Ridge viewpoints, Taal Lake panorama, and People's Park in the Sky.",
                    TravelTips = "Check official volcano bulletins and enjoy ridge views from safe designated areas.",
                    GettingThere = "Travel by bus or private car from Manila or Batangas (such as Tanauan) to Tagaytay Ridge.",
                    BudgetLevel = "Budget-friendly to mid-range (ridge dining and park fees).",
                    ImagePath = @"image\Taal Volcano.png",
                    GradientTop = Color.FromArgb(26, 134, 130),
                    GradientBottom = Color.FromArgb(88, 184, 212)
                },
                new FamousPlaceItem
                {
                    Number = 10,
                    Name = "Coron",
                    Location = "Palawan",
                    Tagline = "Crystal lakes & wrecks",
                    Description = "Coron is renowned for its crystal-clear freshwater lakes, dramatic karst cliffs, and sunken World War II shipwrecks. It is a premier destination in northern Palawan for wreck diving, snorkeling, and island tours. Towering limestone walls surround quiet lagoons and clear swimming spots. Both above and below the water, the scenery feels wild and unforgettable. It appeals to adventure seekers as well as travelers who love calm waters.",
                    BestTimeToVisit = "October to May.",
                    TopActivities = "Swimming in Kayangan Lake and Barracuda Lake lets you float in clear, striking waters. Touring Twin Lagoon reveals dramatic limestone walls meeting warm and cool water layers. Shipwreck diving and snorkeling attract underwater explorers looking for historic wrecks and reefs. Island-hopping boat tours around Coron's coves complete the adventure. You can also relax on small beaches and lagoons between boat stops.",
                    Highlights = "Kayangan Lake, Twin Lagoon, Barracuda Lake, and Siete Pecados Marine Park.",
                    TravelTips = "Bring aqua shoes for rocky coves and keep cash handy for island environmental fees.",
                    GettingThere = "Fly to Francisco B. Reyes Airport (USU) in Busuanga, then take a van transfer to Coron town.",
                    BudgetLevel = "Mid-range (boat tours, diving gear, and environmental fees).",
                    ImagePath = @"image\Coron.png",
                    GradientTop = Color.FromArgb(20, 88, 120),
                    GradientBottom = Color.FromArgb(44, 138, 175)
                },
                new FamousPlaceItem
                {
                    Number = 11,
                    Name = "Batanes",
                    Location = "Cagayan Valley",
                    Tagline = "Rolling hills & cliffs",
                    Description = "Batanes is the northernmost province of the Philippines, characterized by rolling green hills, rugged coastal cliffs, and traditional Ivatan stone houses. It offers a quiet, unspoiled escape far from busy city crowds. Strong sea breezes, wide pastures, and dramatic coastlines define its peaceful character. Visitors often describe it as serene, scenic, and deeply refreshing. Its culture and scenery feel unlike anywhere else in the country.",
                    BestTimeToVisit = "March to June.",
                    TopActivities = "Visiting Basco Lighthouse offers sweeping ocean views and a peaceful coastal stop. Exploring Marlboro Hills (Racuh a Payaman) lets you walk across wide, windswept green pastures. Stopping by the Honesty Coffee Shop gives you a unique trust-based local experience. Driving along scenic coastal roads to see Ivatan stone houses is also a highlight. You can also visit boulder beaches and local viewpoints for quiet photo stops.",
                    Highlights = "Sabtang Island stone houses, Marlboro Hills, Basco Lighthouse, and Valugan Boulder Beach.",
                    TravelTips = "Flight schedules to Basco are weather-sensitive, so keep buffer days in your travel plan.",
                    GettingThere = "Fly to Basco Airport (BSO) and arrange tricycle or van tours around Batan and Sabtang islands.",
                    BudgetLevel = "Mid-range to high (limited flights and guided island transfers).",
                    ImagePath = @"image\Batanes.png",
                    GradientTop = Color.FromArgb(30, 100, 62),
                    GradientBottom = Color.FromArgb(52, 138, 86)
                },
                new FamousPlaceItem
                {
                    Number = 12,
                    Name = "Kawasan Falls",
                    Location = "Badian, Cebu",
                    Tagline = "Island escapes",
                    Description = "Kawasan Falls is a multi-tiered waterfall boasting cool, milky-turquoise waters nestled inside a tropical forest. Located in Badian, Cebu, it is one of the most popular adventure spots in southern Cebu. Lush greenery and rocky river paths surround the main waterfall basin and smaller tiers. It combines refreshing water with active outdoor fun. Travelers often pair it with other southern Cebu stops for a full adventure trip.",
                    BestTimeToVisit = "January to May.",
                    TopActivities = "Canyoneering downstream involves trekking, swimming, and navigating river paths through lush canyons. Cliff jumping into deep natural pools adds an adrenaline rush for adventurous travelers. Swimming in the cool turquoise cascade pools is refreshing after a day on the trail. You can also ride a bamboo raft near the falls for a fun photo moment. Relaxing near the water after a trek is a great way to cool down.",
                    Highlights = "Main turquoise waterfall basin, Matutinao River gorge, and canyoneering jumps.",
                    TravelTips = "Always wear a helmet and life vest and follow licensed guides during canyoneering.",
                    GettingThere = "Fly to Cebu (CEB) and ride a south-bound bus or van to Badian, Cebu.",
                    BudgetLevel = "Budget-friendly to mid-range (canyoneering gear and guide fees).",
                    ImagePath = @"image\Kawasan Falls.png",
                    GradientTop = Color.FromArgb(24, 92, 114),
                    GradientBottom = Color.FromArgb(38, 122, 146)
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

            pnlNavbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.White
            };
            pnlNavbar.Paint += (s, e) =>
            {
                using (Pen p = new Pen(Color.FromArgb(230, 234, 240)))
                {
                    e.Graphics.DrawLine(p, 0, pnlNavbar.Height - 1, pnlNavbar.Width, pnlNavbar.Height - 1);
                }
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

            Label lblBrand = new Label
            {
                Text = "AeroEase",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 25, 35),
                Location = new Point(82, 11),
                AutoSize = true
            };
            pnlNavbar.Controls.Add(lblBrand);

            Label lblSubBrand = new Label
            {
                Text = "Every Flight, A Better Experience",
                Font = new Font("Segoe UI", 8, FontStyle.Regular),
                ForeColor = Color.DimGray,
                Location = new Point(83, 35),
                AutoSize = true
            };
            pnlNavbar.Controls.Add(lblSubBrand);

            Label lblNavMenu = new Label
            {
                Text = "Home      Destinations      Services",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 35, 45),
                Location = new Point(410, 23),
                AutoSize = true
            };
            pnlNavbar.Controls.Add(lblNavMenu);

            pnlGridContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 247, 250),
                Padding = new Padding(60, 25, 60, 20),
                AutoScroll = true
            };
            this.Controls.Add(pnlGridContainer);
            pnlGridContainer.BringToFront();

            Label lblEyebrow = new Label
            {
                Text = "EXPLORE SOMEWHERE NEW",
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.FromArgb(212, 154, 42),
                Location = new Point(65, 22),
                AutoSize = true
            };
            pnlGridContainer.Controls.Add(lblEyebrow);

            Label lblSectionTitle = new Label
            {
                Text = "Popular destinations",
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 28, 36),
                Location = new Point(62, 40),
                AutoSize = true
            };
            pnlGridContainer.Controls.Add(lblSectionTitle);

            Label lblHint = new Label
            {
                Text = "Click any destination card to view image and details",
                Font = new Font("Segoe UI", 9, FontStyle.Italic),
                ForeColor = Color.Gray,
                Location = new Point(65, 76),
                AutoSize = true
            };
            pnlGridContainer.Controls.Add(lblHint);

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

            lblDetailTitle = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 28, 36),
                Margin = new Padding(0, 0, 0, 4)
            };
            flpDetailContent.Controls.Add(lblDetailTitle);

            lblDetailLocation = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(212, 154, 42),
                Margin = new Padding(0, 0, 0, 8)
            };
            flpDetailContent.Controls.Add(lblDetailLocation);

            lblDetailDesc = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(55, 65, 81),
                Margin = new Padding(0, 0, 0, 10)
            };
            flpDetailContent.Controls.Add(lblDetailDesc);

            lblDetailBestTime = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(20, 95, 115),
                Margin = new Padding(0, 0, 0, 8)
            };
            flpDetailContent.Controls.Add(lblDetailBestTime);

            lblDetailActivities = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(30, 35, 45),
                Margin = new Padding(0, 0, 0, 10)
            };
            flpDetailContent.Controls.Add(lblDetailActivities);

            lblDetailHighlights = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 100, 62),
                Margin = new Padding(0, 0, 0, 8)
            };
            flpDetailContent.Controls.Add(lblDetailHighlights);

            lblDetailGettingThere = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(24, 92, 114),
                Margin = new Padding(0, 0, 0, 8)
            };
            flpDetailContent.Controls.Add(lblDetailGettingThere);

            lblDetailBudget = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(112, 74, 48),
                Margin = new Padding(0, 0, 0, 8)
            };
            flpDetailContent.Controls.Add(lblDetailBudget);

            lblDetailTips = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(730, 0),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                ForeColor = Color.FromArgb(75, 85, 99),
                Margin = new Padding(0, 0, 0, 4)
            };
            flpDetailContent.Controls.Add(lblDetailTips);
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

            string[] candidates = new[]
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
                    {
                        e.Graphics.DrawRectangle(borderPen, 0, 0, card.Width - 1, card.Height - 1);
                    }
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
                            pbThumb.ClientRectangle,
                            place.GradientTop,
                            place.GradientBottom,
                            LinearGradientMode.Vertical))
                        {
                            e.Graphics.FillRectangle(brush, pbThumb.ClientRectangle);
                        }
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
                    place.GradientTop,
                    place.GradientBottom,
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(brush, 0, 0, banner.Width, banner.Height);
                    using (Font f = new Font("Segoe UI", 16, FontStyle.Bold))
                    using (SolidBrush textBrush = new SolidBrush(Color.White))
                    {
                        StringFormat sf = new StringFormat
                        {
                            Alignment = StringAlignment.Center,
                            LineAlignment = StringAlignment.Center
                        };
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