#include "MainForm.h"
#include "DestinationDetailForm.h"
#include "Database.h"
#include "Theme.h"
#include "Reports.h"
#include "LoginForm.h"
#include "RegisterForm.h"

#using <System.dll>
#using <System.Data.dll>
#using <System.Drawing.dll>
#using <System.Windows.Forms.dll>

namespace AeroEasePassenger {

	using namespace System::Runtime::InteropServices;

	private ref class ContentRedraw abstract sealed {
	public:
		literal int WM_SETREDRAW = 0x000B;
		[DllImport("user32.dll", EntryPoint = "SendMessageW")]
		static IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);
		static void Freeze(Control^ c, bool freeze) {
			if (c == nullptr || !c->IsHandleCreated) return;
			SendMessage(c->Handle, WM_SETREDRAW, freeze ? IntPtr::Zero : (IntPtr)1, IntPtr::Zero);
		}
	};

	using namespace System::Data;
	using namespace System::Collections::Generic;

	static void AddConfirmRowAt(Panel^ section, int rowY, int x, int w, String^ caption, String^ value) {
		Label^ cap = Theme::Caption(caption);
		cap->SetBounds(x, rowY, w, 20);
		Label^ val = gcnew Label();
		val->Text = value;
		val->Font = Theme::PageBody();
		val->ForeColor = Theme::Ink();
		val->AutoSize = false;
		val->UseMnemonic = false;
		val->SetBounds(x, rowY + 22, w, 36);
		section->Controls->Add(cap);
		section->Controls->Add(val);
	}

	static void AddConfirmRow(Panel^ section, int% rowY, int sectionW, String^ caption, String^ value) {
		AddConfirmRowAt(section, rowY, 0, sectionW, caption, value);
		rowY += 66;
	}

	static void FinishConfirmSection(Panel^ section, int rowY) {
		section->Height = rowY + 12;
	}

	static Panel^ MakeConfirmSection(int x, int y, int w, String^ title, int% rowY) {
		Panel^ section = gcnew Panel();
		section->BackColor = Color::Transparent;
		section->Location = Point(x, y);
		section->Width = w;
		Label^ hdr = gcnew Label();
		hdr->Text = title;
		hdr->Font = Theme::Section();
		hdr->ForeColor = Theme::Navy();
		hdr->AutoSize = false;
		hdr->UseMnemonic = false;
		hdr->SetBounds(0, 0, w, 34);
		Panel^ rule = gcnew Panel();
		rule->BackColor = Theme::Line();
		rule->SetBounds(0, 38, w, 1);
		section->Controls->Add(hdr);
		section->Controls->Add(rule);
		rowY = 52;
		return section;
	}

	static int AddPayPriceRow(Panel^ card, int rowY, int cardW, String^ title, Label^% amountOut) {
		int amtW = Math::Max(112, cardW * 44 / 100);
		int titleW = Math::Max(96, cardW - amtW);
		Label^ titleLabel = gcnew Label();
		titleLabel->Text = title;
		titleLabel->Font = Theme::PageBody();
		titleLabel->ForeColor = Theme::Ink();
		titleLabel->AutoSize = false;
		titleLabel->UseMnemonic = false;
		titleLabel->SetBounds(0, rowY, titleW, 28);
		amountOut = gcnew Label();
		amountOut->Font = Theme::PageBody();
		amountOut->ForeColor = Theme::Ink();
		amountOut->AutoSize = false;
		amountOut->UseMnemonic = false;
		amountOut->TextAlign = ContentAlignment::MiddleRight;
		amountOut->SetBounds(titleW, rowY, amtW, 28);
		card->Controls->Add(titleLabel);
		card->Controls->Add(amountOut);
		return rowY + 32;
	}

	ref class PassengerDialog : Form {
	public:
		bool Saved;
		PassengerDialog(int ownerId, BookingView^ booking) {
			this->ownerId = ownerId;
			Text = L"Update passenger";
			FormBorderStyle = ::System::Windows::Forms::FormBorderStyle::FixedDialog;
			StartPosition = FormStartPosition::CenterParent;
			MaximizeBox = false;
			MinimizeBox = false;
			ClientSize = System::Drawing::Size(460, 420);
			BackColor = Color::White;
			Font = Theme::Body();
			this->booking = booking;

			Label^ title = gcnew Label();
			title->Text = L"Passenger on " + booking->Pnr;
			title->Font = Theme::Section();
			title->ForeColor = Theme::Navy();
			Theme::StyleFormHeading(title);
			title->SetBounds(24, 18, 410, 32);

			first = Theme::Field();
			last = Theme::Field();
			first->Text = booking->Passenger->Split(' ')[0];
			int space = booking->Passenger->IndexOf(L' ');
			last->Text = space > 0 ? booking->Passenger->Substring(space + 1) : L"";
			first->SetBounds(24, 78, 190, 30);
			last->SetBounds(230, 78, 200, 30);
			Label^ firstLabel = Theme::Caption(L"FIRST NAME");
			Label^ lastLabel = Theme::Caption(L"LAST NAME");
			Theme::PinCaption(firstLabel);
			Theme::PinCaption(lastLabel);
			firstLabel->SetBounds(24, 58, 190, 20);
			lastLabel->SetBounds(230, 58, 200, 20);

			dob = Theme::DateField();
			dob->Value = booking->Dob;
			dob->MaxDate = DateTime::Today;
			dob->SetBounds(24, 140, 190, 30);
			Label^ dobLabel = Theme::Caption(L"DATE OF BIRTH");
			Theme::PinCaption(dobLabel);
			dobLabel->SetBounds(24, 120, 190, 20);

			nation = Theme::Picker();
			nation->Items->AddRange(gcnew array<Object^>{ L"Filipino", L"American", L"Australian", L"British", L"Canadian", L"Chinese", L"Japanese", L"Korean", L"Singaporean" });
			nation->SelectedItem = booking->Nationality;
			if (nation->SelectedIndex < 0) nation->SelectedIndex = 0;
			nation->SetBounds(230, 140, 200, 30);
			Label^ nationLabel = Theme::Caption(L"NATIONALITY");
			Theme::PinCaption(nationLabel);
			nationLabel->SetBounds(230, 120, 200, 20);

			gender = Theme::Picker();
			gender->Items->AddRange(gcnew array<Object^>{ L"Female", L"Male", L"Unspecified" });
			gender->SelectedItem = booking->Gender;
			if (gender->SelectedIndex < 0) gender->SelectedIndex = 0;
			gender->SetBounds(24, 202, 190, 30);
			Label^ genderLabel = Theme::Caption(L"GENDER");
			Theme::PinCaption(genderLabel);
			genderLabel->SetBounds(24, 182, 190, 20);

			docType = Theme::Picker();
			docType->Items->AddRange(gcnew array<Object^>{ L"Passport", L"Philippine National ID", L"Driver's License" });
			docNo = Theme::Field();
			docNo->MaxLength = 20;
			String^ document = booking->Document == nullptr ? L"" : booking->Document;
			int docSpace = document->IndexOf(L' ');
			if (docSpace > 0) {
				docType->SelectedItem = document->Substring(0, docSpace);
				docNo->Text = document->Substring(docSpace + 1);
			}
			if (docType->SelectedIndex < 0) docType->SelectedIndex = 0;
			docType->SetBounds(24, 264, 190, 30);
			docNo->SetBounds(230, 264, 200, 30);
			Label^ typeLabel = Theme::Caption(L"DOCUMENT");
			Label^ noLabel = Theme::Caption(L"NUMBER");
			Theme::PinCaption(typeLabel);
			Theme::PinCaption(noLabel);
			typeLabel->SetBounds(24, 244, 190, 20);
			noLabel->SetBounds(230, 244, 200, 20);

			notice = gcnew Label();
			notice->ForeColor = Theme::Danger();
			notice->Font = Theme::Small();
			notice->SetBounds(24, 304, 410, 32);

			Button^ save = Theme::GoldButton(L"Save changes", 160);
			save->SetBounds(270, 352, 160, 40);
			save->Click += gcnew EventHandler(this, &PassengerDialog::SaveClick);
			Controls->AddRange(gcnew array<Control^>{ title, firstLabel, first, lastLabel, last, dobLabel, dob, nationLabel, nation, genderLabel, gender, typeLabel, docType, noLabel, docNo, notice, save });
			AcceptButton = save;
		}

	private:
		int ownerId;
		BookingView^ booking;
		TextBox^ first;
		TextBox^ last;
		DateTimePicker^ dob;
		ComboBox^ nation;
		ComboBox^ gender;
		ComboBox^ docType;
		TextBox^ docNo;
		Label^ notice;

		void SaveClick(Object^, EventArgs^) {
			notice->Text = L"";
			if (first->Text->Trim()->Length < 1 || last->Text->Trim()->Length < 1) {
				notice->Text = L"Enter the passenger's first and last name.";
				return;
			}
			if (docNo->Text->Trim()->Length < 5) {
				notice->Text = L"Enter the document number.";
				return;
			}
			if (dob->Value.Date > DateTime::Today) {
				notice->Text = L"Date of birth cannot be in the future.";
				return;
			}
			String^ error = nullptr;
			if (!Database::UpdatePassenger(ownerId, booking->ReservationId, first->Text, last->Text, dob->Value, gender->Text, nation->Text, docType->Text, docNo->Text, error)) {
				notice->Text = error;
				return;
			}
			Saved = true;
			DialogResult = ::System::Windows::Forms::DialogResult::OK;
		}
	};

	MainForm::MainForm(Session^ current) {
		session = current;
		LoggedOut = false;
		prefFrom = L"MNL";
		prefTo = L"MPH";
		prefDay = DateTime::Today.AddDays(1);
		prefCabin = L"Economy";
		prefSort = L"Departure";
		heroIndex = 0;
		destinationAutoTimer = nullptr;
		destinationAnimTimer = nullptr;
		destinationSlideStrip = nullptr;
		destinationSlideViewport = nullptr;
		destinationSlideIndex = 0;
		destinationSlideTarget = 0;
		destinationSlideCount = 0;
		destinationSlidePageW = 0;
		destinationAnimProgress = 0.0f;
		destinationSlideHost = nullptr;
		heroFiles = gcnew array<String^>{ Theme::BannerFile() };
		heroBackdrop = nullptr;
		heroBackdropW = 0;
		heroBackdropH = 0;
		homeLayoutW = -1;
		homeLayoutHeroH = -1;
		homeScrollRestoreY = 0;
		homePreserveScroll = false;
		popularFlightsLoaded = false;
		homeAfterPaintQueued = false;
		cachedHomePage = nullptr;
		cachedBookPage = nullptr;
		Text = L"AeroEase";
		StartPosition = FormStartPosition::CenterScreen;
		WindowState = FormWindowState::Maximized;
		Rectangle work = Screen::PrimaryScreen->WorkingArea;
		MinimumSize = System::Drawing::Size(Math::Min(1024, work.Width), Math::Min(640, work.Height));
		BackColor = Color::White;
		Font = Theme::Body();
		DoubleBuffered = true;
		nameTip = gcnew ToolTip();
		nameTip->ShowAlways = true;
		heroTimer = gcnew Timer();
		heroTimer->Interval = 4800;
		heroTimer->Tick += gcnew EventHandler(this, &MainForm::HeroTick);
		FormClosed += gcnew FormClosedEventHandler(this, &MainForm::OnClosed);
		Shown += gcnew EventHandler(this, &MainForm::MainFormShown);
		BuildShell();
		ShowHome();
	}

	void MainForm::ClearHeroBackdrop() {
		if (heroBackdrop != nullptr) {
			delete heroBackdrop;
			heroBackdrop = nullptr;
		}
		heroBackdropW = 0;
		heroBackdropH = 0;
	}

	void MainForm::EnsureHeroBackdrop(int w, int h, String^ file) {
		if (w <= 0 || h <= 0) return;
		if (heroBackdrop != nullptr && heroBackdropW == w && heroBackdropH == h) return;
		ClearHeroBackdrop();
		heroBackdropW = w;
		heroBackdropH = h;
		heroBackdrop = Theme::BakeBannerFrame(Theme::LoadImage(file), Rectangle(0, 0, w, h), false);
	}

	void MainForm::OnClosed(Object^, FormClosedEventArgs^) {
		if (heroTimer != nullptr) heroTimer->Stop();
		StopDestinationSlideshow();
		DiscardHomeCache();
		DiscardBookCache();
		ClearHeroBackdrop();
	}

	void MainForm::DiscardHomeCache() {
		if (cachedHomePage == nullptr) return;
		Panel^ stale = cachedHomePage;
		cachedHomePage = nullptr;
		if (homePage == stale)
			homePage = nullptr;
		if (heroPanel != nullptr && stale->Controls->Contains(heroPanel))
			heroPanel = nullptr;
		Control^ parent = stale->Parent;
		if (parent != nullptr)
			parent->Controls->Remove(stale);
		delete stale;
	}

	void MainForm::DiscardBookCache() {
		if (cachedBookPage != nullptr) {
			delete cachedBookPage;
			cachedBookPage = nullptr;
		}
	}

	void MainForm::BindBookRefs(Panel^ page) {
		Panel^ inner = page->Controls->ContainsKey(L"bookInner")
			? dynamic_cast<Panel^>(page->Controls[L"bookInner"]) : nullptr;
		if (inner == nullptr) return;
		homeFrom = inner->Controls->ContainsKey(L"bookFrom")
			? dynamic_cast<ComboBox^>(inner->Controls[L"bookFrom"]) : nullptr;
		homeTo = inner->Controls->ContainsKey(L"bookTo")
			? dynamic_cast<ComboBox^>(inner->Controls[L"bookTo"]) : nullptr;
		homeDate = inner->Controls->ContainsKey(L"bookDate")
			? dynamic_cast<DateTimePicker^>(inner->Controls[L"bookDate"]) : nullptr;
		homeCabin = inner->Controls->ContainsKey(L"bookCabin")
			? dynamic_cast<ComboBox^>(inner->Controls[L"bookCabin"]) : nullptr;
	}

	void MainForm::FinishBookMount(Panel^ page) {
		if (page == nullptr) return;
		ContentRedraw::Freeze(page, true);
		BannerWidthSync(page, nullptr);
		page->Visible = true;
		ContentRedraw::Freeze(page, false);
		if (content != nullptr)
			content->Refresh();
	}

	void MainForm::BindHomeRefs(Panel^ page) {
		homePage = page;
		heroPanel = page->Controls->ContainsKey(L"homeHero")
			? dynamic_cast<BufferedPanel^>(page->Controls[L"homeHero"]) : nullptr;
		homeFlow = page->Controls->ContainsKey(L"homeDestFlow")
			? dynamic_cast<FlowLayoutPanel^>(page->Controls[L"homeDestFlow"]) : nullptr;
		servicesBand = page->Controls->ContainsKey(L"homeServicesBand")
			? dynamic_cast<Panel^>(page->Controls[L"homeServicesBand"]) : nullptr;
		perksBand = page->Controls->ContainsKey(L"homePerksBand")
			? dynamic_cast<Panel^>(page->Controls[L"homePerksBand"]) : nullptr;
		beforeFlyBand = page->Controls->ContainsKey(L"homeBeforeFlyBand")
			? dynamic_cast<Panel^>(page->Controls[L"homeBeforeFlyBand"]) : nullptr;
		popularFlightsBand = page->Controls->ContainsKey(L"homePopularFlightsBand")
			? dynamic_cast<Panel^>(page->Controls[L"homePopularFlightsBand"]) : nullptr;
		homeBookCtaBand = page->Controls->ContainsKey(L"homeBookCtaBand")
			? dynamic_cast<Panel^>(page->Controls[L"homeBookCtaBand"]) : nullptr;
		popularFlightsTitle = popularFlightsBand != nullptr && popularFlightsBand->Controls->Count > 1
			? dynamic_cast<Label^>(popularFlightsBand->Controls[1]) : nullptr;
		popularFlightsFlow = popularFlightsBand != nullptr
			? dynamic_cast<FlowLayoutPanel^>(popularFlightsBand->Controls[L"popularFlightsFlow"]) : nullptr;
		if (popularFlightsFlow == nullptr && popularFlightsBand != nullptr) {
			for each (Control^ c in popularFlightsBand->Controls) {
				FlowLayoutPanel^ fl = dynamic_cast<FlowLayoutPanel^>(c);
				if (fl != nullptr) {
					popularFlightsFlow = fl;
					break;
				}
			}
		}
		serviceFlow = servicesBand != nullptr
			? dynamic_cast<FlowLayoutPanel^>(servicesBand->Controls[L"serviceFlow"]) : nullptr;
		if (serviceFlow == nullptr && servicesBand != nullptr) {
			for each (Control^ c in servicesBand->Controls) {
				FlowLayoutPanel^ fl = dynamic_cast<FlowLayoutPanel^>(c);
				if (fl != nullptr) { serviceFlow = fl; break; }
			}
		}
		perkFlow = perksBand != nullptr
			? dynamic_cast<FlowLayoutPanel^>(perksBand->Controls[L"perkFlow"]) : nullptr;
		if (perkFlow == nullptr && perksBand != nullptr) {
			for each (Control^ c in perksBand->Controls) {
				FlowLayoutPanel^ fl = dynamic_cast<FlowLayoutPanel^>(c);
				if (fl != nullptr) { perkFlow = fl; break; }
			}
		}
		servicesTitle = servicesBand != nullptr && servicesBand->Controls->Count > 1
			? dynamic_cast<Label^>(servicesBand->Controls[1]) : nullptr;
		perksTitle = perksBand != nullptr && perksBand->Controls->Count > 1
			? dynamic_cast<Label^>(perksBand->Controls[1]) : nullptr;
		placesTitle = page->Controls->ContainsKey(L"placesTitle")
			? dynamic_cast<Label^>(page->Controls[L"placesTitle"]) : nullptr;
		homeBookCenterButton = homeBookCtaBand != nullptr && homeBookCtaBand->Controls->Count > 0
			? dynamic_cast<Button^>(homeBookCtaBand->Controls[0]) : nullptr;
	}

	Button^ MainForm::MakeNav(String^ text, String^ key) {
		Button^ button = gcnew Button();
		button->Text = text;
		button->Tag = key;
		button->AutoSize = true;
		button->MinimumSize = System::Drawing::Size(88, 44);
		button->Padding = System::Windows::Forms::Padding(12, 8, 12, 8);
		button->Margin = System::Windows::Forms::Padding(2, 0, 2, 0);
		button->TextAlign = ContentAlignment::MiddleCenter;
		button->FlatStyle = FlatStyle::Flat;
		button->FlatAppearance->BorderSize = 0;
		button->FlatAppearance->MouseOverBackColor = Color::FromArgb(0, 130, 145);
		button->FlatAppearance->MouseDownBackColor = Theme::NavyDeep();
		button->BackColor = Theme::Navy();
		button->ForeColor = Color::FromArgb(210, 236, 242);
		button->Font = Theme::Body();
		button->Cursor = Cursors::Hand;
		button->Click += gcnew EventHandler(this, &MainForm::NavClick);
		navFlow->Controls->Add(button);
		return button;
	}

	void MainForm::BuildShell() {
		content = gcnew BufferedPanel();
		content->Dock = DockStyle::Fill;
		content->BackColor = Color::White;
		content->Padding = System::Windows::Forms::Padding(0);
		content->Margin = System::Windows::Forms::Padding(0);
		content->Resize += gcnew EventHandler(this, &MainForm::ContentResized);
		Resize += gcnew EventHandler(this, &MainForm::ContentResized);

		Panel^ line = gcnew Panel();
		line->Dock = DockStyle::Top;
		line->Height = 1;
		line->BackColor = Theme::Line();

		headerBar = gcnew Panel();
		headerBar->Dock = DockStyle::Top;
		headerBar->Height = 104;
		headerBar->BackColor = Theme::Navy();

		AeroLogo^ logo = gcnew AeroLogo(true);
		logo->Dock = DockStyle::Left;
		logo->Width = 360;
		logo->Padding = System::Windows::Forms::Padding(0);

		navHost = gcnew Panel();
		navHost->Dock = DockStyle::Fill;
		navHost->BackColor = Theme::Navy();
		navFlow = gcnew FlowLayoutPanel();
		navFlow->AutoSize = true;
		navFlow->AutoSizeMode = System::Windows::Forms::AutoSizeMode::GrowAndShrink;
		navFlow->WrapContents = false;
		navFlow->FlowDirection = FlowDirection::LeftToRight;
		navFlow->BackColor = Theme::Navy();
		navHost->Controls->Add(navFlow);

		mainNav = gcnew array<Button^>{
			MakeNav(L"Home", L"home"),
			MakeNav(L"Book", L"book"),
			MakeNav(L"My trips", L"trips"),
			MakeNav(L"Check-In", L"checkin"),
			MakeNav(L"Reports", L"reports"),
			MakeNav(L"Profile", L"profile"),
			MakeNav(L"Backup", L"data")
		};

		whoLabel = gcnew Label();
		whoLabel->ForeColor = Color::White;
		whoLabel->Font = Theme::ButtonFont();
		whoLabel->TextAlign = ContentAlignment::MiddleRight;
		whoLabel->AutoEllipsis = false;

		loginButton = gcnew Button();
		loginButton->Text = L"Login";
		loginButton->FlatStyle = FlatStyle::Flat;
		loginButton->FlatAppearance->BorderSize = 0;
		loginButton->BackColor = Color::White;
		loginButton->ForeColor = Theme::Ink();
		loginButton->Font = Theme::ButtonFont();
		loginButton->Cursor = Cursors::Hand;
		loginButton->Size = System::Drawing::Size(96, 36);
		loginButton->Click += gcnew EventHandler(this, &MainForm::OpenLoginClick);

		registerButton = gcnew Button();
		registerButton->Text = L"Register";
		registerButton->FlatStyle = FlatStyle::Flat;
		registerButton->FlatAppearance->BorderSize = 0;
		registerButton->BackColor = Theme::NavyDeep();
		registerButton->ForeColor = Color::White;
		registerButton->Font = Theme::ButtonFont();
		registerButton->Cursor = Cursors::Hand;
		registerButton->Size = System::Drawing::Size(112, 36);
		registerButton->Click += gcnew EventHandler(this, &MainForm::OpenRegisterClick);

		signOutButton = gcnew Button();
		signOutButton->Text = L"Sign out";
		signOutButton->FlatStyle = FlatStyle::Flat;
		signOutButton->FlatAppearance->BorderSize = 1;
		signOutButton->FlatAppearance->BorderColor = Color::FromArgb(180, 255, 255, 255);
		signOutButton->BackColor = Theme::NavyDeep();
		signOutButton->ForeColor = Color::White;
		signOutButton->Font = Theme::ButtonFont();
		signOutButton->Cursor = Cursors::Hand;
		signOutButton->Size = System::Drawing::Size(104, 36);
		signOutButton->Click += gcnew EventHandler(this, &MainForm::SignOutClick);

		accountBar = gcnew Panel();
		accountBar->Name = L"account";
		accountBar->Dock = DockStyle::Right;
		accountBar->Width = 260;
		accountBar->BackColor = Theme::Navy();
		accountBar->Controls->Add(whoLabel);
		accountBar->Controls->Add(loginButton);
		accountBar->Controls->Add(registerButton);
		accountBar->Controls->Add(signOutButton);

		headerBar->Controls->Add(navHost);
		headerBar->Controls->Add(accountBar);
		headerBar->Controls->Add(logo);
		headerBar->Resize += gcnew EventHandler(this, &MainForm::LayoutChrome);
		navHost->Resize += gcnew EventHandler(this, &MainForm::LayoutChrome);
		accountBar->Resize += gcnew EventHandler(this, &MainForm::LayoutChrome);

		Panel^ accent = gcnew Panel();
		accent->Dock = DockStyle::Top;
		accent->Height = 1;
		accent->BackColor = Theme::Line();

		Controls->Add(content);
		Controls->Add(line);
		Controls->Add(accent);
		Controls->Add(headerBar);
		navKey = L"home";
		ApplyAccount();
		LayoutChrome(nullptr, nullptr);
	}

	void MainForm::LayoutNav() {
		if (navHost == nullptr || navFlow == nullptr || headerBar == nullptr) return;
		const int logoW = 360;
		int hostW = Math::Max(200, navHost->Width - 8);
		int hostH = navHost->Height;
		if (hostH < 48) hostH = headerBar->Height;
		navFlow->WrapContents = hostW < 640;
		navFlow->MaximumSize = System::Drawing::Size(hostW, Math::Max(44, hostH - 8));
		navFlow->PerformLayout();
		int flowW = navFlow->GetPreferredSize(System::Drawing::Size(hostW, 0)).Width;
		int flowH = navFlow->GetPreferredSize(System::Drawing::Size(hostW, 0)).Height;
		if (flowW <= 0) flowW = navFlow->Width;
		if (flowH <= 0) flowH = navFlow->Height;
		int xInBar = (headerBar->Width - flowW) / 2;
		int x = xInBar - logoW;
		int minX = 4;
		int maxX = Math::Max(minX, hostW - flowW - 4);
		x = Math::Max(minX, Math::Min(maxX, x));
		int y = Math::Max(4, (hostH - flowH) / 2);
		navFlow->SetBounds(x, y, flowW, flowH);
	}

	void MainForm::LayoutAccount() {
		if (accountBar == nullptr) return;
		bool signedIn = session != nullptr;
		int h = accountBar->Height;
		if (h < 48 && headerBar != nullptr) h = headerBar->Height;
		const int btnH = 36;
		int y = Math::Max(8, (h - btnH) / 2);
		const int padR = 14;
		const int gap = 8;
		if (signedIn) {
			Theme::EnsureButtonFitsText(signOutButton, 24, 0);
			signOutButton->Height = btnH;
			int signW = signOutButton->Width;
			int nameW = TextRenderer::MeasureText(whoLabel->Text, whoLabel->Font).Width;
			accountBar->Width = Math::Max(300, signW + nameW + 56);
			signOutButton->SetBounds(accountBar->Width - signW - padR, y, signW, btnH);
			whoLabel->SetBounds(10, y, signOutButton->Left - gap - 10, btnH);
		}
		else {
			Theme::EnsureButtonFitsText(loginButton, 24, 0);
			Theme::EnsureButtonFitsText(registerButton, 24, 0);
			loginButton->Height = btnH;
			registerButton->Height = btnH;
			int loginW = loginButton->Width;
			int regW = registerButton->Width;
			accountBar->Width = loginW + regW + gap + padR + 10;
			registerButton->SetBounds(accountBar->Width - regW - padR, y, regW, btnH);
			loginButton->SetBounds(registerButton->Left - gap - loginW, y, loginW, btnH);
		}
	}

	void MainForm::LayoutChrome(Object^, EventArgs^) {
		LayoutNav();
		LayoutAccount();
	}

	void MainForm::Mount(Control^ page) {
		bool remountHome = cachedHomePage != nullptr && page == cachedHomePage;
		bool remountBook = cachedBookPage != nullptr && page == cachedBookPage;
		ContentRedraw::Freeze(content, true);
		if (content != nullptr)
			content->SuspendLayout();
		onHome = false;
		if (!remountHome) {
			popularFlightsLoaded = false;
			homeAfterPaintQueued = false;
			ClearHeroBackdrop();
			heroPanel = nullptr;
			homePage = nullptr;
			homeFlow = nullptr;
			servicesBand = nullptr;
			perksBand = nullptr;
			beforeFlyBand = nullptr;
		}
		heroSearch = nullptr;
		heroSearchButton = nullptr;
		while (content->Controls->Count > 0) {
			Control^ child = content->Controls[0];
			content->Controls->RemoveAt(0);
			if (child != cachedHomePage && child != cachedBookPage)
				delete child;
		}
		page->Dock = DockStyle::Fill;
		content->Controls->Add(page);
		if (content != nullptr) {
			if (remountHome || page == cachedHomePage)
				content->BackColor = Color::White;
			else if (dynamic_cast<PageBackdropPanel^>(page) != nullptr)
				content->BackColor = Theme::GoldSoft();
			content->ResumeLayout(false);
			content->PerformLayout();
		}
		ContentRedraw::Freeze(content, false);
		if (content != nullptr)
			content->Refresh();
	}

	Panel^ MainForm::Canvas() {
		PageBackdropPanel^ page = gcnew PageBackdropPanel();
		page->AutoScroll = true;
		page->Resize += gcnew EventHandler(this, &MainForm::BannerWidthSync);
		return page;
	}

	Panel^ MainForm::PlainCanvas() {
		return gcnew HomeScrollPanel();
	}

	void MainForm::ContentResized(Object^, EventArgs^) {
		if (!onHome || homePage == nullptr) return;
		int w = HomePageWidth();
		int heroH = Math::Min(500, Math::Max(400, w * 44 / 100));
		if (w == homeLayoutW && heroH == homeLayoutHeroH && homeLayoutW > 0) return;
		LayoutHome(nullptr, nullptr);
	}

	int MainForm::HomePageWidth() {
		if (homePage != nullptr && homePage->IsHandleCreated && homePage->ClientSize.Width > 80)
			return homePage->ClientSize.Width;
		if (content != nullptr && content->IsHandleCreated && content->ClientSize.Width > 80)
			return content->ClientSize.Width;
		if (IsHandleCreated && ClientSize.Width > 80)
			return ClientSize.Width;
		return 720;
	}

	void MainForm::BannerWidthSync(Object^ sender, EventArgs^) {
		Panel^ page = dynamic_cast<Panel^>(sender);
		if (page == nullptr) return;
		int w = Math::Max(360, page->ClientSize.Width);
		if (content != nullptr && content->ClientSize.Width > w)
			w = content->ClientSize.Width;
		int maxBottom = 0;
		for each (Control^ child in page->Controls) {
			BannerHeader^ band = dynamic_cast<BannerHeader^>(child);
			if (band != nullptr) {
				band->Width = w;
				maxBottom = Math::Max(maxBottom, band->Bottom);
				continue;
			}
			BufferedPanel^ inner = dynamic_cast<BufferedPanel^>(child);
			if (inner != nullptr && inner->Dock == DockStyle::None && inner->Left < 4) {
				inner->Left = 0;
				inner->Width = w;
				maxBottom = Math::Max(maxBottom, inner->Bottom);
			}
		}
		int docH = maxBottom > 0 ? maxBottom + 24 : 0;
		int viewH = page->ClientSize.Height;
		if (docH > 0 && viewH > 0 && docH <= viewH)
			page->AutoScrollMinSize = System::Drawing::Size(0, 0);
		else
			page->AutoScrollMinSize = System::Drawing::Size(w, docH);
	}

	void MainForm::StopDestinationSlideshow() {
		if (destinationAutoTimer != nullptr) {
			destinationAutoTimer->Stop();
			delete destinationAutoTimer;
			destinationAutoTimer = nullptr;
		}
		if (destinationAnimTimer != nullptr) {
			destinationAnimTimer->Stop();
			delete destinationAnimTimer;
			destinationAnimTimer = nullptr;
		}
		destinationSlideStrip = nullptr;
		destinationSlideViewport = nullptr;
		destinationSlideHost = nullptr;
		destinationSlideCount = 0;
	}

	bool MainForm::DestinationBannerHovered() {
		if (destinationSlideHost == nullptr || !destinationSlideHost->Visible) return false;
		try {
			Point local = destinationSlideHost->PointToClient(Control::MousePosition);
			return destinationSlideHost->ClientRectangle.Contains(local);
		}
		catch (Exception^) {
			return false;
		}
	}

	void MainForm::DestinationAutoTimerStartIfHovering() {
		if (destinationAutoTimer == nullptr || destinationSlideCount <= 1) return;
		if (DestinationBannerHovered() && (destinationAnimTimer == nullptr || !destinationAnimTimer->Enabled))
			destinationAutoTimer->Start();
	}

	void MainForm::BeginDestinationSlide(int nextIndex) {
		if (destinationSlideStrip == nullptr || destinationSlideCount <= 1) return;
		if (nextIndex < 0) nextIndex = destinationSlideCount - 1;
		if (nextIndex >= destinationSlideCount) nextIndex = 0;
		if (nextIndex == destinationSlideIndex && destinationAnimTimer != nullptr && destinationAnimTimer->Enabled) return;
		destinationSlideTarget = nextIndex;
		destinationAnimFromLeft = destinationSlideStrip->Left;
		destinationAnimToLeft = -nextIndex * destinationSlidePageW;
		destinationAnimProgress = 0.0f;
		if (destinationAutoTimer != nullptr) destinationAutoTimer->Stop();
		if (destinationAnimTimer != nullptr) destinationAnimTimer->Start();
	}

	void MainForm::DestinationAutoTick(Object^, EventArgs^) {
		if (destinationSlideCount <= 1) return;
		if (!DestinationBannerHovered()) return;
		BeginDestinationSlide(destinationSlideIndex + 1);
	}

	void MainForm::DestinationSlidePrevClick(Object^, EventArgs^) {
		BeginDestinationSlide(destinationSlideIndex - 1);
	}

	void MainForm::DestinationSlideNextClick(Object^, EventArgs^) {
		BeginDestinationSlide(destinationSlideIndex + 1);
	}

	void MainForm::DestinationAnimTick(Object^, EventArgs^) {
		if (destinationSlideStrip == nullptr) return;
		destinationAnimProgress += 0.07f;
		if (destinationAnimProgress >= 1.0f) {
			destinationSlideStrip->Left = destinationAnimToLeft;
			destinationSlideIndex = destinationSlideTarget;
			if (destinationAnimTimer != nullptr) destinationAnimTimer->Stop();
			DestinationAutoTimerStartIfHovering();
			return;
		}
		float t = destinationAnimProgress;
		float eased = t * t * (3.0f - 2.0f * t);
		int left = (int)(destinationAnimFromLeft + (destinationAnimToLeft - destinationAnimFromLeft) * eased);
		destinationSlideStrip->Left = left;
	}

	int MainForm::PlaceDestinationSlideshow(Panel^ page, int y) {
		StopDestinationSlideshow();
		int w = (content != nullptr && content->ClientSize.Width > 120)
			? content->ClientSize.Width
			: Math::Max(640, PageContentWidth(page) + 32);
		const int viewH = 300;
		int hostW = w;
		Panel^ host = gcnew Panel();
		host->Dock = DockStyle::Top;
		host->Height = viewH + 4;
		host->Width = hostW;
		host->BackColor = Theme::NavyDeep();
		host->Padding = System::Windows::Forms::Padding(0);
		destinationSlideHost = host;

		destinationSlideViewport = gcnew BufferedPanel();
		destinationSlideViewport->SetBounds(0, 0, hostW, viewH);
		destinationSlideViewport->BackColor = Theme::NavyDeep();

		destinationSlidePageW = hostW;
		destinationSlideStrip = gcnew Panel();
		destinationSlideStrip->Top = 0;
		destinationSlideStrip->Height = viewH;
		destinationSlideStrip->BackColor = Color::Transparent;
		destinationSlideStrip->Left = 0;

		DataTable^ spots = Database::Destinations();
		int slide = 0;
		for each (DataRow^ row in spots->Rows) {
			int cardX = slide * destinationSlidePageW;
			DestinationCard^ card = gcnew DestinationCard(true);
			card->FullBleed = true;
			card->Margin = System::Windows::Forms::Padding(0);
			card->Size = System::Drawing::Size(hostW, viewH);
			card->Location = Point(cardX, 0);
			card->FromCode = Convert::ToString(row[L"from_code"])->Trim();
			card->ToCode = Convert::ToString(row[L"airport_code"])->Trim();
			card->TitleText = Convert::ToString(row[L"title"]);
			card->RegionText = Convert::ToString(row[L"region"]);
			card->BlurbText = Convert::ToString(row[L"blurb"]);
			card->Photo = Theme::LoadImage(Convert::ToString(row[L"image_file"]));
			card->Click += gcnew EventHandler(this, &MainForm::DestinationClick);
			destinationSlideStrip->Controls->Add(card);
			slide++;
		}
		destinationSlideCount = slide;
		destinationSlideIndex = 0;
		destinationSlideTarget = 0;
		destinationSlideStrip->Width = Math::Max(hostW, destinationSlideCount * destinationSlidePageW);
		destinationSlideViewport->Controls->Add(destinationSlideStrip);

		Button^ prev = Theme::Quiet(L"\u2190", 44);
		prev->SetBounds(12, viewH / 2 - 22, 44, 44);
		prev->Click += gcnew EventHandler(this, &MainForm::DestinationSlidePrevClick);
		Button^ next = Theme::Quiet(L"\u2192", 44);
		next->SetBounds(hostW - 56, viewH / 2 - 22, 44, 44);
		next->Click += gcnew EventHandler(this, &MainForm::DestinationSlideNextClick);

		host->Controls->Add(destinationSlideViewport);
		host->Controls->Add(prev);
		host->Controls->Add(next);
		prev->BringToFront();
		next->BringToFront();
		Panel^ accent = gcnew Panel();
		accent->Dock = DockStyle::Bottom;
		accent->Height = 4;
		accent->BackColor = Theme::Gold();
		host->Controls->Add(accent);
		page->Controls->Add(host);

		destinationAnimTimer = gcnew Timer();
		destinationAnimTimer->Interval = 16;
		destinationAnimTimer->Tick += gcnew EventHandler(this, &MainForm::DestinationAnimTick);
		destinationAutoTimer = gcnew Timer();
		destinationAutoTimer->Interval = 3500;
		destinationAutoTimer->Tick += gcnew EventHandler(this, &MainForm::DestinationAutoTick);
		if (destinationSlideCount > 1) destinationAutoTimer->Start();

		return host->Height + 8;
	}

	int MainForm::PlaceBanner(Panel^ page, String^ kicker, String^ title) {
		StopDestinationSlideshow();
		if (page == nullptr) return 0;
		BannerHeader^ band = gcnew BannerHeader(kicker, title);
		int pageW = PageContentWidth(page);
		if (page->ClientSize.Width > pageW)
			pageW = page->ClientSize.Width;
		band->Width = Math::Max(360, pageW);
		page->Controls->Add(band);
		return band->Height + 8;
	}

	bool MainForm::ConfirmRelease() {
		if (draft == nullptr || !draft->Held) return true;
		if (!Theme::ConfirmLeaveBookingHome()) return false;
		try { Database::ReleaseSeat(draft->SeatId, session->CustomerId); }
		catch (Exception^) {}
		draft->Held = false;
		SetNav(L"home");
		ShowHome();
		return false;
	}

	void MainForm::SetNav(String^ key) {
		navKey = key;
		if (mainNav != nullptr) {
			for each (Button^ button in mainNav) {
				if (button == nullptr) continue;
				bool on = (String^)button->Tag == key;
				button->ForeColor = on ? Color::White : Color::FromArgb(210, 236, 242);
				button->BackColor = Theme::Navy();
				button->Font = on ? Theme::ButtonFont() : Theme::Body();
				button->FlatAppearance->BorderSize = 0;
			}
		}
		LayoutNav();
	}

	int MainForm::AddHeading(Panel^ host, int y, String^ eyebrow, String^ title, String^ sub, bool center, int subDrop) {
		int pad = center ? 24 : 0;
		int blockW = center ? Math::Max(320, host->Width - pad * 2) : host->Width;
		int x = center ? pad : 0;
		Label^ kicker = gcnew Label();
		kicker->Text = eyebrow->ToUpper();
		kicker->Font = Theme::ButtonFont();
		kicker->ForeColor = Theme::Gold();
		if (center) {
			Theme::StyleFormHeading(kicker);
			kicker->TextAlign = ContentAlignment::MiddleCenter;
			kicker->SetBounds(x, y, blockW, 22);
		}
		else {
			kicker->AutoSize = true;
			kicker->Location = Point(0, y);
		}
		Label^ heading = gcnew Label();
		heading->Text = title;
		heading->Font = center ? Theme::PageTitle() : Theme::Title();
		heading->ForeColor = Theme::Navy();
		if (center) {
			Theme::StyleFormTitle(heading);
			heading->TextAlign = ContentAlignment::MiddleCenter;
			heading->SetBounds(x, y + 28, blockW, 56);
		}
		else {
			heading->AutoSize = true;
			heading->Location = Point(0, y + 24);
		}
		host->Controls->Add(kicker);
		host->Controls->Add(heading);
		int next = center ? y + 28 + 56 + 14 : y + 68;
		if (!String::IsNullOrWhiteSpace(sub)) {
			Label^ body = gcnew Label();
			body->Text = sub;
			body->Font = center ? Theme::PageLead() : Theme::Section();
			body->ForeColor = Theme::Muted();
			body->MaximumSize = System::Drawing::Size(center ? blockW : 920, 0);
			if (center) {
				body->AutoSize = false;
				body->UseMnemonic = false;
				body->TextAlign = ContentAlignment::TopCenter;
				int bodyTop = y + 100 + subDrop;
				body->SetBounds(x, bodyTop, blockW, 96);
			}
			else {
				body->AutoSize = true;
				body->Location = Point(0, y + 68);
			}
			host->Controls->Add(body);
			next = center ? y + 100 + subDrop + 96 + 20 : body->Bottom + 16;
		}
		return next;
	}

	int MainForm::PageInnerWidth() {
		if (content != nullptr && content->ClientSize.Width > 80)
			return content->ClientSize.Width;
		if (IsHandleCreated && ClientSize.Width > 80)
			return ClientSize.Width;
		return 720;
	}

	int MainForm::PageContentWidth(Panel^ page) {
		if (content != nullptr && content->ClientSize.Width > 80)
			return content->ClientSize.Width;
		if (page != nullptr && page->IsHandleCreated && page->ClientSize.Width > 80)
			return page->ClientSize.Width;
		return 720;
	}

	void MainForm::PlaceInnerPanel(Panel^ page, Panel^ inner, int top) {
		int pageW = page != nullptr && page->ClientSize.Width > 100
			? page->ClientSize.Width : PageContentWidth(page);
		inner->Location = Point(0, top);
		inner->Width = pageW;
	}

	Panel^ MainForm::OpenPageContent(Panel^ page, int% innerW) {
		innerW = PageContentWidth(page);
		if (page != nullptr) page->PerformLayout();
		int y = 20;
		if (page != nullptr) {
			for each (Control^ c in page->Controls) {
				if (c != nullptr && c->Dock == DockStyle::Top)
					y = Math::Max(y, c->Bottom + 44);
			}
		}
		BufferedPanel^ inner = gcnew BufferedPanel();
		inner->BackColor = Theme::GoldSoft();
		inner->Location = Point(0, y);
		inner->Width = innerW;
		return inner;
	}

	void MainForm::CenterButtonRow(Panel^ host, int y, int height, array<Button^>^ buttons, int gap) {
		int total = 0;
		int count = 0;
		for each (Button^ b in buttons) {
			if (b == nullptr) continue;
			total += b->Width;
			count++;
		}
		if (count > 1) total += gap * (count - 1);
		int x = Math::Max(0, (host->Width - total) / 2);
		for each (Button^ b in buttons) {
			if (b == nullptr) continue;
			b->SetBounds(x, y, b->Width, height);
			x += b->Width + gap;
		}
	}

	Panel^ MainForm::BuildFooterColumn(String^ name, String^ title, array<String^>^ items) {
		Color bg = Color::FromArgb(245, 247, 250);
		Panel^ col = gcnew Panel();
		col->Name = name;
		col->BackColor = bg;
		Label^ head = gcnew Label();
		head->Text = title;
		head->Font = Theme::ButtonFont();
		head->ForeColor = Theme::Ink();
		head->AutoSize = false;
		head->SetBounds(0, 0, 280, 26);
		col->Controls->Add(head);
		int y = 30;
		for each (String^ item in items) {
			Label^ line = gcnew Label();
			line->Text = item;
			line->Font = Theme::Small();
			line->ForeColor = Theme::Muted();
			line->AutoSize = true;
			line->MaximumSize = System::Drawing::Size(280, 0);
			line->UseMnemonic = false;
			line->Location = Point(0, y);
			col->Controls->Add(line);
			y += Math::Max(18, line->Height) + 8;
		}
		col->Height = Math::Max(130, y + 4);
		return col;
	}

	Panel^ MainForm::BuildFooterDivider(String^ name) {
		Panel^ d = gcnew Panel();
		d->Name = name;
		d->BackColor = Theme::Line();
		d->Height = 1;
		return d;
	}

	Panel^ MainForm::BuildFooterAward(String^ name, String^ title, String^ sub) {
		Panel^ box = gcnew Panel();
		box->Name = name;
		box->BackColor = Color::White;
		Label^ t = gcnew Label();
		t->Text = title;
		t->Font = Theme::ButtonFont();
		t->ForeColor = Theme::Navy();
		t->SetBounds(12, 10, 280, 22);
		Label^ s = gcnew Label();
		s->Text = sub;
		s->Font = Theme::Small();
		s->ForeColor = Theme::Muted();
		s->SetBounds(12, 34, 280, 32);
		box->Controls->Add(t);
		box->Controls->Add(s);
		return box;
	}

	void MainForm::LayoutHomeSiteFooter(Panel^ foot, int w) {
		if (foot == nullptr) return;
		int footTop = foot->Top;
		Panel^ topRule = foot->Controls->ContainsKey(L"footTopRule") ? dynamic_cast<Panel^>(foot->Controls[L"footTopRule"]) : nullptr;
		if (topRule != nullptr) topRule->SetBounds(0, 0, w, 1);
		int pad = 40;
		int gap = 16;
		int colW = Math::Max(160, (w - pad * 2 - gap * 3) / 4);
		array<String^>^ cols = gcnew array<String^>{ L"footCol0", L"footCol1", L"footCol2", L"footCol3" };
		int colY = 28;
		int colMaxH = 0;
		for (int i = 0; i < cols->Length; i++) {
			Panel^ c = dynamic_cast<Panel^>(foot->Controls->ContainsKey(cols[i]) ? foot->Controls[cols[i]] : nullptr);
			if (c == nullptr) continue;
			c->SetBounds(pad + i * (colW + gap), colY, colW, c->Height);
			int lineY = 30;
			for each (Control^ child in c->Controls) {
				Label^ lbl = dynamic_cast<Label^>(child);
				if (lbl == nullptr) continue;
				if (lbl->Top <= 0) {
					lbl->SetBounds(0, 0, colW, 26);
					continue;
				}
				lbl->MaximumSize = System::Drawing::Size(colW, 0);
				lbl->AutoSize = true;
				lbl->Location = Point(0, lineY);
				lineY += Math::Max(18, lbl->Height) + 10;
			}
			c->Height = Math::Max(140, lineY + 8);
			colMaxH = Math::Max(colMaxH, c->Bottom);
		}
		int y = Math::Max(200, colMaxH + 24);
		Panel^ div1 = foot->Controls->ContainsKey(L"footDiv1") ? dynamic_cast<Panel^>(foot->Controls[L"footDiv1"]) : nullptr;
		if (div1 != nullptr) div1->SetBounds(pad, y, w - pad * 2, 1);
		y += 20;
		array<String^>^ badges = gcnew array<String^>{ L"footAward0", L"footAward1", L"footAward2" };
		int badgeW = Math::Max(220, (w - pad * 2 - 32) / 3);
		int badgeMaxH = 76;
		for (int i = 0; i < badges->Length; i++) {
			Panel^ b = dynamic_cast<Panel^>(foot->Controls->ContainsKey(badges[i]) ? foot->Controls[badges[i]] : nullptr);
			if (b == nullptr) continue;
			int innerW = badgeW - 24;
			for each (Control^ child in b->Controls) {
				Label^ lbl = dynamic_cast<Label^>(child);
				if (lbl == nullptr) continue;
				if (lbl->Top < 20) {
					lbl->SetBounds(12, 10, innerW, 24);
					continue;
				}
				lbl->MaximumSize = System::Drawing::Size(innerW, 0);
				lbl->AutoSize = true;
				lbl->Location = Point(12, 36);
				badgeMaxH = Math::Max(badgeMaxH, lbl->Bottom + 14);
			}
			b->SetBounds(pad + i * (badgeW + 16), y, badgeW, badgeMaxH);
		}
		y += badgeMaxH + 20;
		Panel^ div2 = foot->Controls->ContainsKey(L"footDiv2") ? dynamic_cast<Panel^>(foot->Controls[L"footDiv2"]) : nullptr;
		if (div2 != nullptr) div2->SetBounds(pad, y, w - pad * 2, 1);
		y += 24;
		Control^ brand = foot->Controls->ContainsKey(L"footBrand") ? foot->Controls[L"footBrand"] : nullptr;
		if (brand != nullptr) {
			brand->AutoSize = true;
			brand->Location = Point(Math::Max(pad, (w - brand->Width) / 2), y);
			y = brand->Bottom + 12;
		}
		Control^ tag = foot->Controls->ContainsKey(L"footTag") ? foot->Controls[L"footTag"] : nullptr;
		if (tag != nullptr) {
			Label^ tagLabel = dynamic_cast<Label^>(tag);
			int tagW = Math::Max(320, w - pad * 2);
			if (tagLabel != nullptr) {
				tagLabel->MaximumSize = System::Drawing::Size(tagW, 0);
				tagLabel->AutoSize = true;
				tagLabel->UseMnemonic = false;
			}
			tag->Location = Point(Math::Max(pad, (w - tag->Width) / 2), y);
			y = tag->Bottom + 20;
		}
		Panel^ div3 = foot->Controls->ContainsKey(L"footDiv3") ? dynamic_cast<Panel^>(foot->Controls[L"footDiv3"]) : nullptr;
		if (div3 != nullptr) div3->SetBounds(pad, y, w - pad * 2, 1);
		y += 18;
		Control^ copy = foot->Controls->ContainsKey(L"footCopy") ? foot->Controls[L"footCopy"] : nullptr;
		if (copy != nullptr) {
			copy->AutoSize = true;
			copy->Location = Point(Math::Max(pad, (w - copy->Width) / 2), y);
			y = copy->Bottom + 8;
		}
		Control^ op = foot->Controls->ContainsKey(L"footOperator") ? foot->Controls[L"footOperator"] : nullptr;
		if (op != nullptr) {
			op->AutoSize = true;
			op->Location = Point(Math::Max(pad, (w - op->Width) / 2), y);
			y = op->Bottom + 24;
		}
		int footH = Math::Max(520, y);
		foot->SetBounds(0, footTop, w, footH);
	}

	void MainForm::AppendPopularNearCard(DataRow^ row, String^ destCode, String^ destName) {
		int flightId = Convert::ToInt32(row[L"flight_id"]);
		const int cardW = 432;
		const int cardH = 148;
		const int pad = 18;
		const int btnW = 108;
		BufferedPanel^ card = gcnew BufferedPanel();
		card->Size = System::Drawing::Size(cardW, cardH);
		card->BackColor = Color::White;
		card->Margin = System::Windows::Forms::Padding(14, 12, 14, 12);
		Label^ route = gcnew Label();
		route->Text = L"MNL  \u2192  " + destCode + L"   " + destName;
		route->Font = Theme::Section();
		route->ForeColor = Theme::Navy();
		Theme::StyleFormHeading(route);
		route->SetBounds(pad, 14, cardW - pad * 2, 36);
		DateTime depart = Convert::ToDateTime(row[L"departure_time"]);
		Label^ when = gcnew Label();
		when->Text = Convert::ToString(row[L"flight_number"]) + L"   " + depart.ToString(L"ddd, dd MMM  HH:mm");
		when->Font = Theme::Small();
		when->ForeColor = Theme::Muted();
		Theme::StyleFormHeading(when);
		when->SetBounds(pad, 50, cardW - pad * 2, 24);
		Decimal base = Convert::ToDecimal(row[L"base_fare"]);
		String^ error = nullptr;
		FareQuote^ quote = Database::Quote(base, L"Economy", L"", false, error);
		Decimal each = quote == nullptr ? base : quote->Total;
		Button^ pick = Theme::Primary(L"Select", btnW);
		pick->Height = 42;
		pick->SetBounds(cardW - pad - pick->Width, 88, pick->Width, 42);
		pick->Tag = flightId;
		pick->Click += gcnew EventHandler(this, &MainForm::ResultClick);
		Label^ price = gcnew Label();
		price->Text = Theme::Peso(each);
		price->Font = Theme::Fare();
		price->ForeColor = Theme::Navy();
		price->AutoSize = false;
		price->AutoEllipsis = false;
		price->TextAlign = ContentAlignment::MiddleLeft;
		price->UseMnemonic = false;
		int priceW = pick->Left - pad - 8;
		price->SetBounds(pad, 90, Math::Max(140, priceW), 40);
		card->Controls->AddRange(gcnew array<Control^>{ route, when, price, pick });
		card->Paint += gcnew PaintEventHandler(this, &MainForm::PopularNearCardPaint);
		popularFlightsFlow->Controls->Add(card);
	}

	int MainForm::LayoutPopularNearCards(int flowInnerW) {
		const int cardH = 148;
		const int pad = 18;
		const int btnW = 108;
		const int marginH = 28;
		const int minCardW = 340;
		if (popularFlightsFlow == nullptr || flowInnerW < minCardW)
			return 1;
		int cols = Math::Max(1, (flowInnerW + marginH) / (minCardW + marginH));
		while (cols > 1 && (flowInnerW - cols * marginH) / cols < minCardW)
			cols--;
		int cardW = Math::Max(minCardW, (flowInnerW - cols * marginH) / cols);
		for each (Control^ c in popularFlightsFlow->Controls) {
			BufferedPanel^ card = dynamic_cast<BufferedPanel^>(c);
			if (card == nullptr) continue;
			card->Margin = System::Windows::Forms::Padding(14, 12, 14, 12);
			card->Size = System::Drawing::Size(cardW, cardH);
			if (card->Controls->Count < 4) continue;
			Label^ route = dynamic_cast<Label^>(card->Controls[0]);
			Label^ when = dynamic_cast<Label^>(card->Controls[1]);
			Label^ price = dynamic_cast<Label^>(card->Controls[2]);
			Button^ pick = dynamic_cast<Button^>(card->Controls[3]);
			int inner = cardW - pad * 2;
			if (route != nullptr) route->SetBounds(pad, 14, inner, 36);
			if (when != nullptr) when->SetBounds(pad, 50, inner, 24);
			if (pick != nullptr) {
				pick->SetBounds(cardW - pad - btnW, 88, btnW, 42);
				if (price != nullptr) {
					int priceW = pick->Left - pad - 8;
					price->SetBounds(pad, 90, Math::Max(140, priceW), 40);
				}
			}
		}
		return cols;
	}

	void MainForm::FillAirports(ComboBox^ box, String^ selectedCode) {
		box->Items->Clear();
		DataTable^ table = Database::Airports();
		int selected = 0;
		for (int i = 0; i < table->Rows->Count; i++) {
			AirportItem^ item = gcnew AirportItem();
			item->Code = Convert::ToString(table->Rows[i][L"airport_code"])->Trim();
			item->City = Convert::ToString(table->Rows[i][L"city"])->Trim();
			item->Name = Convert::ToString(table->Rows[i][L"airport_name"])->Trim();
			item->Label = item->Code + L"   " + item->City;
			box->Items->Add(item);
			if (item->Code == selectedCode) selected = box->Items->Count - 1;
		}
		if (box->Items->Count > 0) box->SelectedIndex = selected;
	}

	String^ MainForm::CodeOf(ComboBox^ box) {
		AirportItem^ item = dynamic_cast<AirportItem^>(box->SelectedItem);
		return item == nullptr ? L"" : item->Code;
	}

	void MainForm::Run(Action^ work) {
		try { if (work != nullptr) work(); }
		catch (Exception^ ex) {
			Database::Audit(session == nullptr ? L"guest" : session->Email, L"ERROR", L"App", L"", ex->Message);
			Theme::Error(Database::Friendly(ex));
		}
	}

	void MainForm::ApplyAccount() {
		bool signedIn = session != nullptr;
		if (whoLabel != nullptr) {
			whoLabel->Text = signedIn ? session->FullName : L"";
			whoLabel->Visible = signedIn;
			if (nameTip != nullptr) {
				if (signedIn) nameTip->SetToolTip(whoLabel, session->FullName);
				else nameTip->SetToolTip(whoLabel, nullptr);
			}
		}
		if (signOutButton != nullptr) signOutButton->Visible = signedIn;
		if (loginButton != nullptr) loginButton->Visible = !signedIn;
		if (registerButton != nullptr) registerButton->Visible = !signedIn;
		LayoutChrome(nullptr, nullptr);
		if (navKey != nullptr) SetNav(navKey);
	}

	bool MainForm::RequireLogin() {
		if (session != nullptr) return true;
		OpenLoginClick(nullptr, nullptr);
		return session != nullptr;
	}

	void MainForm::OpenLoginClick(Object^, EventArgs^) {
		LoginForm^ login = gcnew LoginForm();
		System::Windows::Forms::DialogResult entered = login->ShowDialog(this);
		Session^ user = login->User;
		delete login;
		if (entered != System::Windows::Forms::DialogResult::OK || user == nullptr) return;
		session = user;
		ApplyAccount();
		homePreserveScroll = false;
		homeScrollRestoreY = 0;
		DiscardHomeCache();
		popularFlightsLoaded = false;
		SetNav(L"home");
		ShowHome();
		if (IsHandleCreated)
			BeginInvoke(gcnew MethodInvoker(this, &MainForm::RelayoutHomeChrome));
	}

	void MainForm::OpenRegisterClick(Object^, EventArgs^) {
		RegisterForm^ form = gcnew RegisterForm();
		System::Windows::Forms::DialogResult created = form->ShowDialog(this);
		if (created == System::Windows::Forms::DialogResult::OK) {
			if (form->NewSession != nullptr) {
				session = form->NewSession;
				ApplyAccount();
				homePreserveScroll = false;
				homeScrollRestoreY = 0;
				DiscardHomeCache();
				popularFlightsLoaded = false;
				SetNav(L"home");
				ShowHome();
				if (IsHandleCreated)
					BeginInvoke(gcnew MethodInvoker(this, &MainForm::RelayoutHomeChrome));
			}
		}
		delete form;
	}

	void MainForm::NavClick(Object^ sender, EventArgs^) {
		Button^ button = dynamic_cast<Button^>(sender);
		if (button == nullptr) return;
		String^ key = (String^)button->Tag;
		if (!ConfirmRelease()) return;
		if (key == L"home") {
			SetNav(L"home");
			ShowHome();
			return;
		}
		if (key != L"book" && !RequireLogin()) return;
		SetNav(key);
		if (key == L"book") ShowBook();
		else if (key == L"trips") ShowTrips();
		else if (key == L"checkin") ShowCheckIn();
		else if (key == L"reports") ShowReports();
		else if (key == L"profile") ShowProfile();
		else if (key == L"data") ShowData();
	}

	void MainForm::SignOutClick(Object^, EventArgs^) {
		if (!ConfirmRelease()) return;
		session = nullptr;
		draft = nullptr;
		ApplyAccount();
		homePreserveScroll = false;
		homeScrollRestoreY = 0;
		DiscardHomeCache();
		popularFlightsLoaded = false;
		SetNav(L"home");
		ShowHome();
	}

	void MainForm::HeroTick(Object^, EventArgs^) {
		if (!onHome || heroPanel == nullptr || heroFiles == nullptr) return;
		heroIndex = (heroIndex + 1) % heroFiles->Length;
		heroPanel->Invalidate();
	}

	void MainForm::HeroPaint(Object^ sender, PaintEventArgs^ e) {
		Panel^ panel = (Panel^)sender;
		String^ file = Theme::BannerFile();
		if (heroFiles != nullptr && heroFiles->Length > 0)
			file = heroFiles[heroIndex % heroFiles->Length];
		Rectangle box = panel->ClientRectangle;
		EnsureHeroBackdrop(box.Width, box.Height, file);
		Theme::ConfigureGraphics(e->Graphics);
		if (heroBackdrop != nullptr)
			e->Graphics->DrawImage(heroBackdrop, box);
		else
			Theme::DrawBanner(e->Graphics, Theme::LoadImage(file), box);
		Rectangle veil = panel->ClientRectangle;
		int shadeW = Math::Min(veil.Width * 52 / 100, 720);
		Rectangle leftShade(veil.Left, veil.Top, shadeW, veil.Height);
		Drawing::Drawing2D::LinearGradientBrush^ brush = gcnew Drawing::Drawing2D::LinearGradientBrush(
			leftShade, Color::FromArgb(92, 0, 72, 84), Color::FromArgb(0, 0, 72, 84), Drawing::Drawing2D::LinearGradientMode::Horizontal);
		e->Graphics->FillRectangle(brush, leftShade);
		delete brush;
		e->Graphics->TextRenderingHint = Drawing::Text::TextRenderingHint::ClearTypeGridFit;
		SolidBrush^ gold = gcnew SolidBrush(Theme::Gold());
		SolidBrush^ white = gcnew SolidBrush(Color::White);
		SolidBrush^ soft = gcnew SolidBrush(Color::FromArgb(230, 236, 242));
		float textW = (float)Math::Min(580, Math::Max(400, panel->Width * 46 / 100));
		float textX = 56.0f;
		StringFormat^ wrap = Theme::WordWrap();
		e->Graphics->DrawString(L"A BETTER WAY TO TRAVEL", Theme::ButtonFont(), gold, textX, 72);
		e->Graphics->DrawString(L"Discover the world. Travel with ease.", Theme::Hero(), white, RectangleF(textX, 104, textW, 140), wrap);
		e->Graphics->DrawString(L"Search flights, reserve your preferred seat, manage your booking, and explore top destinations effortlessly with AeroEase.", Theme::Body(), soft, RectangleF(textX, 250, textW, 72), wrap);
		float footY = (float)panel->Height - 88.0f;
		if (footY > 220)
			e->Graphics->DrawString(L"\u2713  Schedule     \u2713  Digital tickets     \u2713  Destinations", Theme::Body(), white, RectangleF(textX, footY, textW, 40), wrap);
		delete wrap;
		delete soft;
		delete white;
		delete gold;
	}

	void MainForm::ExploreClick(Object^, EventArgs^) {
		if (!ConfirmRelease()) return;
		pendingHome = L"places";
		SetNav(L"home");
		ShowHome();
	}

	void MainForm::ServicesClick(Object^, EventArgs^) {
		if (!ConfirmRelease()) return;
		pendingHome = L"services";
		SetNav(L"home");
		ShowHome();
	}

	void MainForm::BookNowClick(Object^, EventArgs^) {
		if (!ConfirmRelease()) return;
		if (!RequireLogin()) return;
		SetNav(L"book");
		ShowBook();
	}

	void MainForm::GoBookClick(Object^, EventArgs^) {
		if (!ConfirmRelease()) return;
		SetNav(L"book");
		ShowBook();
	}

	void MainForm::SetHomeScrollY(int y) {
		if (homePage == nullptr) return;
		y = Math::Max(0, y);
		homePage->AutoScrollPosition = Point(0, y);
	}

	void MainForm::ScrollHomeTop() {
		if (homePage == nullptr || navKey != L"home") return;
		SetHomeScrollY(0);
	}

	void MainForm::QueueHomeAfterFirstPaint() {
		if (homeAfterPaintQueued || !onHome) return;
		if (!IsHandleCreated) return;
		homeAfterPaintQueued = true;
		BeginInvoke(gcnew MethodInvoker(this, &MainForm::HomeAfterFirstPaint));
	}

	void MainForm::RestoreHomeScroll() {
		if (homePage == nullptr || navKey != L"home") return;
		int y = Math::Max(0, homeScrollRestoreY);
		homePage->AutoScrollPosition = Point(0, y);
		homePreserveScroll = false;
	}

	void MainForm::RelayoutHomeChrome() {
		if (!onHome || homePage == nullptr) return;
		homeLayoutW = -1;
		homeLayoutHeroH = -1;
		homeAfterPaintQueued = false;
		LayoutHome(nullptr, nullptr);
		ScrollHomeTop();
		QueueHomeAfterFirstPaint();
	}

	void MainForm::MainFormShown(Object^, EventArgs^) {
		if (!onHome) return;
		if (String::IsNullOrEmpty(pendingHome)) {
			homePreserveScroll = false;
			homeScrollRestoreY = 0;
		}
		RelayoutHomeChrome();
	}

	void MainForm::HomeAfterFirstPaint() {
		homeAfterPaintQueued = false;
		if (!onHome) return;
		int scrollBefore = homePage == nullptr ? 0 : Math::Max(0, -homePage->AutoScrollPosition.Y);
		LoadPopularFlightsNearYou();
		if (homePage == nullptr || !String::IsNullOrEmpty(pendingHome) || homePreserveScroll) return;
		if (scrollBefore <= 32)
			ScrollHomeTop();
		else
			SetHomeScrollY(scrollBefore);
	}

	void MainForm::LoadPopularFlightsNearYou() {
		if (popularFlightsLoaded || popularFlightsFlow == nullptr || !onHome) return;
		int scrollBefore = homePage == nullptr ? 0 : Math::Max(0, -homePage->AutoScrollPosition.Y);
		popularFlightsLoaded = true;
		popularFlightsFlow->Controls->Clear();
		array<String^>^ nearCodes = gcnew array<String^>{
			L"MPH", L"CEB", L"PPS", L"ENI", L"USU", L"TAG", L"IAO", L"LGP", L"BSO", L"LAO", L"TUG", L"CRK", L"ZAM", L"DGT"
		};
		array<String^>^ nearNames = gcnew array<String^>{
			L"Boracay", L"Cebu", L"Palawan", L"El Nido", L"Coron", L"Bohol", L"Siargao", L"Legazpi",
			L"Batanes", L"Laoag", L"Tuguegarao", L"Clark", L"Zamboanga", L"Dumaguete"
		};
		for (int i = 0; i < nearCodes->Length; i++) {
			DataRow^ pickRow = nullptr;
			for (int day = 1; day <= 5 && pickRow == nullptr; day++) {
				try {
					DataTable^ found = Database::SearchFlights(L"MNL", nearCodes[i], DateTime::Today.AddDays(day), L"Any", L"Departure");
					if (found != nullptr && found->Rows->Count > 0) pickRow = found->Rows[0];
				}
				catch (Exception^) {
				}
			}
			if (pickRow != nullptr) AppendPopularNearCard(pickRow, nearCodes[i], nearNames[i]);
		}
		if (popularFlightsFlow->Controls->Count == 0) {
			Label^ emptyNear = gcnew Label();
			emptyNear->Text = L"Schedules refresh daily \u2014 open Book to search all routes.";
			emptyNear->Font = Theme::Body();
			emptyNear->ForeColor = Theme::Muted();
			emptyNear->AutoSize = true;
			popularFlightsFlow->Controls->Add(emptyNear);
		}
		homeLayoutW = -1;
		LayoutHome(nullptr, nullptr);
		if (!homePreserveScroll && scrollBefore > 32)
			SetHomeScrollY(scrollBefore);
	}

	void MainForm::LayoutHome(Object^, EventArgs^) {
		if (homePage == nullptr || heroPanel == nullptr) return;
		if (servicesBand == nullptr && homePage->Controls->ContainsKey(L"homeServicesBand"))
			servicesBand = dynamic_cast<Panel^>(homePage->Controls[L"homeServicesBand"]);
		if (perksBand == nullptr && homePage->Controls->ContainsKey(L"homePerksBand"))
			perksBand = dynamic_cast<Panel^>(homePage->Controls[L"homePerksBand"]);
		if (popularFlightsBand == nullptr && homePage->Controls->ContainsKey(L"homePopularFlightsBand"))
			popularFlightsBand = dynamic_cast<Panel^>(homePage->Controls[L"homePopularFlightsBand"]);
		if (beforeFlyBand == nullptr && homePage->Controls->ContainsKey(L"homeBeforeFlyBand"))
			beforeFlyBand = dynamic_cast<Panel^>(homePage->Controls[L"homeBeforeFlyBand"]);
		int scrollKeep = Math::Max(0, -homePage->AutoScrollPosition.Y);
		bool restoreScroll = String::IsNullOrEmpty(pendingHome) && !homePreserveScroll && scrollKeep > 0;
		int w = HomePageWidth();
		int heroH = Math::Min(500, Math::Max(400, w * 44 / 100));
		if (w == homeLayoutW && heroH == homeLayoutHeroH && homeLayoutW > 0)
			return;
		homeLayoutW = w;
		homeLayoutHeroH = heroH;
		homePage->SuspendLayout();
		heroPanel->SetBounds(0, 0, w, heroH);
		if (heroBackdrop == nullptr || heroBackdropW != w || heroBackdropH != heroH)
			ClearHeroBackdrop();
		int y = heroH;
		if (servicesBand != nullptr) {
			Control^ sk = servicesBand->Controls->ContainsKey(L"serviceKicker") ? servicesBand->Controls[L"serviceKicker"] : nullptr;
			if (sk != nullptr) sk->Location = Point(48, 28);
			if (servicesTitle != nullptr) servicesTitle->Location = Point(48, 54);
			Control^ sub = servicesBand->Controls->ContainsKey(L"serviceSub") ? servicesBand->Controls[L"serviceSub"] : nullptr;
			if (sub != nullptr) {
				Label^ subLabel = dynamic_cast<Label^>(sub);
				if (subLabel != nullptr) subLabel->MaximumSize = System::Drawing::Size(w - 96, 0);
				sub->Location = Point(48, 102);
			}
			int subH = 0;
			if (sub != nullptr) subH = sub->Height;
			if (serviceFlow != nullptr) {
				int flowY = 106 + Math::Max(24, subH);
				serviceFlow->SetBounds(0, flowY, w, serviceFlow->Height);
				serviceFlow->Padding = System::Windows::Forms::Padding(48, 0, 48, 0);
				int cols = Math::Max(1, serviceFlow->Width / 296);
				int rows = (4 + cols - 1) / cols;
				serviceFlow->Height = rows * 208 + 8;
			}
			servicesBand->SetBounds(0, y, w, 108 + subH + (serviceFlow == nullptr ? 220 : serviceFlow->Height) + 28);
			y = servicesBand->Bottom;
		}
		if (perksBand != nullptr) {
			Control^ pk = perksBand->Controls->ContainsKey(L"perkKicker") ? perksBand->Controls[L"perkKicker"] : nullptr;
			if (pk != nullptr) pk->Location = Point(48, 28);
			if (perksTitle != nullptr) perksTitle->Location = Point(48, 54);
			Control^ psub = perksBand->Controls->ContainsKey(L"perkSub") ? perksBand->Controls[L"perkSub"] : nullptr;
			if (psub != nullptr) {
				Label^ subLabel = dynamic_cast<Label^>(psub);
				if (subLabel != nullptr) subLabel->MaximumSize = System::Drawing::Size(w - 96, 0);
				psub->Location = Point(48, 102);
			}
			int psubH = psub == nullptr ? 0 : psub->Height;
			if (perkFlow != nullptr) {
				int flowY = 106 + Math::Max(24, psubH);
				perkFlow->SetBounds(0, flowY, w, perkFlow->Height);
				perkFlow->Padding = System::Windows::Forms::Padding(48, 0, 48, 0);
				int cols = Math::Max(1, perkFlow->Width / 296);
				int rows = (4 + cols - 1) / cols;
				perkFlow->Height = rows * 224 + 8;
			}
			perksBand->SetBounds(0, y, w, 108 + psubH + (perkFlow == nullptr ? 240 : perkFlow->Height) + 28);
			y = perksBand->Bottom;
		}
		Control^ placesKicker = homePage->Controls->ContainsKey(L"placesKicker") ? homePage->Controls[L"placesKicker"] : nullptr;
		if (placesKicker != nullptr) placesKicker->Location = Point(48, y + 28);
		if (placesTitle != nullptr) placesTitle->Location = Point(48, y + 54);
		y += 108;
		if (homeFlow != nullptr) {
			homeFlow->SetBounds(0, y, w, homeFlow->Height);
			homeFlow->Padding = System::Windows::Forms::Padding(48, 0, 48, 12);
			int cols = Math::Max(1, homeFlow->Width / 284);
			int count = Math::Max(1, homeFlow->Controls->Count);
			int rows = (count + cols - 1) / cols;
			homeFlow->Height = rows * 392 + 12;
			y = homeFlow->Bottom + 8;
		}
		if (homeBookCtaBand != nullptr) {
			int btnW = 260;
			if (homeBookCenterButton != nullptr)
				homeBookCenterButton->SetBounds(Math::Max(0, (w - btnW) / 2), 20, btnW, 48);
			homeBookCtaBand->SetBounds(0, y, w, 88);
			y = homeBookCtaBand->Bottom;
		}
		if (popularFlightsBand != nullptr) {
			Control^ pfK = popularFlightsBand->Controls->ContainsKey(L"popularFlightsKicker") ? popularFlightsBand->Controls[L"popularFlightsKicker"] : nullptr;
			if (pfK != nullptr) pfK->Location = Point(Math::Max(24, (w - pfK->Width) / 2), 20);
			if (popularFlightsTitle != nullptr) popularFlightsTitle->Location = Point(Math::Max(24, (w - popularFlightsTitle->Width) / 2), 46);
			if (popularFlightsFlow != nullptr) {
				popularFlightsFlow->SetBounds(0, 88, w, popularFlightsFlow->Height);
				popularFlightsFlow->Padding = System::Windows::Forms::Padding(40, 4, 40, 8);
				int innerW = w - popularFlightsFlow->Padding.Horizontal;
				int cols = LayoutPopularNearCards(innerW);
				int count = Math::Max(1, popularFlightsFlow->Controls->Count);
				int rows = (count + cols - 1) / cols;
				popularFlightsFlow->Height = rows * 172 + popularFlightsFlow->Padding.Vertical + 8;
			}
			int bandH = 96 + (popularFlightsFlow == nullptr ? 120 : popularFlightsFlow->Height) + 24;
			popularFlightsBand->SetBounds(0, y, w, bandH);
			y = popularFlightsBand->Bottom;
		}
		if (beforeFlyBand != nullptr) {
			Control^ bk = beforeFlyBand->Controls->ContainsKey(L"beforeKicker") ? beforeFlyBand->Controls[L"beforeKicker"] : nullptr;
			Control^ bt = beforeFlyBand->Controls->ContainsKey(L"beforeTitle") ? beforeFlyBand->Controls[L"beforeTitle"] : nullptr;
			Control^ bs = beforeFlyBand->Controls->ContainsKey(L"beforeSub") ? beforeFlyBand->Controls[L"beforeSub"] : nullptr;
			if (bk != nullptr) bk->Location = Point(48, 36);
			if (bt != nullptr) bt->Location = Point(48, 62);
			if (bs != nullptr) bs->Location = Point(48, 108);
			int gap = 16;
			int tipW = Math::Max(240, (w - 96 - gap * 2) / 3);
			int tipH = 180;
			for (int i = 0; i < 3; i++) {
				Control^ tip = beforeFlyBand->Controls->ContainsKey(L"tip" + i.ToString()) ? beforeFlyBand->Controls[L"tip" + i.ToString()] : nullptr;
				if (tip != nullptr) tip->SetBounds(48 + i * (tipW + gap), 136, tipW, tipH);
			}
			Control^ cta = beforeFlyBand->Controls->ContainsKey(L"ctaBox") ? beforeFlyBand->Controls[L"ctaBox"] : nullptr;
			if (cta != nullptr) {
				int ctaW = Math::Min(560, w - 96);
				cta->SetBounds(48, 336, ctaW, 128);
				Control^ ctaSub = cta->Controls->Count > 1 ? cta->Controls[1] : nullptr;
				Label^ ctaSubLabel = dynamic_cast<Label^>(ctaSub);
				if (ctaSubLabel != nullptr) ctaSubLabel->MaximumSize = System::Drawing::Size(ctaW - 8, 0);
			}
			beforeFlyBand->SetBounds(0, y, w, 400);
			y = beforeFlyBand->Bottom;
		}
		Control^ foot = homePage->Controls->ContainsKey(L"homeSiteFoot") ? homePage->Controls[L"homeSiteFoot"] : nullptr;
		if (foot == nullptr)
			foot = homePage->Controls->ContainsKey(L"homeFoot") ? homePage->Controls[L"homeFoot"] : nullptr;
		if (foot != nullptr) {
			foot->Top = y;
			if (foot->Name == L"homeSiteFoot")
				LayoutHomeSiteFooter(dynamic_cast<Panel^>(foot), w);
			else
				foot->SetBounds(0, y, w, 64);
			y = foot->Bottom;
		}
		if (homePage != nullptr) {
			int docW = Math::Max(w, homePage->ClientSize.Width);
			homePage->AutoScrollMinSize = System::Drawing::Size(docW, y + 8);
			for each (Control^ c in homePage->Controls) {
				Panel^ band = dynamic_cast<Panel^>(c);
				if (band == nullptr || band == heroPanel) continue;
				if (band->Left == 0)
					band->Width = docW;
			}
			if (heroPanel != nullptr)
				heroPanel->Width = docW;
		}
		if (!String::IsNullOrEmpty(pendingHome)) {
			int target = 0;
			if (pendingHome == L"places" && placesTitle != nullptr) target = placesTitle->Top - 16;
			else if (pendingHome == L"services" && servicesBand != nullptr) target = servicesBand->Top - 8;
			else if (beforeFlyBand != nullptr) target = beforeFlyBand->Top - 8;
			homePage->AutoScrollPosition = Point(0, target);
			SetNav(L"home");
			pendingHome = nullptr;
		}
		else if (homePreserveScroll)
			SetHomeScrollY(homeScrollRestoreY);
		else if (restoreScroll)
			SetHomeScrollY(scrollKeep);
		else if (String::IsNullOrEmpty(pendingHome))
			SetHomeScrollY(0);
		homePage->ResumeLayout(true);
	}

	void MainForm::PopularNearCardPaint(Object^ sender, PaintEventArgs^ e) {
		Panel^ card = dynamic_cast<Panel^>(sender);
		if (card == nullptr) return;
		Rectangle r = card->ClientRectangle;
		if (r.Width <= 1 || r.Height <= 1) return;
		Pen^ edge = gcnew Pen(Theme::Line());
		e->Graphics->DrawRectangle(edge, 0, 0, r.Width - 1, r.Height - 1);
		delete edge;
	}

	void MainForm::PhotoPaint(Object^ sender, PaintEventArgs^ e) {
		Panel^ panel = (Panel^)sender;
		Theme::DrawCover(e->Graphics, pagePhoto, panel->ClientRectangle);
		Rectangle band = Rectangle(0, panel->Height - 84, panel->Width, 84);
		Drawing::Drawing2D::LinearGradientBrush^ brush = gcnew Drawing::Drawing2D::LinearGradientBrush(
			band, Color::FromArgb(0, 7, 16, 32), Color::FromArgb(210, 7, 16, 32), Drawing::Drawing2D::LinearGradientMode::Vertical);
		e->Graphics->FillRectangle(brush, band);
		delete brush;
		if (!String::IsNullOrWhiteSpace(pageCaption))
			e->Graphics->DrawString(pageCaption, Theme::Section(), Brushes::White, 16, (float)panel->Height - 48);
	}

	Panel^ MainForm::InfoCard(String^ kicker, String^ title, String^ body) {
		Panel^ card = gcnew Panel();
		card->BackColor = Color::White;
		Label^ mark = gcnew Label();
		mark->Text = kicker;
		mark->Font = Theme::ButtonFont();
		mark->ForeColor = Theme::Gold();
		mark->SetBounds(18, 16, 280, 22);
		Label^ heading = gcnew Label();
		heading->Text = title;
		heading->Font = Theme::Section();
		heading->ForeColor = Theme::Ink();
		Theme::StyleFormHeading(heading);
		heading->SetBounds(18, 42, 280, 32);
		Label^ copy = gcnew Label();
		copy->Text = body;
		copy->Font = Theme::Body();
		copy->ForeColor = Theme::Muted();
		copy->AutoSize = false;
		copy->UseMnemonic = false;
		copy->TextAlign = ContentAlignment::TopLeft;
		copy->SetBounds(18, 80, 280, 58);
		card->Controls->Add(mark);
		card->Controls->Add(heading);
		card->Controls->Add(copy);
		return card;
	}

	void MainForm::ShowHome() {
		bool section = !String::IsNullOrEmpty(pendingHome);
		if (!section && cachedHomePage != nullptr) {
			if (cachedHomePage->Controls->ContainsKey(L"homeTail")) {
				Control^ staleTail = cachedHomePage->Controls[L"homeTail"];
				cachedHomePage->Controls->Remove(staleTail);
				delete staleTail;
			}
			BindHomeRefs(cachedHomePage);
			Mount(cachedHomePage);
			onHome = true;
			content->BackColor = Color::White;
			homeLayoutW = -1;
			homeLayoutHeroH = -1;
			LayoutHome(nullptr, nullptr);
			SetNav(L"home");
			if (homePreserveScroll)
				RestoreHomeScroll();
			else
				ScrollHomeTop();
			if (heroPanel != nullptr)
				heroPanel->Invalidate();
			return;
		}
		if (section)
			DiscardHomeCache();
		Panel^ page = PlainCanvas();
		page->Resize += gcnew EventHandler(this, &MainForm::ContentResized);

		BufferedPanel^ hero = gcnew BufferedPanel();
		hero->Name = L"homeHero";
		hero->BackColor = Theme::Navy();
		hero->Margin = System::Windows::Forms::Padding(0);
		hero->Padding = System::Windows::Forms::Padding(0);
		hero->Paint += gcnew PaintEventHandler(this, &MainForm::HeroPaint);

		heroSearch = nullptr;
		heroSearchButton = nullptr;
		exploreButton = nullptr;
		servicesButton = nullptr;
		page->Controls->Add(hero);

		servicesBand = gcnew Panel();
		servicesBand->Name = L"homeServicesBand";
		servicesBand->BackColor = Theme::PanelTint();
		Label^ serviceKicker = gcnew Label();
		serviceKicker->Name = L"serviceKicker";
		serviceKicker->Text = L"AEROEASE SERVICES";
		serviceKicker->Font = Theme::ButtonFont();
		serviceKicker->ForeColor = Theme::GoldDeep();
		serviceKicker->AutoSize = true;
		servicesTitle = gcnew Label();
		servicesTitle->Text = L"Travel made simpler";
		servicesTitle->Font = Theme::Title();
		servicesTitle->ForeColor = Theme::Ink();
		servicesTitle->AutoSize = true;
		Label^ serviceSub = gcnew Label();
		serviceSub->Name = L"serviceSub";
		serviceSub->Text = L"Everything you need from flight discovery to trip planning in one place.";
		serviceSub->Font = Theme::Body();
		serviceSub->ForeColor = Theme::Muted();
		serviceSub->MaximumSize = System::Drawing::Size(900, 0);
		serviceSub->AutoSize = true;
		serviceSub->UseMnemonic = false;
		serviceFlow = gcnew BufferedFlowLayoutPanel();
		serviceFlow->Name = L"serviceFlow";
		serviceFlow->WrapContents = true;
		serviceFlow->BackColor = Theme::PanelTint();
		serviceFlow->Controls->Add(gcnew FeatureCard(L"\u2728", L"Flight search", L"Find flights and compare schedules easily."));
		serviceFlow->Controls->Add(gcnew FeatureCard(L"\u25A1", L"Seat selection", L"Choose your preferred available seat."));
		serviceFlow->Controls->Add(gcnew FeatureCard(L"\u2713", L"Digital ticket", L"View and print reservation details."));
		serviceFlow->Controls->Add(gcnew FeatureCard(L"\u2605", L"Travel packages", L"Explore routes with fares shown before you pay."));
		servicesBand->Controls->Add(serviceKicker);
		servicesBand->Controls->Add(servicesTitle);
		servicesBand->Controls->Add(serviceSub);
		servicesBand->Controls->Add(serviceFlow);
		page->Controls->Add(servicesBand);

		perksBand = gcnew Panel();
		perksBand->Name = L"homePerksBand";
		perksBand->BackColor = Color::White;
		Label^ perkKicker = gcnew Label();
		perkKicker->Name = L"perkKicker";
		perkKicker->Text = L"INCLUDED WITH EVERY BOOKING";
		perkKicker->Font = Theme::ButtonFont();
		perkKicker->ForeColor = Theme::GoldDeep();
		perkKicker->AutoSize = true;
		perksTitle = gcnew Label();
		perksTitle->Text = L"Perks you get, free";
		perksTitle->Font = Theme::Title();
		perksTitle->ForeColor = Theme::Ink();
		perksTitle->AutoSize = true;
		Label^ perkSub = gcnew Label();
		perkSub->Name = L"perkSub";
		perkSub->Text = L"More value on every trip, with no hidden extras.";
		perkSub->Font = Theme::Body();
		perkSub->ForeColor = Theme::Muted();
		perkSub->MaximumSize = System::Drawing::Size(900, 0);
		perkSub->AutoSize = true;
		perkSub->UseMnemonic = false;
		perkFlow = gcnew BufferedFlowLayoutPanel();
		perkFlow->Name = L"perkFlow";
		perkFlow->WrapContents = true;
		perkFlow->BackColor = Color::White;
		perkFlow->Controls->Add(gcnew PerkCard(L"\u25A1", L"Free seat selection", L"Pick your seat before you check in."));
		perkFlow->Controls->Add(gcnew PerkCard(L"\u2713", L"Free digital ticket", L"Download or print your e-ticket after payment."));
		perkFlow->Controls->Add(gcnew PerkCard(L"\u2191", L"Free carry-on baggage", L"One cabin bag within the posted allowance."));
		perkFlow->Controls->Add(gcnew PerkCard(L"\u260E", L"Free 24/7 support", L"Message us through your AeroEase account."));
		perksBand->Controls->Add(perkKicker);
		perksBand->Controls->Add(perksTitle);
		perksBand->Controls->Add(perkSub);
		perksBand->Controls->Add(perkFlow);
		page->Controls->Add(perksBand);

		Label^ placesKicker = gcnew Label();
		placesKicker->Name = L"placesKicker";
		placesKicker->Text = L"EXPLORE SOMEWHERE NEW";
		placesKicker->Font = Theme::ButtonFont();
		placesKicker->ForeColor = Theme::GoldDeep();
		placesKicker->AutoSize = true;
		placesTitle = gcnew Label();
		placesTitle->Name = L"placesTitle";
		placesTitle->Text = L"Popular destinations";
		placesTitle->Font = Theme::Title();
		placesTitle->ForeColor = Theme::Ink();
		placesTitle->AutoSize = true;
		page->Controls->Add(placesKicker);
		page->Controls->Add(placesTitle);

		BufferedFlowLayoutPanel^ flow = gcnew BufferedFlowLayoutPanel();
		flow->Name = L"homeDestFlow";
		flow->WrapContents = true;
		flow->BackColor = Color::White;
		DataTable^ spots = Database::Destinations();
		for each (DataRow^ row in spots->Rows) {
			DestinationCard^ card = gcnew DestinationCard(true);
			card->FromCode = Convert::ToString(row[L"from_code"])->Trim();
			card->ToCode = Convert::ToString(row[L"airport_code"])->Trim();
			card->TitleText = Convert::ToString(row[L"title"]);
			card->RegionText = Convert::ToString(row[L"region"]);
			card->BlurbText = Convert::ToString(row[L"blurb"]);
			card->Photo = Theme::LoadImage(Convert::ToString(row[L"image_file"]));
			card->FareText = nullptr;
			card->Click += gcnew EventHandler(this, &MainForm::DestinationClick);
			flow->Controls->Add(card);
		}
		page->Controls->Add(flow);

		homeBookCtaBand = gcnew Panel();
		homeBookCtaBand->Name = L"homeBookCtaBand";
		homeBookCtaBand->BackColor = Color::White;
		homeBookCenterButton = Theme::GoldButton(L"Book a flight now  \u2192", 260);
		homeBookCenterButton->Click += gcnew EventHandler(this, &MainForm::GoBookClick);
		Theme::Round(homeBookCenterButton, 12);
		homeBookCtaBand->Controls->Add(homeBookCenterButton);
		page->Controls->Add(homeBookCtaBand);

		popularFlightsBand = gcnew Panel();
		popularFlightsBand->Name = L"homePopularFlightsBand";
		popularFlightsBand->BackColor = Theme::PanelTint();
		Label^ popularKicker = gcnew Label();
		popularKicker->Name = L"popularFlightsKicker";
		popularKicker->Text = L"FROM MANILA";
		popularKicker->Font = Theme::ButtonFont();
		popularKicker->ForeColor = Theme::GoldDeep();
		popularKicker->AutoSize = true;
		popularFlightsTitle = gcnew Label();
		popularFlightsTitle->Text = L"Popular Flights Near you";
		popularFlightsTitle->Font = Theme::Title();
		popularFlightsTitle->ForeColor = Theme::Ink();
		popularFlightsTitle->AutoSize = true;
		popularFlightsFlow = gcnew BufferedFlowLayoutPanel();
		popularFlightsFlow->Name = L"popularFlightsFlow";
		popularFlightsFlow->WrapContents = true;
		popularFlightsFlow->BackColor = Theme::PanelTint();
		popularFlightsFlow->Padding = System::Windows::Forms::Padding(8, 4, 8, 8);
		popularFlightsLoaded = false;
		popularFlightsBand->Controls->Add(popularKicker);
		popularFlightsBand->Controls->Add(popularFlightsTitle);
		popularFlightsBand->Controls->Add(popularFlightsFlow);
		page->Controls->Add(popularFlightsBand);

		beforeFlyBand = gcnew Panel();
		beforeFlyBand->Name = L"homeBeforeFlyBand";
		beforeFlyBand->BackColor = Theme::NavyDeep();
		Label^ beforeKicker = gcnew Label();
		beforeKicker->Name = L"beforeKicker";
		beforeKicker->Text = L"REMINDER FOR ALL PASSENGERS";
		beforeKicker->Font = Theme::ButtonFont();
		beforeKicker->ForeColor = Theme::Gold();
		beforeKicker->AutoSize = true;
		Label^ beforeTitle = gcnew Label();
		beforeTitle->Name = L"beforeTitle";
		beforeTitle->Text = L"Before you fly";
		beforeTitle->Font = Theme::Title();
		beforeTitle->ForeColor = Color::White;
		beforeTitle->AutoSize = true;
		Label^ beforeSub = gcnew Label();
		beforeSub->Name = L"beforeSub";
		beforeSub->Text = L"A short checklist so check-in and boarding stay smooth.";
		beforeSub->Font = Theme::Body();
		beforeSub->ForeColor = Color::FromArgb(214, 244, 248);
		beforeSub->MaximumSize = System::Drawing::Size(720, 0);
		beforeSub->AutoSize = true;
		NumberedTip^ tip0 = gcnew NumberedTip(1, L"Arrive early", L"Be at the airport at least 2 hours before your flight so you have time to check in and board.");
		tip0->Name = L"tip0";
		NumberedTip^ tip1 = gcnew NumberedTip(2, L"Keep your ID ready", L"Bring a valid government-issued ID or passport, and your ticket details, for check-in.");
		tip1->Name = L"tip1";
		NumberedTip^ tip2 = gcnew NumberedTip(3, L"Pack smart", L"Keep valuables and essentials in your carry-on, and check your baggage limit before you leave home.");
		tip2->Name = L"tip2";
		Panel^ ctaBox = gcnew Panel();
		ctaBox->Name = L"ctaBox";
		ctaBox->BackColor = Theme::NavyDeep();
		Label^ ctaTitle = gcnew Label();
		ctaTitle->Text = L"Ready for your next trip?";
		ctaTitle->Font = Theme::Section();
		ctaTitle->ForeColor = Color::White;
		ctaTitle->AutoSize = true;
		ctaTitle->Location = Point(0, 0);
		Label^ ctaSub = gcnew Label();
		ctaSub->Text = L"Sign in to search flights, choose your seat, and get your ticket.";
		ctaSub->Font = Theme::Body();
		ctaSub->ForeColor = Color::FromArgb(214, 244, 248);
		ctaSub->MaximumSize = System::Drawing::Size(520, 0);
		ctaSub->AutoSize = true;
		ctaSub->Location = Point(0, 34);
		ctaBox->Controls->Add(ctaTitle);
		ctaBox->Controls->Add(ctaSub);
		bookNowButton = nullptr;
		beforeFlyBand->Controls->Add(beforeKicker);
		beforeFlyBand->Controls->Add(beforeTitle);
		beforeFlyBand->Controls->Add(beforeSub);
		beforeFlyBand->Controls->Add(tip0);
		beforeFlyBand->Controls->Add(tip1);
		beforeFlyBand->Controls->Add(tip2);
		beforeFlyBand->Controls->Add(ctaBox);
		page->Controls->Add(beforeFlyBand);

		Color footBg = Color::FromArgb(245, 247, 250);
		Panel^ foot = gcnew Panel();
		foot->Name = L"homeSiteFoot";
		foot->BackColor = footBg;
		foot->Height = 560;
		Panel^ topRule = gcnew Panel();
		topRule->Name = L"footTopRule";
		topRule->BackColor = Theme::Line();
		topRule->Height = 1;
		foot->Controls->Add(topRule);
		foot->Controls->Add(BuildFooterColumn(L"footCol0", L"Contact us", gcnew array<String^>{
			L"Customer support",
			L"Service guarantee",
			L"Help with bookings & tickets" }));
		foot->Controls->Add(BuildFooterColumn(L"footCol1", L"About", gcnew array<String^>{
			L"About AeroEase",
			L"Terms & conditions",
			L"Privacy statement",
			L"Accessibility" }));
		foot->Controls->Add(BuildFooterColumn(L"footCol2", L"Other services", gcnew array<String^>{
			L"Flight search & booking",
			L"Seat selection",
			L"E-tickets & receipts",
			L"Backup & restore data" }));
		Panel^ payCol = BuildFooterColumn(L"footCol3", L"Payment methods", gcnew array<String^>{
			L"Visa \u00B7 Mastercard",
			L"Maya \u00B7 GCash",
			L"Debit cards",
			L"Secure checkout in-app" });
		foot->Controls->Add(payCol);
		foot->Controls->Add(BuildFooterDivider(L"footDiv1"));
		foot->Controls->Add(BuildFooterAward(L"footAward0", L"Passenger-first support", L"24/7 help for your trip"));
		foot->Controls->Add(BuildFooterAward(L"footAward1", L"Digital travel experience", L"Tickets & receipts on demand"));
		foot->Controls->Add(BuildFooterAward(L"footAward2", L"Philippine routes network", L"Domestic flights across the islands"));
		foot->Controls->Add(BuildFooterDivider(L"footDiv2"));
		Label^ brand = gcnew Label();
		brand->Name = L"footBrand";
		brand->Text = L"AeroEase";
		brand->Font = Theme::Title();
		brand->ForeColor = Theme::Navy();
		brand->AutoSize = true;
		Label^ tag = gcnew Label();
		tag->Name = L"footTag";
		tag->Text = L"AeroEase is built for Philippine air travel\u2014search, book, pay, and fly with less hassle.";
		tag->Font = Theme::Small();
		tag->ForeColor = Theme::Muted();
		tag->AutoSize = true;
		tag->UseMnemonic = false;
		tag->TextAlign = ContentAlignment::TopCenter;
		foot->Controls->Add(brand);
		foot->Controls->Add(tag);
		foot->Controls->Add(BuildFooterDivider(L"footDiv3"));
		Label^ copy = gcnew Label();
		copy->Name = L"footCopy";
		copy->Text = L"Copyright \u00A9 2026 AeroEase. All rights reserved.";
		copy->Font = Theme::Small();
		copy->ForeColor = Theme::Muted();
		copy->AutoSize = true;
		Label^ op = gcnew Label();
		op->Name = L"footOperator";
		op->Text = L"Site operator: AeroEase Passenger Services";
		op->Font = Theme::Small();
		op->ForeColor = Theme::Muted();
		op->AutoSize = true;
		foot->Controls->Add(copy);
		foot->Controls->Add(op);
		page->Controls->Add(foot);

		Panel^ savedServices = servicesBand;
		Panel^ savedPerks = perksBand;
		Panel^ savedBeforeFly = beforeFlyBand;
		Mount(page);
		homePage = page;
		heroPanel = hero;
		homeFlow = flow;
		servicesBand = savedServices;
		perksBand = savedPerks;
		beforeFlyBand = savedBeforeFly;
		onHome = true;
		content->BackColor = Color::White;
		homeLayoutW = -1;
		homeLayoutHeroH = -1;
		if (!section) {
			homePreserveScroll = false;
			homeScrollRestoreY = 0;
		}
		LayoutHome(nullptr, nullptr);
		cachedHomePage = page;
		if (!section) {
			SetNav(L"home");
			ScrollHomeTop();
			QueueHomeAfterFirstPaint();
		}
	}

	void MainForm::HomeSearchClick(Object^ sender, EventArgs^) {
		if (!ConfirmRelease()) return;
		if (homeFrom == nullptr || homeTo == nullptr) return;
		prefFrom = CodeOf(homeFrom);
		prefTo = CodeOf(homeTo);
		prefDay = homeDate->Value.Date;
		prefCabin = homeCabin->Text;
		Button^ button = dynamic_cast<Button^>(sender);
		ComboBox^ sort = button == nullptr ? nullptr : dynamic_cast<ComboBox^>(button->Tag);
		prefSort = sort == nullptr ? L"Departure" : sort->Text;
		if (prefFrom == prefTo) {
			Theme::Error(L"Choose two different airports.");
			return;
		}
		SetNav(L"book");
		ShowResults();
	}

	void MainForm::DestinationClick(Object^ sender, EventArgs^) {
		DestinationCard^ card = dynamic_cast<DestinationCard^>(sender);
		if (card == nullptr) return;
		if (!ConfirmRelease()) return;
		DestinationSpot^ spot = Database::FindDestination(card->TitleText, card->ToCode, card->FromCode);
		if (spot == nullptr) {
			spot = gcnew DestinationSpot();
			spot->Title = card->TitleText;
			spot->Region = card->RegionText;
			spot->Blurb = card->BlurbText;
			spot->ImageFile = L"";
			spot->FromCode = card->FromCode;
			spot->ToCode = card->ToCode;
			spot->Highlights = L"\u2022 Local sights and guided day tours\r\n\u2022 Regional food and markets\r\n\u2022 Nearby beaches or viewpoints";
		}
		int scrollY = 0;
		if (homePage != nullptr)
			scrollY = Math::Max(0, -homePage->AutoScrollPosition.Y);
		if (homeFlow != nullptr) {
			int cardY = homeFlow->Top + card->Top;
			scrollY = Math::Max(scrollY, Math::Max(0, cardY - 40));
		}
		homeScrollRestoreY = scrollY;
		homePreserveScroll = true;

		DestinationDetailForm^ detail = gcnew DestinationDetailForm(spot);
		System::Windows::Forms::DialogResult detailResult = detail->ShowDialog(this);
		if (detailResult != System::Windows::Forms::DialogResult::OK) {
			homePreserveScroll = true;
			RestoreHomeScroll();
			if (IsHandleCreated)
				BeginInvoke(gcnew MethodInvoker(this, &MainForm::RestoreHomeScroll));
			return;
		}
		homePreserveScroll = false;
		prefFrom = card->FromCode;
		prefTo = card->ToCode;
		prefDay = DateTime::Today.AddDays(1);
		prefCabin = L"Economy";
		prefSort = L"Departure";
		SetNav(L"book");
		ShowResults();
	}

	void MainForm::ShowBook() {
		if (cachedBookPage != nullptr) {
			BindBookRefs(cachedBookPage);
			Mount(cachedBookPage);
			FinishBookMount(cachedBookPage);
			SetNav(L"book");
			return;
		}
		Panel^ page = Canvas();
		page->Visible = false;
		PlaceBanner(page, L"BOOK A FLIGHT", L"Book your flight");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		inner->Name = L"bookInner";

		Label^ bookTitle = gcnew Label();
		bookTitle->Text = L"Book your flight";
		bookTitle->Font = Theme::PageTitle();
		bookTitle->ForeColor = Theme::Navy();
		Theme::StyleFormTitle(bookTitle);
		bookTitle->TextAlign = ContentAlignment::MiddleCenter;
		bookTitle->SetBounds(0, 12, innerW, 68);

		homeFrom = Theme::Picker();
		homeFrom->Name = L"bookFrom";
		homeTo = Theme::Picker();
		homeTo->Name = L"bookTo";
		homeDate = Theme::DateField();
		homeDate->Name = L"bookDate";
		homeCabin = Theme::Picker();
		homeCabin->Name = L"bookCabin";
		ComboBox^ sort = Theme::Picker();
		sort->Name = L"bookSort";
		homeDate->MinDate = DateTime::Today;
		homeDate->MaxDate = DateTime::Today.AddDays(8);
		homeDate->Value = prefDay < homeDate->MinDate ? homeDate->MinDate : prefDay;
		homeCabin->Items->AddRange(gcnew array<Object^>{ L"Economy", L"Preferred", L"VIP", L"Any" });
		homeCabin->SelectedItem = prefCabin;
		sort->Items->AddRange(gcnew array<Object^>{ L"Departure", L"Lowest fare", L"Highest fare" });
		sort->SelectedItem = prefSort;
		FillAirports(homeFrom, prefFrom);
		FillAirports(homeTo, prefTo);

		int gap = 14;
		const int bookPad = 48;
		int avail = Math::Max(400, innerW - bookPad * 2);
		int fw = Math::Max(130, (avail - gap * 3) / 4);
		int rowW = fw * 4 + gap * 3;
		int x = bookPad + Math::Max(0, (avail - rowW) / 2);
		const int inch = 96;
		int belowTitle = inch * 2 - inch * 3;
		if (belowTitle < 36) belowTitle = 36;
		int labelY = bookTitle->Bottom + belowTitle;
		int labelH = 28;
		int fieldY = labelY + labelH;
		Label^ lblFrom = gcnew Label();
		lblFrom->Text = L"FROM";
		lblFrom->Font = Theme::PageLabel();
		lblFrom->ForeColor = Theme::GoldDeep();
		lblFrom->TextAlign = ContentAlignment::MiddleCenter;
		lblFrom->SetBounds(x, labelY, fw, labelH);
		homeFrom->Font = Theme::PageBody();
		homeFrom->SetBounds(x, fieldY, fw, 38);
		x += fw + gap;
		Label^ lblTo = gcnew Label();
		lblTo->Text = L"TO";
		lblTo->Font = Theme::PageLabel();
		lblTo->ForeColor = Theme::GoldDeep();
		lblTo->TextAlign = ContentAlignment::MiddleCenter;
		lblTo->SetBounds(x, labelY, fw, labelH);
		homeTo->Font = Theme::PageBody();
		homeTo->SetBounds(x, fieldY, fw, 38);
		x += fw + gap;
		Label^ lblDate = gcnew Label();
		lblDate->Text = L"DEPARTURE";
		lblDate->Font = Theme::PageLabel();
		lblDate->ForeColor = Theme::GoldDeep();
		lblDate->TextAlign = ContentAlignment::MiddleCenter;
		lblDate->SetBounds(x, labelY, fw, labelH);
		homeDate->Font = Theme::PageBody();
		homeDate->SetBounds(x, fieldY, fw, 38);
		x += fw + gap;
		Label^ lblCabin = gcnew Label();
		lblCabin->Text = L"CABIN";
		lblCabin->Font = Theme::PageLabel();
		lblCabin->ForeColor = Theme::GoldDeep();
		lblCabin->TextAlign = ContentAlignment::MiddleCenter;
		lblCabin->SetBounds(x, labelY, fw, labelH);
		homeCabin->Font = Theme::PageBody();
		homeCabin->SetBounds(x, fieldY, fw, 38);

		int sortW = 260;
		int sortX = (innerW - sortW) / 2;
		int sortLabelY = fieldY + 38 + 40;
		int sortFieldY = sortLabelY + labelH;
		Label^ lblSort = gcnew Label();
		lblSort->Text = L"SORT";
		lblSort->Font = Theme::PageLabel();
		lblSort->ForeColor = Theme::GoldDeep();
		lblSort->TextAlign = ContentAlignment::MiddleCenter;
		lblSort->SetBounds(sortX, sortLabelY, sortW, labelH);
		sort->Font = Theme::PageBody();
		sort->SetBounds(sortX, sortFieldY, sortW, 38);

		int searchY = sortFieldY + 38 + 28;
		Button^ search = Theme::Primary(L"Search flights", 200);
		search->Font = Theme::ButtonFont();
		Theme::Round(search, 10);
		int searchW = search->Width;
		search->SetBounds((innerW - searchW) / 2, searchY, searchW, 46);
		inner->Height = searchY + 46 + 24;
		search->Tag = sort;
		search->Click += gcnew EventHandler(this, &MainForm::HomeSearchClick);

		inner->Controls->AddRange(gcnew array<Control^>{
			bookTitle, lblFrom, homeFrom, lblTo, homeTo, lblDate, homeDate, lblCabin, homeCabin,
			lblSort, sort, search });
		page->Controls->Add(inner);
		cachedBookPage = page;
		Mount(page);
		FinishBookMount(page);
		SetNav(L"book");
	}

	void MainForm::ShowResults() {
		Panel^ page = Canvas();
		String^ route = prefFrom + L" to " + prefTo;
		int top = PlaceBanner(page, L"FLIGHT RESULTS", route);
		int wide = 0;
		Panel^ inner = OpenPageContent(page, wide);
		String^ title = prefFrom + L"  to  " + prefTo;
		int y = AddHeading(inner, 24, prefDay.ToString(L"dddd, dd MMMM"), title, prefCabin + L" cabin. A card ending in 0000 is declined later, so you can try the failed-payment path.", true);
		Button^ change = Theme::Quiet(L"Change search", 160);
		change->SetBounds((wide - 160) / 2, y - 8, 160, 38);
		change->Click += gcnew EventHandler(this, &MainForm::NavClick);
		change->Tag = L"book";
		inner->Controls->Add(change);
		y += 44;

		DataTable^ table = nullptr;
		try {
			table = Database::SearchFlights(prefFrom, prefTo, prefDay, prefCabin, prefSort);
		}
		catch (Exception^ ex) {
			Theme::Error(Database::Friendly(ex));
			table = gcnew DataTable();
		}
		if (table->Rows->Count == 0) {
			Label^ empty = gcnew Label();
			empty->Text = L"No seats on that day. Try the next morning, or switch the cabin.";
			empty->Font = Theme::Section();
			empty->ForeColor = Theme::Navy();
			empty->AutoSize = false;
			empty->UseMnemonic = false;
			empty->TextAlign = ContentAlignment::MiddleCenter;
			empty->SetBounds(24, y + 20, wide - 48, 48);
			inner->Controls->Add(empty);
		}
		int cardW = Math::Min(920, wide - 48);
		int cardX = Math::Max(24, (wide - cardW) / 2);
		for each (DataRow^ row in table->Rows) {
			Panel^ card = gcnew Panel();
			card->SetBounds(cardX, y, cardW, 100);
			card->BackColor = Color::White;
			DateTime depart = Convert::ToDateTime(row[L"departure_time"]);
			DateTime arrive = Convert::ToDateTime(row[L"arrival_time"]);
			Decimal base = Convert::ToDecimal(row[L"base_fare"]);
			int eco = Convert::ToInt32(row[L"eco_left"]);
			int pref = row->Table->Columns->Contains(L"pref_left") ? Convert::ToInt32(row[L"pref_left"]) : 0;
			int vip = row->Table->Columns->Contains(L"vip_left") ? Convert::ToInt32(row[L"vip_left"]) : 0;
			String^ cabin = prefCabin == L"VIP" ? L"VIP" : (prefCabin == L"Preferred" ? L"Preferred" : L"Economy");
			if (prefCabin == L"Any") cabin = L"Economy";
			String^ error = nullptr;
			FareQuote^ quote = Database::Quote(base, cabin, L"", false, error);
			Label^ number = gcnew Label();
			number->Text = Convert::ToString(row[L"flight_number"]);
			number->Font = Theme::Section();
			number->ForeColor = Theme::Navy();
			Theme::StyleFormHeading(number);
			number->TextAlign = ContentAlignment::MiddleCenter;
			number->SetBounds(18, 18, 120, 32);
			Label^ craft = gcnew Label();
			craft->Text = Convert::ToString(row[L"model"]);
			craft->ForeColor = Theme::Muted();
			craft->Font = Theme::Small();
			craft->TextAlign = ContentAlignment::MiddleCenter;
			craft->SetBounds(18, 50, 180, 20);
			Label^ leave = gcnew Label();
			leave->Text = Theme::Clock(depart) + L"   " + Convert::ToString(row[L"origin_code"]);
			leave->Font = Theme::Section();
			Theme::StyleFormHeading(leave);
			leave->TextAlign = ContentAlignment::MiddleCenter;
			leave->SetBounds(200, 16, 200, 32);
			Label^ land = gcnew Label();
			land->Text = Theme::Clock(arrive) + L"   " + Convert::ToString(row[L"dest_code"]);
			land->Font = Theme::Section();
			Theme::StyleFormHeading(land);
			land->TextAlign = ContentAlignment::MiddleCenter;
			land->SetBounds(420, 16, 200, 32);
			Label^ meta = gcnew Label();
			meta->Text = Theme::Duration(depart, arrive) + L"   ·   " + (eco + pref + vip).ToString() + L" seats open";
			meta->ForeColor = Theme::Muted();
			meta->Font = Theme::Small();
			meta->TextAlign = ContentAlignment::MiddleCenter;
			meta->SetBounds(200, 50, 420, 20);
			Label^ price = gcnew Label();
			price->Text = Theme::Peso(quote->Base);
			price->Font = Theme::Fare();
			price->ForeColor = Theme::Navy();
			Theme::StyleFormHeading(price);
			price->TextAlign = ContentAlignment::MiddleCenter;
			price->SetBounds(cardW - 320, 18, 170, 34);
			Label^ cabinNote = gcnew Label();
			String^ left = cabin == L"VIP" ? vip.ToString() : (cabin == L"Preferred" ? pref.ToString() : eco.ToString());
			cabinNote->Text = Database::CabinLabel(cabin) + L"  ·  " + left + L" left";
			cabinNote->ForeColor = Theme::Muted();
			cabinNote->Font = Theme::Small();
			cabinNote->TextAlign = ContentAlignment::MiddleCenter;
			cabinNote->SetBounds(cardW - 320, 52, 180, 22);
			Button^ select = Theme::Primary(L"Select", 100);
			select->SetBounds(cardW - 130, 28, 110, 40);
			select->Tag = Convert::ToInt32(row[L"flight_id"]);
			select->Click += gcnew EventHandler(this, &MainForm::ResultClick);
			card->Controls->AddRange(gcnew array<Control^>{ number, craft, leave, land, meta, price, cabinNote, select });
			inner->Controls->Add(card);
			y += 104;
		}
		inner->Height = y + 30;
		page->Controls->Add(inner);
		Mount(page);
		SetNav(L"book");
	}

	void MainForm::ResultClick(Object^ sender, EventArgs^) {
		Button^ button = (Button^)sender;
		ShowFlight((int)button->Tag);
	}

	void MainForm::BookingBackClick(Object^ sender, EventArgs^) {
		Button^ button = dynamic_cast<Button^>(sender);
		if (button == nullptr) return;
		String^ step = dynamic_cast<String^>(button->Tag);
		if (step == L"book") ShowBook();
		else if (step == L"results") ShowResults();
		else if (step == L"flight" && draft != nullptr && draft->Flight != nullptr) ShowFlight(draft->Flight->FlightId);
		else if (step == L"seats") ShowSeats();
		else if (step == L"passenger") ShowPassenger();
	}

	void MainForm::ShowFlight(int flightId) {
		FlightView^ flight = Database::LoadFlight(flightId);
		if (flight == nullptr) { Theme::Error(L"That flight is no longer available."); return; }
		if (draft == nullptr) draft = gcnew BookingDraft();
		draft->Flight = flight;
		pagePhoto = Theme::LoadImage(flight->ImageFile);
		pageCaption = flight->Title;

		Panel^ page = Canvas();
		PlaceBanner(page, L"FLIGHT DETAILS", flight->FlightNumber);
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, flight->FlightNumber + L"   ·   " + flight->Aircraft, flight->OriginCity + L" to " + flight->DestCity, flight->OriginName + L"  →  " + flight->DestName, true);
		const int pad = 24;
		const int gutter = 24;
		bool sideBySide = innerW >= 720;
		int photoW = sideBySide
			? Math::Max(300, (innerW - pad * 2 - gutter) * 2 / 5)
			: innerW - pad * 2;
		int textW = sideBySide ? Math::Max(280, innerW - pad * 2 - gutter - photoW) : photoW;
		int rightX = sideBySide ? pad + textW + gutter : pad;
		int rowTop = y;
		int photoH = sideBySide ? 400 : 260;

		BufferedPanel^ photo = gcnew BufferedPanel();
		photo->Paint += gcnew PaintEventHandler(this, &MainForm::PhotoPaint);

		int ly = rowTop;
		Label^ times = gcnew Label();
		times->Text = Theme::When(flight->Depart) + L"\r\n" + Theme::When(flight->Arrive) + L"\r\n"
			+ Theme::Duration(flight->Depart, flight->Arrive) + L"   ·   " + flight->Registration;
		times->Font = Theme::Section();
		times->ForeColor = Theme::Ink();
		times->AutoSize = false;
		times->UseMnemonic = false;
		times->TextAlign = ContentAlignment::TopLeft;
		times->SetBounds(pad, ly, textW, 112);
		ly = ly + 112 + 22;

		Label^ story = Theme::WrapLabel(flight->Blurb, Theme::Title(), Theme::Navy(), textW);
		story->Location = Point(pad, ly);
		ly += story->PreferredSize.Height + 14;

		String^ ignore = nullptr;
		FareQuote^ eco = Database::Quote(flight->BaseFare, L"Economy", L"", false, ignore);
		FareQuote^ pref = Database::Quote(flight->BaseFare, L"Preferred", L"", false, ignore);
		FareQuote^ vip = Database::Quote(flight->BaseFare, L"VIP", L"", false, ignore);
		String^ faresText = L"Economy  " + Theme::Peso(eco->Base) + L"    " + flight->EcoLeft.ToString() + L" open\r\n"
			+ L"Preferred  " + Theme::Peso(pref->Base) + L"    " + flight->PrefLeft.ToString() + L" open\r\n"
			+ L"VIP  " + Theme::Peso(vip->Base) + L"    " + flight->VipLeft.ToString() + L" open\r\n"
			+ L"Taxes, PHP 185 service charge, and optional travel insurance are added on payment.";
		Label^ fares = Theme::WrapLabel(faresText, Theme::Section(), Theme::Ink(), textW);
		fares->Location = Point(pad, ly);
		ly += fares->PreferredSize.Height + 16;

		Button^ back = Theme::Quiet(L"\u2190 Back", 120);
		back->Tag = L"results";
		back->Click += gcnew EventHandler(this, &MainForm::BookingBackClick);
		Button^ seats = Theme::GoldButton(L"Choose a seat", 200);
		seats->Click += gcnew EventHandler(this, &MainForm::SeatContinueClick);
		seats->Tag = L"open-map";
		back->SetBounds(pad, ly, 120, 42);
		seats->SetBounds(pad + 136, ly, 200, 42);
		ly = ly + 42 + 20;

		if (sideBySide) {
			photo->SetBounds(rightX, rowTop, photoW, photoH);
		}
		else {
			photo->SetBounds(pad, ly, photoW, photoH);
			ly = ly + photoH + 16;
		}

		int contentBottom = Math::Max(ly, rowTop + photoH) + pad;
		inner->Controls->AddRange(gcnew array<Control^>{ photo, times, story, fares, back, seats });
		inner->Height = contentBottom;
		page->Controls->Add(inner);
		Mount(page);
	}

	void MainForm::ShowSeats() {
		if (draft == nullptr || draft->Flight == nullptr) { ShowBook(); return; }
		FlightView^ flight = draft->Flight;
		DataTable^ table = Database::Seats(flight->FlightId);
		Dictionary<String^, SeatInfo^>^ map = gcnew Dictionary<String^, SeatInfo^>();
		seatButtons = gcnew array<Button^>(table->Rows->Count);
		int index = 0;
		for each (DataRow^ row in table->Rows) {
			SeatInfo^ info = gcnew SeatInfo();
			info->SeatId = Convert::ToInt32(row[L"seat_id"]);
			info->Number = Convert::ToString(row[L"seat_number"])->Trim();
			info->Cabin = Convert::ToString(row[L"seat_class"])->Trim();
			info->Status = Convert::ToString(row[L"seat_status"])->Trim();
			info->LockedBy = row[L"locked_by"] == DBNull::Value ? 0 : Convert::ToInt32(row[L"locked_by"]);
			map[info->Number] = info;
		}
		Panel^ page = Canvas();
		PlaceBanner(page, L"", L"");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 24, flight->FlightNumber, L"Choose a seat", L"Row 1 is VIP, row 2 is Preferred, rows 3–5 are Economy. Gold = VIP, blue = Preferred, white = Economy.", true);
		array<String^>^ letters = gcnew array<String^>{ L"A", L"B", L"C", L"D", L"E", L"F" };
		int mapW = Math::Min(520, innerW - 48);
		int mapX = (innerW - mapW) / 2;
		BufferedPanel^ mapPanel = gcnew BufferedPanel();
		mapPanel->SetBounds(mapX, y, mapW, 368);
		mapPanel->BackColor = Color::White;
		const int gridW = 362;
		int rowLeft = Math::Max(8, (mapW - gridW) / 2);
		int seatOrigin = rowLeft + 32;
		Label^ front = gcnew Label();
		front->Text = L"Front of the cabin";
		front->ForeColor = Theme::Muted();
		front->Font = Theme::Small();
		front->TextAlign = ContentAlignment::MiddleCenter;
		front->SetBounds(0, 12, mapW, 18);
		mapPanel->Controls->Add(front);
		for (int row = 1; row <= 5; row++) {
			Label^ rowLabel = gcnew Label();
			rowLabel->Text = row.ToString();
			rowLabel->SetBounds(rowLeft, 36 + (row - 1) * 52, 24, 36);
			rowLabel->TextAlign = ContentAlignment::MiddleCenter;
			rowLabel->ForeColor = Theme::Muted();
			mapPanel->Controls->Add(rowLabel);
			for (int col = 0; col < 6; col++) {
				String^ number = row.ToString() + letters[col];
				if (!map->ContainsKey(number)) continue;
				Button^ seat = gcnew Button();
				seat->Text = number;
				seat->Tag = map[number];
				seat->FlatStyle = FlatStyle::Flat;
				seat->Font = Theme::Small();
				seat->Cursor = Cursors::Hand;
				int x = seatOrigin + col * 52 + (col >= 3 ? 24 : 0);
				seat->SetBounds(x, 36 + (row - 1) * 52, 46, 40);
				seat->Click += gcnew EventHandler(this, &MainForm::SeatClick);
				seatButtons[index++] = seat;
				mapPanel->Controls->Add(seat);
			}
		}
		selectedSeat = nullptr;
		if (draft->Held) {
			for each (Button^ seat in seatButtons) {
				if (seat == nullptr) continue;
				SeatInfo^ info = (SeatInfo^)seat->Tag;
				if (info->SeatId == draft->SeatId) selectedSeat = info;
			}
		}
		RestyleSeats();
		int blockW = Math::Min(640, innerW - 48);
		int blockX = (innerW - blockW) / 2;
		const int seatInch = 96;
		int summaryH = 84;
		int actionsY = y + mapPanel->Height + 28 + seatInch / 2;
		seatSummary = gcnew Label();
		seatSummary->SetBounds(blockX, actionsY, blockW, summaryH);
		seatSummary->Font = Theme::Section();
		seatSummary->ForeColor = Theme::Ink();
		seatSummary->AutoSize = false;
		seatSummary->UseMnemonic = false;
		seatSummary->TextAlign = ContentAlignment::MiddleCenter;
		seatSummary->Text = selectedSeat == nullptr ? L"Select an open seat." : L"Holding " + selectedSeat->Number + L".";
		seatContinue = Theme::GoldButton(L"Continue", 180);
		seatContinue->Enabled = selectedSeat != nullptr;
		seatContinue->Click += gcnew EventHandler(this, &MainForm::SeatContinueClick);
		Button^ back = Theme::Quiet(L"\u2190 Back", 120);
		back->Tag = L"flight";
		back->Click += gcnew EventHandler(this, &MainForm::BookingBackClick);
		Button^ details = Theme::Quiet(L"Flight details", 160);
		details->Tag = flight->FlightId;
		details->Click += gcnew EventHandler(this, &MainForm::ResultClick);
		int btnY = actionsY + summaryH + 24;
		CenterButtonRow(inner, btnY, 42, gcnew array<Button^>{ back, seatContinue, details }, 16);
		String^ legendText = L"VIP gold · Preferred blue · Economy white.\r\nA held seat is kept for about 20 minutes.";
		Label^ legend = Theme::WrapLabel(legendText, Theme::Body(), Theme::Muted(), blockW);
		legend->Location = Point((innerW - legend->PreferredSize.Width) / 2, btnY + 42 + 16);
		inner->Controls->AddRange(gcnew array<Control^>{ mapPanel, seatSummary, back, seatContinue, details, legend });
		inner->Height = legend->Bottom + 48;
		page->Controls->Add(inner);
		Mount(page);
	}

	void MainForm::RestyleSeats() {
		if (seatButtons == nullptr) return;
		for each (Button^ button in seatButtons) {
			if (button == nullptr) continue;
			SeatInfo^ info = (SeatInfo^)button->Tag;
			bool mine = selectedSeat != nullptr && info->SeatId == selectedSeat->SeatId;
			bool open = info->Status == L"Available" || (session != nullptr && info->Status == L"Locked" && info->LockedBy == session->CustomerId);
			button->Enabled = open;
			button->FlatAppearance->BorderColor = Theme::Line();
			button->FlatAppearance->BorderSize = 1;
			if (mine) {
				button->BackColor = Theme::Navy();
				button->ForeColor = Color::White;
			}
			else if (!open) {
				button->BackColor = Color::FromArgb(226, 222, 214);
				button->ForeColor = Theme::Muted();
			}
			else if (info->Cabin == L"VIP" || info->Cabin == L"Business") {
				button->BackColor = Theme::Gold();
				button->ForeColor = Theme::NavyDeep();
			}
			else if (info->Cabin == L"Preferred") {
				button->BackColor = Color::FromArgb(214, 236, 248);
				button->ForeColor = Theme::Navy();
			}
			else {
				button->BackColor = Color::White;
				button->ForeColor = Theme::Navy();
			}
		}
	}

	void MainForm::SeatClick(Object^ sender, EventArgs^) {
		Button^ button = (Button^)sender;
		selectedSeat = (SeatInfo^)button->Tag;
		RestyleSeats();
		if (seatSummary != nullptr) {
			String^ error = nullptr;
			FareQuote^ quote = Database::Quote(draft->Flight->BaseFare, selectedSeat->Cabin, L"", draft != nullptr && draft->WantInsurance, error);
			seatSummary->Text = selectedSeat->Number + L"  ·  " + Database::CabinLabel(selectedSeat->Cabin) + L"\r\n" + Theme::Peso(quote->Base) + L" before taxes and fees.";
		}
		if (seatContinue != nullptr) seatContinue->Enabled = true;
	}

	void MainForm::SeatContinueClick(Object^ sender, EventArgs^) {
		Button^ button = dynamic_cast<Button^>(sender);
		if (button != nullptr && dynamic_cast<String^>(button->Tag) != nullptr) {
			ShowSeats();
			return;
		}
		if (selectedSeat == nullptr) {
			Theme::Error(L"Choose a seat first.");
			return;
		}
		if (!RequireLogin()) return;
		try {
			if (!(draft->Held && draft->SeatId == selectedSeat->SeatId)) {
				String^ error = nullptr;
				if (!Database::LockSeat(draft->Flight->FlightId, selectedSeat->SeatId, session->CustomerId, error)) {
					Theme::Error(error);
					ShowSeats();
					return;
				}
			}
			draft->SeatId = selectedSeat->SeatId;
			draft->SeatNumber = selectedSeat->Number;
			draft->Cabin = selectedSeat->Cabin;
			draft->Held = true;
			String^ error = nullptr;
			draft->Fare = Database::Quote(draft->Flight->BaseFare, draft->Cabin, draft->Promo, draft->WantInsurance, error);
			ShowPassenger();
		}
		catch (Exception^ ex) {
			Theme::Error(Database::Friendly(ex));
		}
	}

	void MainForm::ShowPassenger() {
		if (draft == nullptr || !draft->Held) { ShowSeats(); return; }
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"PASSENGER", L"Traveler details");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		const int halfInch = 48;
		int y = AddHeading(inner, 16, draft->SeatNumber + L" is held", L"Who is flying?", L"The name should match the travel document. One passenger is booked on this seat.", true, halfInch);
		int formW = 560;
		int formX = Math::Max(24, (innerW - formW) / 2);
		passFirst = Theme::Field();
		passLast = Theme::Field();
		passGender = Theme::Picker();
		passNation = Theme::Picker();
		passDob = Theme::DateField();
		passDocType = Theme::Picker();
		passDocNo = Theme::Field();
		passGender->Items->AddRange(gcnew array<Object^>{ L"Female", L"Male", L"Unspecified" });
		passNation->Items->AddRange(gcnew array<Object^>{ L"Filipino", L"American", L"Australian", L"British", L"Canadian", L"Chinese", L"Japanese", L"Korean", L"Singaporean" });
		passDocType->Items->AddRange(gcnew array<Object^>{ L"Passport", L"Philippine National ID", L"Driver's License" });
		passDob->MaxDate = DateTime::Today;
		passDob->Value = DateTime(2000, 1, 1);
		passGender->SelectedIndex = 0;
		passNation->SelectedIndex = 0;
		passDocType->SelectedIndex = 0;
		if (!String::IsNullOrWhiteSpace(draft->FirstName)) {
			passFirst->Text = draft->FirstName;
			passLast->Text = draft->LastName;
			passDocNo->Text = draft->DocNumber;
			if (draft->Dob.Year > 1920) passDob->Value = draft->Dob;
		}
		else {
			array<String^>^ parts = session->FullName->Split(gcnew array<Char>{ ' ' }, 2);
			passFirst->Text = parts[0];
			if (parts->Length > 1) passLast->Text = parts[1];
		}
		array<String^>^ names = gcnew array<String^>{ L"FIRST NAME", L"LAST NAME", L"DATE OF BIRTH", L"GENDER", L"NATIONALITY", L"DOCUMENT", L"DOCUMENT NUMBER" };
		array<Control^>^ fields = gcnew array<Control^>{ passFirst, passLast, passDob, passGender, passNation, passDocType, passDocNo };
		for (int i = 0; i < fields->Length; i++) {
			int col = i % 2;
			int row = i / 2;
			Label^ label = Theme::Caption(names[i]);
			Theme::PinCaption(label);
			label->TextAlign = ContentAlignment::MiddleCenter;
			label->SetBounds(formX + col * 280, y + row * 74, 250, 20);
			fields[i]->SetBounds(formX + col * 280, y + 20 + row * 74, 250, 32);
			if (TextBox^ box = dynamic_cast<TextBox^>(fields[i])) box->MaxLength = i >= 5 ? 20 : 60;
			inner->Controls->Add(label);
			inner->Controls->Add(fields[i]);
		}
		passInsurance = gcnew CheckBox();
		passInsurance->Text = L"Add AeroEase Travel Shield (PHP 299) — flight ticket insurance";
		passInsurance->Font = Theme::Small();
		passInsurance->ForeColor = Theme::Ink();
		passInsurance->Checked = draft->WantInsurance;
		passInsurance->SetBounds(formX, y + 286, formW, 28);
		Label^ perks = Theme::WrapLabel(Database::CabinPerks(draft->Cabin), Theme::Small(), Theme::Muted(), formW);
		perks->Location = Point(formX, y + 318);
		Button^ next = Theme::GoldButton(L"Review fare", 180);
		int passActionsY = perks->Bottom + 18 + halfInch;
		next->Click += gcnew EventHandler(this, &MainForm::PassengerContinueClick);
		Button^ back = Theme::Quiet(L"\u2190 Back", 120);
		back->Tag = L"seats";
		back->Click += gcnew EventHandler(this, &MainForm::BookingBackClick);
		CenterButtonRow(inner, passActionsY, 42, gcnew array<Button^>{ back, next }, 16);
		inner->Controls->AddRange(gcnew array<Control^>{ passInsurance, perks, next, back });
		inner->Height = passActionsY + 70;
		page->Controls->Add(inner);
		Mount(page);
	}

	void MainForm::PassengerContinueClick(Object^, EventArgs^) {
		if (passFirst->Text->Trim()->Length < 1 || passLast->Text->Trim()->Length < 1) {
			Theme::Error(L"Enter the passenger's first and last name.");
			return;
		}
		if (passDocNo->Text->Trim()->Length < 5) {
			Theme::Error(L"Enter a document number of at least 5 characters.");
			return;
		}
		if (passDob->Value.Date > DateTime::Today) {
			Theme::Error(L"Date of birth cannot be in the future.");
			return;
		}
		draft->FirstName = passFirst->Text->Trim();
		draft->LastName = passLast->Text->Trim();
		draft->Gender = passGender->Text;
		draft->Nationality = passNation->Text;
		draft->Dob = passDob->Value.Date;
		draft->DocType = passDocType->Text;
		draft->DocNumber = passDocNo->Text->Trim();
		draft->WantInsurance = passInsurance != nullptr && passInsurance->Checked;
		ShowPayment();
	}

	void MainForm::RefreshFare() {
		if (draft == nullptr || draft->Fare == nullptr) return;
		if (fareBase != nullptr) fareBase->Text = Theme::Peso(draft->Fare->Base);
		if (fareOff != nullptr) {
			if (draft->Fare->Discount > 0) {
				fareOff->Text = L"-" + Theme::Peso(draft->Fare->Discount);
				fareOff->ForeColor = Theme::Good();
			}
			else {
				fareOff->Text = Theme::Peso(0);
				fareOff->ForeColor = Theme::Ink();
			}
		}
		if (fareTax != nullptr) fareTax->Text = Theme::Peso(draft->Fare->Taxes);
		if (fareFee != nullptr) fareFee->Text = Theme::Peso(draft->Fare->Fees);
		if (fareInsurance != nullptr) fareInsurance->Text = Theme::Peso(draft->Fare->Insurance);
		if (fareTotal != nullptr) fareTotal->Text = Theme::Peso(draft->Fare->Total);
		if (promoNote != nullptr) promoNote->Text = draft->Fare->Note;
	}

	void MainForm::ShowPayment() {
		if (draft == nullptr || !draft->Held) { ShowSeats(); return; }
		String^ error = nullptr;
		draft->Fare = Database::Quote(draft->Flight->BaseFare, draft->Cabin, draft->Promo, draft->WantInsurance, error);
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"PAYMENT", draft->Flight->OriginCity + L" to " + draft->Flight->DestCity);
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, L"Finalize payment", draft->Flight->OriginCity + L" to " + draft->Flight->DestCity,
			L"Enter payment on the left. Your trip, seat, and fare breakdown are in Price details.", true, 8);
		Label^ steps = gcnew Label();
		steps->Text = L"Seats  \u2192  Passenger  \u2192  Payment  \u2192  Ticket";
		steps->Font = Theme::PageBody();
		steps->ForeColor = Theme::Muted();
		steps->TextAlign = ContentAlignment::MiddleCenter;
		steps->AutoSize = false;
		steps->UseMnemonic = false;
		steps->SetBounds(0, y + 4, innerW, 30);
		y += 38;

		const int gutter = 28;
		const int blockMax = Math::Min(980, Math::Max(320, innerW - 48));
		bool wide = blockMax >= 720;
		int blockX = Math::Max(0, (innerW - blockMax) / 2);
		int priceCardW = wide ? Math::Min(440, Math::Max(380, blockMax * 40 / 100)) : blockMax;
		int payCardW = wide ? (blockMax - priceCardW - gutter) : blockMax;
		int payCardX = blockX;
		int priceCardX = wide ? (blockX + payCardW + gutter) : blockX;
		int cardTop = y + 12;

		Panel^ priceCard = gcnew Panel();
		priceCard->BackColor = Color::Transparent;
		priceCard->SetBounds(priceCardX, cardTop, priceCardW, 430);
		Label^ priceTitle = gcnew Label();
		priceTitle->Text = L"Price details";
		priceTitle->Font = Theme::Section();
		priceTitle->ForeColor = Theme::Ink();
		priceTitle->AutoSize = false;
		priceTitle->UseMnemonic = false;
		priceTitle->SetBounds(0, 0, priceCardW, 28);
		Label^ priceRoute = gcnew Label();
		priceRoute->Text = draft->Flight->OriginCity + L" to " + draft->Flight->DestCity;
		priceRoute->Font = Theme::Small();
		priceRoute->ForeColor = Theme::Muted();
		priceRoute->AutoSize = false;
		priceRoute->UseMnemonic = false;
		priceRoute->SetBounds(0, 32, priceCardW, 22);
		Label^ priceFlight = gcnew Label();
		priceFlight->Text = draft->Flight->FlightNumber + L"  \u00b7  " + Theme::When(draft->Flight->Depart);
		priceFlight->Font = Theme::Small();
		priceFlight->ForeColor = Theme::Muted();
		priceFlight->AutoSize = false;
		priceFlight->UseMnemonic = false;
		priceFlight->SetBounds(0, 54, priceCardW, 22);
		Label^ pricePassenger = gcnew Label();
		pricePassenger->Text = draft->FirstName + L" " + draft->LastName;
		pricePassenger->Font = Theme::Small();
		pricePassenger->ForeColor = Theme::Muted();
		pricePassenger->AutoSize = false;
		pricePassenger->UseMnemonic = false;
		pricePassenger->SetBounds(0, 76, priceCardW, 22);
		Label^ priceSeat = gcnew Label();
		priceSeat->Text = L"Seat " + draft->SeatNumber + L"  \u00b7  " + Database::CabinLabel(draft->Cabin);
		priceSeat->Font = Theme::Small();
		priceSeat->ForeColor = Theme::Muted();
		priceSeat->AutoSize = false;
		priceSeat->UseMnemonic = false;
		priceSeat->SetBounds(0, 98, priceCardW, 22);
		fareBase = gcnew Label();
		fareOff = gcnew Label();
		fareTax = gcnew Label();
		fareFee = gcnew Label();
		fareInsurance = gcnew Label();
		fareTotal = gcnew Label();
		promoNote = gcnew Label();
		int rowY = 132;
		rowY = AddPayPriceRow(priceCard, rowY, priceCardW, L"Base fare", fareBase);
		rowY = AddPayPriceRow(priceCard, rowY, priceCardW, L"Discount", fareOff);
		rowY = AddPayPriceRow(priceCard, rowY, priceCardW, L"Taxes (12%)", fareTax);
		rowY = AddPayPriceRow(priceCard, rowY, priceCardW, L"Service charge", fareFee);
		rowY = AddPayPriceRow(priceCard, rowY, priceCardW, L"Travel insurance", fareInsurance);
		Panel^ rule = gcnew Panel();
		rule->BackColor = Theme::Line();
		rule->SetBounds(0, rowY + 8, priceCardW, 1);
		rowY += 20;
		Label^ prepay = gcnew Label();
		prepay->Text = L"Prepay online";
		prepay->Font = Theme::PageLabel();
		prepay->ForeColor = Theme::Ink();
		prepay->AutoSize = false;
		prepay->UseMnemonic = false;
		prepay->SetBounds(0, rowY, priceCardW / 2, 32);
		fareTotal->Font = Theme::Fare();
		fareTotal->ForeColor = Theme::Navy();
		fareTotal->AutoSize = false;
		fareTotal->UseMnemonic = false;
		fareTotal->TextAlign = ContentAlignment::MiddleRight;
		fareTotal->SetBounds(priceCardW / 2, rowY - 2, priceCardW / 2, 36);
		rowY += 44;
		promoNote->ForeColor = Theme::Good();
		promoNote->Font = Theme::Small();
		promoNote->AutoSize = false;
		promoNote->UseMnemonic = false;
		promoNote->SetBounds(0, rowY, priceCardW, 40);
		rowY += 44;
		promoBox = Theme::Field();
		promoBox->Text = draft->Promo;
		promoBox->Font = Theme::PageBody();
		Button^ apply = Theme::Quiet(L"Apply", 100);
		apply->Click += gcnew EventHandler(this, &MainForm::ApplyPromoClick);
		promoBox->SetBounds(0, rowY, priceCardW - 96, 34);
		apply->SetBounds(priceCardW - 88, rowY - 2, 88, 38);
		priceCard->Controls->AddRange(gcnew array<Control^>{ priceTitle, priceRoute, priceFlight, pricePassenger, priceSeat, rule, prepay, fareTotal, promoNote, promoBox, apply });
		priceCard->Height = rowY + 52;
		RefreshFare();

		Panel^ payCard = gcnew Panel();
		payCard->BackColor = Color::Transparent;
		payCard->SetBounds(payCardX, cardTop, payCardW, 430);
		Label^ payTitle = gcnew Label();
		payTitle->Text = L"Payment method";
		payTitle->Font = Theme::Section();
		payTitle->ForeColor = Theme::Ink();
		payTitle->SetBounds(24, 18, payCardW - 48, 28);
		payMethod = Theme::Picker();
		payMethod->Items->AddRange(gcnew array<Object^>{ L"Card", L"GCash", L"Maya" });
		payMethod->SelectedIndex = 0;
		payMethod->Font = Theme::PageBody();
		payMethod->SetBounds(24, 54, payCardW - 48, 36);
		payMethod->SelectedIndexChanged += gcnew EventHandler(this, &MainForm::MethodChanged);

		const int formZoneH = 210;
		int formY = 100;
		int fieldW = payCardW - 48;
		int fieldX = 24;
		cardPanel = gcnew Panel();
		cardPanel->SetBounds(0, formY, payCardW, formZoneH);
		cardPanel->BackColor = Color::Transparent;
		cardName = Theme::Field();
		cardNumber = Theme::Field();
		cardExpiry = Theme::Field();
		cardCvv = Theme::Field();
		cardNumber->MaxLength = 19;
		cardExpiry->MaxLength = 5;
		cardCvv->MaxLength = 4;
		cardCvv->UseSystemPasswordChar = true;
		Label^ nameLabel = Theme::Caption(L"NAME ON CARD");
		Label^ numberLabel = Theme::Caption(L"CARD NUMBER");
		Label^ expiryLabel = Theme::Caption(L"EXPIRY MM/YY");
		Label^ cvvLabel = Theme::Caption(L"CVV");
		nameLabel->SetBounds(fieldX, 0, fieldW, 20);
		cardName->SetBounds(fieldX, 22, fieldW, 34);
		numberLabel->SetBounds(fieldX, 64, fieldW, 20);
		cardNumber->SetBounds(fieldX, 86, fieldW, 34);
		expiryLabel->SetBounds(fieldX, 128, 200, 20);
		cardExpiry->SetBounds(fieldX, 150, 180, 34);
		cvvLabel->SetBounds(fieldX + 200, 128, 100, 20);
		cardCvv->SetBounds(fieldX + 200, 150, 100, 34);
		cardPanel->Controls->AddRange(gcnew array<Control^>{ nameLabel, cardName, numberLabel, cardNumber, expiryLabel, cardExpiry, cvvLabel, cardCvv });

		walletPanel = gcnew Panel();
		walletPanel->SetBounds(0, formY, payCardW, 120);
		walletPanel->BackColor = Color::Transparent;
		walletPanel->Visible = false;
		Label^ walletLabel = Theme::Caption(L"MOBILE NUMBER");
		walletNumber = Theme::Field();
		walletNumber->MaxLength = 13;
		int walletFieldW = Math::Min(320, fieldW);
		int walletFieldX = (payCardW - walletFieldW) / 2;
		walletLabel->TextAlign = ContentAlignment::MiddleCenter;
		walletLabel->SetBounds(walletFieldX, 12, walletFieldW, 20);
		walletNumber->SetBounds(walletFieldX, 36, walletFieldW, 36);
		walletPanel->Controls->Add(walletLabel);
		walletPanel->Controls->Add(walletNumber);

		Label^ hint = gcnew Label();
		hint->Text = L"A card ending in 0000 is declined — you can retry or cancel (seat unlocks).\r\nAny other complete card, GCash, or Maya number is approved.";
		hint->ForeColor = Theme::Muted();
		hint->Font = Theme::Small();
		hint->AutoSize = false;
		hint->UseMnemonic = false;
		hint->SetBounds(24, formY + formZoneH + 8, payCardW - 48, 52);
		payCard->Controls->AddRange(gcnew array<Control^>{ payTitle, payMethod, cardPanel, walletPanel, hint });
		payCard->Height = hint->Bottom + 20;

		if (!wide) {
			priceCard->Location = Point(priceCardX, cardTop);
			payCard->Location = Point(payCardX, priceCard->Bottom + 24);
		}

		int footerY = Math::Max(payCard->Bottom, priceCard->Bottom) + 28;
		int footerW = blockMax;
		int footerX = blockX;
		Label^ footHint = gcnew Label();
		footHint->Text = L"By paying, you confirm the passenger details and agree to AeroEase fare rules.";
		footHint->Font = Theme::Small();
		footHint->ForeColor = Theme::Muted();
		footHint->TextAlign = ContentAlignment::TopCenter;
		footHint->SetBounds(footerX, footerY, footerW, 32);
		Button^ pay = Theme::Primary(L"Pay and issue ticket", footerW);
		pay->SetBounds(footerX, footerY + 40, footerW, 48);
		pay->Click += gcnew EventHandler(this, &MainForm::PayClick);
		Theme::Round(pay, 10);

		Button^ back = Theme::Quiet(L"\u2190 Back", 120);
		back->Tag = L"passenger";
		back->Click += gcnew EventHandler(this, &MainForm::BookingBackClick);
		int backY = footerY + 100;
		back->SetBounds(Math::Max(16, (innerW - 120) / 2), backY, 120, 40);

		inner->Controls->AddRange(gcnew array<Control^>{ steps, priceCard, payCard, footHint, pay, back });
		inner->Height = backY + 56;
		MethodChanged(nullptr, nullptr);
		page->Controls->Add(inner);
		Mount(page);
	}

	void MainForm::MethodChanged(Object^, EventArgs^) {
		bool card = payMethod->Text == L"Card";
		if (cardPanel != nullptr) cardPanel->Visible = card;
		if (walletPanel != nullptr) walletPanel->Visible = !card;
	}

	void MainForm::ApplyPromoClick(Object^, EventArgs^) {
		String^ error = nullptr;
		FareQuote^ quote = Database::Quote(draft->Flight->BaseFare, draft->Cabin, promoBox->Text, draft->WantInsurance, error);
		if (quote == nullptr) {
			Theme::Error(error);
			return;
		}
		draft->Promo = promoBox->Text->Trim();
		draft->Fare = quote;
		RefreshFare();
	}

	static String^ Digits(String^ value) {
		System::Text::StringBuilder^ sb = gcnew System::Text::StringBuilder();
		for each (Char ch in value) if (Char::IsDigit(ch)) sb->Append(ch);
		return sb->ToString();
	}

	void MainForm::PayClick(Object^, EventArgs^) {
		try {
			draft->PayMethod = payMethod->Text;
			if (draft->PayMethod == L"Card") {
				String^ number = Digits(cardNumber->Text);
				if (cardName->Text->Trim()->Length < 2) { Theme::Error(L"Enter the name on the card."); return; }
				if (number->Length != 16) { Theme::Error(L"Enter a 16-digit card number."); return; }
				if (cardCvv->Text->Trim()->Length < 3) { Theme::Error(L"Enter the 3-digit security code."); return; }
				array<String^>^ expiry = cardExpiry->Text->Trim()->Split('/');
				int month = 0;
				int year = 0;
				if (expiry->Length != 2 || !Int32::TryParse(expiry[0], month) || !Int32::TryParse(expiry[1], year) || month < 1 || month > 12) {
					Theme::Error(L"Enter the expiry as MM/YY.");
					return;
				}
				int fullYear = year < 100 ? 2000 + year : year;
				DateTime end = DateTime(fullYear, month, 1).AddMonths(1);
				if (end <= DateTime::Today) { Theme::Error(L"That card is expired."); return; }
				if (number->EndsWith(L"0000")) {
					Database::DeclinePayment(session, draft, L"Gateway declined a card ending in 0000.");
					if (Theme::Confirm(L"Payment declined. Retry with another card or method? (No cancels and returns to the seat map.)")) {
						String^ lockError = nullptr;
						if (Database::LockSeat(draft->Flight->FlightId, draft->SeatId, session->CustomerId, lockError)) {
							draft->Held = true;
							ShowPayment();
						}
						else {
							Theme::Error(lockError == nullptr ? L"The seat was taken while retrying." : lockError);
							ShowSeats();
						}
					}
					else {
						Theme::Info(L"Booking cancelled. The seat is available again.");
						ShowSeats();
					}
					return;
				}
				draft->PayHint = number->Substring(12, 4);
			}
			else {
				String^ mobile = Digits(walletNumber->Text);
				if (mobile->Length < 10 || mobile->Length > 13) {
					Theme::Error(L"Enter the mobile number linked to " + draft->PayMethod + L".");
					return;
				}
				draft->PayHint = mobile->Substring(mobile->Length - 4);
			}
			String^ error = nullptr;
			int reservationId = Database::CompleteBooking(session, draft, error);
			if (reservationId == 0) {
				Theme::Error(error);
				ShowSeats();
				return;
			}
			ShowConfirm(reservationId);
		}
		catch (Exception^ ex) {
			try { Database::ReleaseSeat(draft->SeatId, session->CustomerId); draft->Held = false; } catch (Exception^) {}
			Theme::Error(L"The booking was rolled back. " + Database::Friendly(ex));
		}
	}

	void MainForm::ShowConfirm(int reservationId) {
		BookingView^ booking = Database::LoadBooking(reservationId, session->CustomerId);
		if (booking == nullptr) { Theme::Error(L"The ticket was saved, but it could not be opened."); ShowTrips(); return; }
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"CONFIRMED", L"Payment approved");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, L"Payment approved", booking->Pnr, L"PNR issued · e-ticket and receipt ready · confirmation emailed (see EmailLog).", true);
		const int rowGap = 32;
		const int gutter = 40;
		int contentW = Math::Max(320, innerW);
		bool wide = contentW >= 760;
		int colW = wide ? (contentW - gutter) / 2 : contentW;
		int sectionTop = y + 16;
		int rowY = 0;

		Panel^ passCard = MakeConfirmSection(0, sectionTop, colW, L"Passenger", rowY);
		AddConfirmRow(passCard, rowY, colW, L"NAME", booking->Passenger);
		FinishConfirmSection(passCard, rowY);

		int row1Top = sectionTop;
		Panel^ seatCard = MakeConfirmSection(wide ? colW + gutter : 0, wide ? row1Top : passCard->Bottom + rowGap, colW, L"Seat & cabin", rowY);
		AddConfirmRow(seatCard, rowY, colW, L"SEAT", booking->Seat);
		AddConfirmRow(seatCard, rowY, colW, L"CABIN", Database::CabinLabel(booking->Cabin));
		Label^ perksCap = Theme::Caption(L"PERKS");
		perksCap->SetBounds(0, rowY, colW, 20);
		Label^ perksVal = Theme::WrapLabel(booking->CabinPerks, Theme::Small(), Theme::Muted(), colW);
		perksVal->Location = Point(0, rowY + 22);
		seatCard->Controls->Add(perksCap);
		seatCard->Controls->Add(perksVal);
		FinishConfirmSection(seatCard, Math::Max(rowY + 66, perksVal->Bottom));
		int row1Bottom = wide ? Math::Max(passCard->Bottom, seatCard->Bottom) : seatCard->Bottom;

		int row2Top = row1Bottom + rowGap;
		Panel^ flightCard = MakeConfirmSection(0, row2Top, colW, L"Flight", rowY);
		AddConfirmRow(flightCard, rowY, colW, L"FLIGHT", booking->FlightNumber);
		AddConfirmRow(flightCard, rowY, colW, L"ROUTE", booking->OriginCity + L" to " + booking->DestCity);
		AddConfirmRow(flightCard, rowY, colW, L"DEPARTS", Theme::When(booking->Depart));
		FinishConfirmSection(flightCard, rowY);

		Panel^ payCard = MakeConfirmSection(wide ? colW + gutter : 0, wide ? row2Top : flightCard->Bottom + rowGap, colW, L"Payment", rowY);
		AddConfirmRow(payCard, rowY, colW, L"TOTAL PAID", Theme::Peso(booking->Total));
		AddConfirmRow(payCard, rowY, colW, L"METHOD", booking->PaymentMethod);
		if (booking->InsurancePremium > 0) {
			AddConfirmRow(payCard, rowY, colW, L"INSURANCE", booking->InsurancePlan + L"   " + Theme::Peso(booking->InsurancePremium));
		}
		FinishConfirmSection(payCard, rowY);
		int row2Bottom = wide ? Math::Max(flightCard->Bottom, payCard->Bottom) : payCard->Bottom;

		Panel^ docCard = MakeConfirmSection(0, row2Bottom + rowGap, contentW, L"Ticket & receipt", rowY);
		if (wide) {
			int third = (contentW - gutter * 2) / 3;
			int c1 = 0;
			int c2 = third + gutter;
			int c3 = (third + gutter) * 2;
			AddConfirmRowAt(docCard, rowY, c1, third, L"PNR", booking->Pnr);
			AddConfirmRowAt(docCard, rowY, c2, third, L"E-TICKET", booking->Ticket);
			AddConfirmRowAt(docCard, rowY, c3, third, L"RECEIPT", booking->Receipt);
			rowY += 66;
		}
		else {
			AddConfirmRow(docCard, rowY, contentW, L"PNR", booking->Pnr);
			AddConfirmRow(docCard, rowY, contentW, L"E-TICKET", booking->Ticket);
			AddConfirmRow(docCard, rowY, contentW, L"RECEIPT", booking->Receipt);
		}
		FinishConfirmSection(docCard, rowY);

		Button^ ticket = Theme::GoldButton(L"Print e-ticket", 180);
		Button^ receipt = Theme::Primary(L"Print receipt", 180);
		Button^ trips = Theme::Quiet(L"My trips", 140);
		ticket->Tag = reservationId;
		receipt->Tag = reservationId;
		int actionsY = docCard->Bottom + 32;
		CenterButtonRow(inner, actionsY, 42, gcnew array<Button^>{ ticket, receipt, trips }, 16);
		ticket->Click += gcnew EventHandler(this, &MainForm::TripsViewClick);
		receipt->Click += gcnew EventHandler(this, &MainForm::TripsViewClick);
		trips->Click += gcnew EventHandler(this, &MainForm::NavClick);
		trips->Tag = L"trips";
		ticket->Name = L"ticket";
		receipt->Name = L"receipt";
		inner->Controls->AddRange(gcnew array<Control^>{ passCard, seatCard, flightCard, payCard, docCard, ticket, receipt, trips });
		inner->Height = actionsY + 64;
		page->Controls->Add(inner);
		Mount(page);
	}

	int MainForm::SelectedReservation() {
		if (tripsGrid == nullptr || tripsGrid->CurrentRow == nullptr) return 0;
		Object^ value = tripsGrid->CurrentRow->Cells[L"reservation_id"]->Value;
		if (value == nullptr || value == DBNull::Value) return 0;
		return Convert::ToInt32(value);
	}

	void MainForm::ShowTrips() {
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"MY TRIPS", L"Bookings on this account");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, L"My trips", L"Bookings on this account", L"Search by booking code, city, or passenger. Archive keeps the record and returns the seat.", true);
		tripQuery = Theme::Field();
		tripStatus = Theme::Picker();
		int searchW = 280 + 16 + 160 + 16 + 120;
		int searchX = Math::Max(20, (innerW - searchW) / 2);
		tripQuery->SetBounds(searchX, y, 280, 30);
		tripStatus->SetBounds(searchX + 296, y, 160, 30);
		tripStatus->Items->AddRange(gcnew array<Object^>{ L"All", L"Confirmed", L"Checked In", L"Archived" });
		tripStatus->SelectedIndex = 0;
		Button^ refresh = Theme::Primary(L"Search", 120);
		refresh->SetBounds(searchX + 472, y - 4, 120, 38);
		refresh->Click += gcnew EventHandler(this, &MainForm::TripsRefreshClick);
		tripsGrid = gcnew DataGridView();
		tripsGrid->SetBounds(20, y + 48, innerW - 40, 430);
		Theme::StyleGrid(tripsGrid);
		Button^ view = Theme::Quiet(L"View", 100);
		Button^ ticket = Theme::Quiet(L"E-ticket", 120);
		Button^ receipt = Theme::Quiet(L"Receipt", 120);
		Button^ update = Theme::Primary(L"Update passenger", 180);
		Button^ archive = Theme::GoldButton(L"Archive", 120);
		CenterButtonRow(inner, y + 494, 40, gcnew array<Button^>{ view, ticket, receipt, update, archive }, 12);
		view->Name = L"view";
		ticket->Name = L"ticket";
		receipt->Name = L"receipt";
		view->Click += gcnew EventHandler(this, &MainForm::TripsViewClick);
		ticket->Click += gcnew EventHandler(this, &MainForm::TripsViewClick);
		receipt->Click += gcnew EventHandler(this, &MainForm::TripsViewClick);
		update->Click += gcnew EventHandler(this, &MainForm::TripsUpdateClick);
		archive->Click += gcnew EventHandler(this, &MainForm::TripsArchiveClick);
		inner->Controls->AddRange(gcnew array<Control^>{ tripQuery, tripStatus, refresh, tripsGrid, view, ticket, receipt, update, archive });
		inner->Height = y + 560;
		page->Controls->Add(inner);
		Mount(page);
		TripsRefreshClick(nullptr, nullptr);
		SetNav(L"trips");
	}

	int MainForm::SelectedCheckIn() {
		if (checkInGrid == nullptr || checkInGrid->CurrentRow == nullptr) return 0;
		Object^ value = checkInGrid->CurrentRow->Cells[L"reservation_id"]->Value;
		if (value == nullptr || value == DBNull::Value) return 0;
		return Convert::ToInt32(value);
	}

	void MainForm::ShowCheckIn() {
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"CHECK-IN", L"Online check-in");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, L"Check-In", L"Online check-in", L"Open check-in 48 hours before departure. Select a confirmed booking, check in, then print your boarding pass (e-ticket).", true);
		checkInQuery = Theme::Field();
		int findW = 320 + 16 + 150;
		int findX = Math::Max(20, (innerW - findW) / 2);
		checkInQuery->SetBounds(findX, y, 320, 30);
		Button^ refresh = Theme::Primary(L"Find booking", 150);
		refresh->SetBounds(findX + 336, y - 4, 150, 38);
		refresh->Click += gcnew EventHandler(this, &MainForm::CheckInRefreshClick);
		checkInGrid = gcnew DataGridView();
		checkInGrid->SetBounds(20, y + 48, innerW - 40, 430);
		Theme::StyleGrid(checkInGrid);
		Button^ checkIn = Theme::GoldButton(L"Check in", 150);
		Button^ ticket = Theme::Primary(L"Print e-ticket", 160);
		Button^ receipt = Theme::Quiet(L"Print receipt", 140);
		CenterButtonRow(inner, y + 494, 40, gcnew array<Button^>{ checkIn, ticket, receipt }, 16);
		ticket->Name = L"ticket";
		receipt->Name = L"receipt";
		checkIn->Click += gcnew EventHandler(this, &MainForm::CheckInDoClick);
		ticket->Click += gcnew EventHandler(this, &MainForm::CheckInPrintClick);
		receipt->Click += gcnew EventHandler(this, &MainForm::CheckInPrintClick);
		inner->Controls->AddRange(gcnew array<Control^>{ checkInQuery, refresh, checkInGrid, checkIn, ticket, receipt });
		inner->Height = y + 560;
		page->Controls->Add(inner);
		Mount(page);
		CheckInRefreshClick(nullptr, nullptr);
		SetNav(L"checkin");
	}

	void MainForm::CheckInRefreshClick(Object^, EventArgs^) {
		if (checkInGrid == nullptr || session == nullptr) return;
		String^ query = checkInQuery == nullptr ? L"" : checkInQuery->Text;
		checkInGrid->DataSource = Database::MyBookings(session->CustomerId, query, L"Confirmed");
		if (checkInGrid->Columns[L"reservation_id"] != nullptr) checkInGrid->Columns[L"reservation_id"]->Visible = false;
		if (checkInGrid->Columns[L"Departure"] != nullptr) checkInGrid->Columns[L"Departure"]->DefaultCellStyle->Format = L"dd MMM yyyy HH:mm";
		if (checkInGrid->Columns[L"Total"] != nullptr) checkInGrid->Columns[L"Total"]->DefaultCellStyle->Format = L"N2";
	}

	void MainForm::CheckInDoClick(Object^, EventArgs^) {
		int id = SelectedCheckIn();
		if (id == 0) { Theme::Error(L"Select a confirmed booking first."); return; }
		String^ error = nullptr;
		if (!Database::CheckIn(session->CustomerId, id, session->Email, error)) {
			Theme::Error(error);
			return;
		}
		Theme::Info(L"You are checked in. Print your e-ticket before you leave for the airport.");
		CheckInRefreshClick(nullptr, nullptr);
		TripsRefreshClick(nullptr, nullptr);
	}

	void MainForm::CheckInPrintClick(Object^ sender, EventArgs^) {
		Button^ button = dynamic_cast<Button^>(sender);
		int id = SelectedCheckIn();
		if (id == 0) { Theme::Error(L"Select a booking first."); return; }
		BookingView^ booking = Database::LoadBooking(id, session->CustomerId);
		if (booking == nullptr) { Theme::Error(L"That booking could not be opened."); return; }
		String^ name = button == nullptr ? L"" : button->Name;
		if (name == L"ticket") { Reports::Ticket(booking); Database::Audit(session->Email, L"REPORT", L"Ticket", booking->Pnr, L"E-ticket from check-in."); }
		else if (name == L"receipt") { Reports::Receipt(booking); Database::Audit(session->Email, L"REPORT", L"Receipt", booking->Receipt, L"Receipt from check-in."); }
	}

	void MainForm::TripsRefreshClick(Object^, EventArgs^) {
		if (tripsGrid == nullptr) return;
		String^ status = tripStatus == nullptr ? L"All" : tripStatus->Text;
		String^ query = tripQuery == nullptr ? L"" : tripQuery->Text;
		tripsGrid->DataSource = Database::MyBookings(session->CustomerId, query, status);
		if (tripsGrid->Columns[L"reservation_id"] != nullptr) tripsGrid->Columns[L"reservation_id"]->Visible = false;
		if (tripsGrid->Columns[L"Departure"] != nullptr) tripsGrid->Columns[L"Departure"]->DefaultCellStyle->Format = L"dd MMM yyyy HH:mm";
		if (tripsGrid->Columns[L"Total"] != nullptr) tripsGrid->Columns[L"Total"]->DefaultCellStyle->Format = L"N2";
	}

	void MainForm::TripsViewClick(Object^ sender, EventArgs^) {
		Button^ button = dynamic_cast<Button^>(sender);
		int id = 0;
		if (button != nullptr && button->Tag != nullptr && dynamic_cast<String^>(button->Tag) == nullptr)
			id = (int)button->Tag;
		else id = SelectedReservation();
		if (id == 0) { Theme::Error(L"Select a booking first."); return; }
		BookingView^ booking = Database::LoadBooking(id, session->CustomerId);
		if (booking == nullptr) { Theme::Error(L"That booking could not be opened."); return; }
		String^ name = button == nullptr ? L"view" : button->Name;
		if (name == L"ticket") { Reports::Ticket(booking); Database::Audit(session->Email, L"REPORT", L"Ticket", booking->Pnr, L"E-ticket preview."); return; }
		if (name == L"receipt") { Reports::Receipt(booking); Database::Audit(session->Email, L"REPORT", L"Receipt", booking->Receipt, L"Receipt preview."); return; }
		Theme::Info(booking->Pnr + L"\r\n" + booking->Passenger + L"\r\n" + booking->FlightNumber + L"  " + booking->OriginCity + L" to " + booking->DestCity
			+ L"\r\n" + Theme::When(booking->Depart) + L"\r\nSeat " + booking->Seat + L"  " + booking->Cabin
			+ L"\r\n" + booking->Status + L"   " + Theme::Peso(booking->Total));
	}

	void MainForm::TripsUpdateClick(Object^, EventArgs^) {
		int id = SelectedReservation();
		if (id == 0) { Theme::Error(L"Select a booking first."); return; }
		BookingView^ booking = Database::LoadBooking(id, session->CustomerId);
		if (booking == nullptr) return;
		if (!booking->CanEdit) { Theme::Error(L"Only a confirmed booking that has not departed can be updated."); return; }
		PassengerDialog^ dialog = gcnew PassengerDialog(session->CustomerId, booking);
		if (dialog->ShowDialog(this) == ::System::Windows::Forms::DialogResult::OK) {
			Theme::Info(L"Passenger details were saved.");
			TripsRefreshClick(nullptr, nullptr);
		}
		delete dialog;
	}

	void MainForm::TripsArchiveClick(Object^, EventArgs^) {
		int id = SelectedReservation();
		if (id == 0) { Theme::Error(L"Select a booking first."); return; }
		if (!Theme::Confirm(L"Archive this booking? The seat returns to inventory, the ticket is voided, and the receipt is marked void. The record stays in your history.")) return;
		String^ error = nullptr;
		if (!Database::ArchiveBooking(session->CustomerId, id, error)) Theme::Error(error);
		else Theme::Info(L"The booking is archived and the seat is open again.");
		TripsRefreshClick(nullptr, nullptr);
	}

	void MainForm::ShowProfile() {
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"PROFILE", L"Your account");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, session->Email, L"Your profile", L"The password is stored as a salted hash. Leave the new password blank to keep the current one.", true);
		const int pad = 24;
		const int gutter = 28;
		int contentW = Math::Max(320, innerW - pad * 2);
		int contentX = pad;
		bool threeCol = contentW >= 720;
		bool twoCol = !threeCol && contentW >= 480;
		profileName = Theme::Field();
		profilePhone = Theme::Field();
		profilePassword = Theme::Field();
		profilePassword->UseSystemPasswordChar = true;
		profileName->Text = session->FullName;
		profilePhone->Text = session->Phone;
		profileName->MaxLength = 120;
		profilePhone->MaxLength = 20;
		profilePassword->MaxLength = 64;
		Label^ nameLabel = Theme::Caption(L"FULL NAME");
		Label^ phoneLabel = Theme::Caption(L"MOBILE");
		Label^ passLabel = Theme::Caption(L"NEW PASSWORD");
		int fieldTop = y + 8;
		int fieldH = 34;
		int rowStep = 88;
		int nameX = contentX;
		int phoneX = contentX;
		int passX = contentX;
		int nameW = contentW;
		int phoneW = contentW;
		int passW = contentW;
		int phoneTop = fieldTop;
		int passTop = fieldTop;
		if (threeCol) {
			int colW = (contentW - gutter * 2) / 3;
			nameW = phoneW = passW = colW;
			phoneX = contentX + colW + gutter;
			passX = contentX + (colW + gutter) * 2;
			phoneTop = fieldTop;
			passTop = fieldTop;
		}
		else if (twoCol) {
			int colW = (contentW - gutter) / 2;
			nameW = phoneW = colW;
			phoneX = contentX + colW + gutter;
			passW = contentW;
			phoneTop = fieldTop;
			passTop = fieldTop + rowStep;
		}
		else {
			phoneTop = fieldTop + rowStep;
			passTop = fieldTop + rowStep * 2;
		}
		nameLabel->SetBounds(nameX, fieldTop, nameW, 18);
		profileName->SetBounds(nameX, fieldTop + 20, nameW, fieldH);
		phoneLabel->SetBounds(phoneX, phoneTop, phoneW, 18);
		profilePhone->SetBounds(phoneX, phoneTop + 20, phoneW, fieldH);
		passLabel->SetBounds(passX, passTop, passW, 18);
		profilePassword->SetBounds(passX, passTop + 20, passW, fieldH);
		int formBottom = threeCol ? fieldTop + 20 + fieldH : (twoCol ? passTop + 20 + fieldH : passTop + 20 + fieldH);
		Button^ save = Theme::GoldButton(L"Save profile", 200);
		save->SetBounds(contentX, formBottom + 28, 200, 42);
		save->Click += gcnew EventHandler(this, &MainForm::ProfileSaveClick);
		Label^ activity = Theme::Caption(L"RECENT ACTIVITY");
		int auditY = formBottom + 96;
		int gridH = Math::Min(520, Math::Max(360, innerW / 2));
		activity->SetBounds(contentX, auditY - 24, contentW, 20);
		DataGridView^ audit = gcnew DataGridView();
		audit->SetBounds(contentX, auditY, contentW, gridH);
		Theme::StyleGrid(audit);
		audit->DataSource = Database::RecentAudit(session->Email);
		if (audit->Columns[L"WhenDone"] != nullptr) {
			audit->Columns[L"WhenDone"]->DefaultCellStyle->Format = L"dd MMM yyyy HH:mm";
			audit->Columns[L"WhenDone"]->FillWeight = 110;
		}
		if (audit->Columns[L"Action"] != nullptr) audit->Columns[L"Action"]->FillWeight = 70;
		if (audit->Columns[L"Record"] != nullptr) audit->Columns[L"Record"]->FillWeight = 90;
		if (audit->Columns[L"Details"] != nullptr) audit->Columns[L"Details"]->FillWeight = 220;
		inner->Controls->AddRange(gcnew array<Control^>{ nameLabel, profileName, phoneLabel, profilePhone, passLabel, profilePassword, save, activity, audit });
		inner->Height = auditY + gridH + 48;
		page->Controls->Add(inner);
		Mount(page);
		SetNav(L"profile");
	}

	void MainForm::ProfileSaveClick(Object^, EventArgs^) {
		if (!String::IsNullOrWhiteSpace(profilePassword->Text) && profilePassword->Text->Length < 8) {
			Theme::Error(L"A new password needs at least 8 characters.");
			return;
		}
		String^ error = nullptr;
		if (!Database::UpdateProfile(session, profileName->Text, profilePhone->Text, profilePassword->Text, error)) {
			Theme::Error(error);
			return;
		}
		profilePassword->Text = L"";
		Theme::Info(L"Your profile is saved.");
	}

	void MainForm::ShowReports() {
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"REPORTS", L"Tickets, receipts, and registers");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, L"Printable reports", L"E-ticket, receipt, register, inventory", L"E-ticket and receipt open as PDF (print or save). Register and inventory open print preview — use Microsoft Print to PDF to save a file.", true);
		reportPnr = Theme::Picker();
		reportDay = Theme::DateField();
		reportDay->MinDate = DateTime::Today;
		reportDay->MaxDate = DateTime::Today.AddDays(8);
		reportDay->Value = prefDay;
		DataTable^ mine = Database::MyBookings(session->CustomerId, L"", L"All");
		reportPnr->Items->Clear();
		for each (DataRow^ row in mine->Rows) {
			reportPnr->Items->Add(Convert::ToString(row[L"reservation_id"]) + L"|" + Convert::ToString(row[L"PNR"]) + L"  " + Convert::ToString(row[L"Route"]));
		}
		if (reportPnr->Items->Count > 0) reportPnr->SelectedIndex = 0;
		int pickerW = 360 + 20 + 180;
		int pickerX = Math::Max(24, (innerW - pickerW) / 2);
		reportPnr->SetBounds(pickerX, y + 24, 360, 32);
		reportDay->SetBounds(pickerX + 380, y + 24, 180, 32);
		Label^ pnrLabel = Theme::Caption(L"BOOKING");
		Label^ dayLabel = Theme::Caption(L"INVENTORY DATE");
		pnrLabel->TextAlign = ContentAlignment::MiddleCenter;
		dayLabel->TextAlign = ContentAlignment::MiddleCenter;
		pnrLabel->SetBounds(pickerX, y, 360, 18);
		dayLabel->SetBounds(pickerX + 380, y, 180, 18);
		Button^ ticket = Theme::GoldButton(L"E-ticket", 160);
		Button^ receipt = Theme::Primary(L"Official receipt", 180);
		Button^ reg = Theme::Quiet(L"Reservation register", 200);
		Button^ inventory = Theme::Quiet(L"Flight inventory", 180);
		ticket->Name = L"ticket";
		receipt->Name = L"receipt";
		reg->Name = L"register";
		inventory->Name = L"inventory";
		CenterButtonRow(inner, y + 80, 42, gcnew array<Button^>{ ticket, receipt, reg, inventory }, 16);
		ticket->Click += gcnew EventHandler(this, &MainForm::ReportClick);
		receipt->Click += gcnew EventHandler(this, &MainForm::ReportClick);
		reg->Click += gcnew EventHandler(this, &MainForm::ReportClick);
		inventory->Click += gcnew EventHandler(this, &MainForm::ReportClick);
		inner->Controls->AddRange(gcnew array<Control^>{ pnrLabel, dayLabel, reportPnr, reportDay, ticket, receipt, reg, inventory });
		inner->Height = y + 160;
		page->Controls->Add(inner);
		Mount(page);
		SetNav(L"reports");
	}

	void MainForm::ReportClick(Object^ sender, EventArgs^) {
		Button^ button = (Button^)sender;
		try {
			if (button->Name == L"inventory") {
				DataTable^ rows = Database::Inventory(reportDay->Value.Date);
				Reports::Inventory(reportDay->Value.Date, rows);
				Database::Audit(session->Email, L"REPORT", L"Inventory", reportDay->Value.ToShortDateString(), L"Inventory preview.");
				return;
			}
			if (button->Name == L"register") {
				DataTable^ rows = Database::MyBookings(session->CustomerId, L"", L"All");
				if (rows->Columns[L"reservation_id"] != nullptr) rows->Columns->Remove(L"reservation_id");
				Reports::ReservationRegister(session, rows, L"All bookings for " + session->Email);
				Database::Audit(session->Email, L"REPORT", L"Register", session->Email, L"Register preview.");
				return;
			}
			if (reportPnr->SelectedItem == nullptr) { Theme::Error(L"Choose a booking first."); return; }
			String^ raw = reportPnr->SelectedItem->ToString();
			int id = Int32::Parse(raw->Substring(0, raw->IndexOf(L"|")));
			BookingView^ booking = Database::LoadBooking(id, session->CustomerId);
			if (booking == nullptr) { Theme::Error(L"That booking could not be opened."); return; }
			if (button->Name == L"ticket") Reports::Ticket(booking);
			else Reports::Receipt(booking);
			Database::Audit(session->Email, L"REPORT", button->Name, booking->Pnr, L"Preview opened.");
		}
		catch (Exception^ ex) {
			Theme::Error(Database::Friendly(ex));
		}
	}

	void MainForm::ShowData() {
		Panel^ page = Canvas();
		int top = PlaceBanner(page, L"BACKUP", L"Database backup and restore");
		int innerW = 0;
		Panel^ inner = OpenPageContent(page, innerW);
		int y = AddHeading(inner, 16, L"Database", L"Backup and restore", L"Bookings are stored in MariaDB as aeroease_passenger. Backup writes a .sql file. Restore accepts only a script that contains this database.", true);
		Button^ backup = Theme::GoldButton(L"Back up database", 220);
		Button^ restore = Theme::Primary(L"Restore database", 220);
		backup->Click += gcnew EventHandler(this, &MainForm::BackupClick);
		restore->Click += gcnew EventHandler(this, &MainForm::RestoreClick);
		CenterButtonRow(inner, y, 44, gcnew array<Button^>{ backup, restore }, 20);
		dataStatus = gcnew Label();
		dataStatus->ForeColor = Theme::Ink();
		dataStatus->Font = Theme::PageLead();
		dataStatus->TextAlign = ContentAlignment::TopCenter;
		dataStatus->SetBounds(24, y + 64, innerW - 48, 60);
		try { dataStatus->Text = Database::StatusLine(); }
		catch (Exception^) { dataStatus->Text = L"MariaDB is not answering yet. Start MySQL in XAMPP."; }
		inner->Controls->AddRange(gcnew array<Control^>{ backup, restore, dataStatus });
		inner->Height = y + 150;
		page->Controls->Add(inner);
		Mount(page);
		SetNav(L"data");
	}

	void MainForm::BackupClick(Object^, EventArgs^) {
		SaveFileDialog^ dialog = gcnew SaveFileDialog();
		dialog->Filter = L"SQL script (*.sql)|*.sql";
		dialog->FileName = L"aeroease_passenger-" + DateTime::Now.ToString(L"yyyyMMdd-HHmm") + L".sql";
		if (dialog->ShowDialog(this) != ::System::Windows::Forms::DialogResult::OK) return;
		String^ error = nullptr;
		if (!Database::Backup(dialog->FileName, error)) {
			dataStatus->Text = error;
			Theme::Error(error);
			return;
		}
		dataStatus->Text = L"Backup saved. " + dialog->FileName;
		Theme::Info(L"The backup file is ready.");
	}

	void MainForm::RestoreClick(Object^, EventArgs^) {
		if (!Theme::Confirm(L"Restore replaces the aeroease_passenger database with this SQL file. Continue?")) return;
		OpenFileDialog^ dialog = gcnew OpenFileDialog();
		dialog->Filter = L"SQL script (*.sql)|*.sql";
		if (dialog->ShowDialog(this) != ::System::Windows::Forms::DialogResult::OK) return;
		String^ error = nullptr;
		if (!Database::Restore(dialog->FileName, session->Email, error)) {
			if (dataStatus != nullptr) dataStatus->Text = error;
			Theme::Error(error);
			return;
		}
		Theme::Info(L"The database was restored. Sign in again so your session matches the restored records.");
		LoggedOut = true;
		Close();
	}
}
