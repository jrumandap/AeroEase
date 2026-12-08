#pragma once
#include "Assemblies.h"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Drawing;
	using namespace System::Drawing::Drawing2D;
	using namespace System::Drawing::Imaging;
	using namespace System::Drawing::Text;
	using namespace System::Windows::Forms;
	using namespace System::IO;
	using namespace System::Collections::Generic;

	ref class Theme abstract sealed {
	public:
		static Color Navy() { return Color::FromArgb(0, 151, 167); }
		static Color NavyDeep() { return Color::FromArgb(0, 105, 120); }
		static Color Gold() { return Color::FromArgb(201, 169, 110); }
		static Color GoldDeep() { return Color::FromArgb(176, 142, 86); }
		static Color Sand() { return Color::FromArgb(212, 193, 156); }
		static Color GoldSoft() { return Color::FromArgb(232, 248, 250); }
		static Color PanelTint() { return Color::FromArgb(244, 250, 252); }
		static Color Ivory() { return Color::White; }
		static Color Ink() { return Color::FromArgb(14, 62, 72); }
		static Color Muted() { return Color::FromArgb(70, 120, 130); }
		static Color Line() { return Color::FromArgb(186, 224, 230); }
		static Color Danger() { return Color::FromArgb(158, 52, 52); }
		static Color Good() { return Color::FromArgb(18, 112, 78); }

		static Font^ Hero() { return FontOf(L"hero", 34, FontStyle::Bold); }
		static Font^ Display() { return FontOf(L"display", 28, FontStyle::Bold); }
		static Font^ Title() { return FontOf(L"title", 22, FontStyle::Bold); }
		static Font^ Section() { return FontOf(L"section", 15, FontStyle::Bold); }
		static Font^ Body() { return FontOf(L"body", 10, FontStyle::Regular); }
		static Font^ PageBody() { return FontOf(L"pageBody", 13, FontStyle::Regular); }
		static Font^ PageLead() { return FontOf(L"pageLead", 15, FontStyle::Regular); }
		static Font^ PageTitle() { return FontOf(L"pageTitle", 28, FontStyle::Bold); }
		static Font^ PageLabel() { return FontOf(L"pageLabel", 13, FontStyle::Bold); }
		static Font^ Small() { return FontOf(L"small", 8.5f, FontStyle::Regular); }
		static Font^ ButtonFont() { return FontOf(L"button", 11, FontStyle::Bold); }
		static Font^ Fare() { return FontOf(L"fare", 16, FontStyle::Bold); }

		static String^ Peso(Decimal amount) {
			return L"PHP " + amount.ToString(L"N2");
		}

		static String^ When(DateTime value) {
			return value.ToString(L"ddd, dd MMM yyyy  HH:mm");
		}

		static String^ Clock(DateTime value) {
			return value.ToString(L"HH:mm");
		}

		static String^ Duration(DateTime depart, DateTime arrive) {
			int mins = (int)(arrive - depart).TotalMinutes;
			if (mins < 0) mins = 0;
			return (mins / 60).ToString() + L"h " + (mins % 60).ToString(L"00") + L"m";
		}

		static String^ AssetPath(String^ file) {
			array<String^>^ roots = gcnew array<String^>{
				Path::Combine(Application::StartupPath, L"image"),
				Path::GetFullPath(Path::Combine(Application::StartupPath, L"..", L"image")),
				Path::GetFullPath(Path::Combine(Application::StartupPath, L"..", L"..", L"image")),
				Path::GetFullPath(Path::Combine(Application::StartupPath, L"..", L"..", L"..", L"image"))
			};
			for each (String^ root in roots) {
				String^ candidate = Path::Combine(root, file);
				if (File::Exists(candidate)) return candidate;
			}
			return Path::Combine(Application::StartupPath, L"image", file);
		}

		static Image^ LoadImage(String^ file) {
			if (cache == nullptr) cache = gcnew Dictionary<String^, Image^>();
			if (String::IsNullOrWhiteSpace(file)) return nullptr;
			if (cache->ContainsKey(file)) return cache[file];
			String^ path = AssetPath(file);
			if (!File::Exists(path)) {
				cache[file] = nullptr;
				return nullptr;
			}
			Image^ raw = nullptr;
			try {
				array<Byte>^ bytes = File::ReadAllBytes(path);
				MemoryStream^ ms = gcnew MemoryStream(bytes);
				raw = Image::FromStream(ms);
				ms->Close();
			}
			catch (Exception^) {
				cache[file] = nullptr;
				return nullptr;
			}
			if (raw == nullptr) {
				cache[file] = nullptr;
				return nullptr;
			}
			int w = raw->Width;
			int h = raw->Height;
			bool bannerAsset = file->Equals(BannerFile(), StringComparison::OrdinalIgnoreCase);
			int maxEdge = bannerAsset ? 4096 : 1400;
			if (!bannerAsset || w > maxEdge) {
				if (w > maxEdge && w > 0) {
					h = Math::Max(1, h * maxEdge / w);
					w = maxEdge;
				}
				Bitmap^ frame = gcnew Bitmap(Math::Max(1, w), Math::Max(1, h));
				Graphics^ g = Graphics::FromImage(frame);
				ConfigureGraphics(g);
				g->DrawImage(raw, Rectangle(0, 0, frame->Width, frame->Height));
				delete g;
				delete raw;
				cache[file] = frame;
				return frame;
			}
			Bitmap^ native = gcnew Bitmap(raw);
			delete raw;
			cache[file] = native;
			return native;
		}

		static void ConfigureGraphics(Graphics^ g) {
			if (g == nullptr) return;
			g->InterpolationMode = InterpolationMode::HighQualityBicubic;
			g->CompositingQuality = CompositingQuality::HighQuality;
			g->SmoothingMode = SmoothingMode::HighQuality;
			g->PixelOffsetMode = PixelOffsetMode::HighQuality;
		}

		static void DrawCover(Graphics^ g, Image^ image, Rectangle dest) {
			if (image == nullptr || dest.Width <= 0 || dest.Height <= 0) {
				SolidBrush^ fill = gcnew SolidBrush(Navy());
				g->FillRectangle(fill, dest);
				delete fill;
				return;
			}
			float imageRatio = (float)image->Width / (float)image->Height;
			float boxRatio = (float)dest.Width / (float)dest.Height;
			Rectangle src;
			if (imageRatio > boxRatio) {
				int w = (int)(image->Height * boxRatio);
				src = Rectangle((image->Width - w) / 2, 0, Math::Max(1, w), image->Height);
			}
			else {
				int h = (int)(image->Width / boxRatio);
				src = Rectangle(0, (image->Height - h) / 2, image->Width, Math::Max(1, h));
			}
			ConfigureGraphics(g);
			g->DrawImage(image, dest, src, GraphicsUnit::Pixel);
		}

		static Bitmap^ BakeBannerFrame(Image^ image, Rectangle dest, bool pageStyle) {
			if (dest.Width <= 0 || dest.Height <= 0) return nullptr;
			Bitmap^ frame = gcnew Bitmap(dest.Width, dest.Height, PixelFormat::Format32bppPArgb);
			Graphics^ g = Graphics::FromImage(frame);
			ConfigureGraphics(g);
			if (pageStyle)
				DrawPageBanner(g, image, Rectangle(0, 0, dest.Width, dest.Height));
			else
				DrawBanner(g, image, Rectangle(0, 0, dest.Width, dest.Height));
			delete g;
			return frame;
		}

		static Color BannerSkyFill() { return Color::FromArgb(255, 132, 196, 232); }

		// Scale entire photo inside the banner so nothing is cropped (letterbox with sky tone).
		static void DrawBannerContain(Graphics^ g, Image^ image, Rectangle dest) {
			if (dest.Width <= 0 || dest.Height <= 0) return;
			SolidBrush^ sky = gcnew SolidBrush(BannerSkyFill());
			g->FillRectangle(sky, dest);
			delete sky;
			if (image == nullptr) return;
			float imageRatio = (float)image->Width / (float)Math::Max(1, image->Height);
			float boxRatio = (float)dest.Width / (float)Math::Max(1, dest.Height);
			int drawW, drawH;
			if (imageRatio > boxRatio) {
				drawW = dest.Width;
				drawH = Math::Max(1, (int)(dest.Width / imageRatio));
			}
			else {
				drawH = dest.Height;
				drawW = Math::Max(1, (int)(dest.Height * imageRatio));
			}
			int x = dest.X;
			int y = dest.Y + (dest.Height - drawH) / 2;
			ConfigureGraphics(g);
			g->DrawImage(image, Rectangle(x, y, drawW, drawH));
			if (drawW < dest.Width) {
				SolidBrush^ sky = gcnew SolidBrush(BannerSkyFill());
				g->FillRectangle(sky, dest.X + drawW, dest.Y, dest.Width - drawW, dest.Height);
				delete sky;
			}
		}

		// Fill banner: whole aircraft visible, photo anchored left under headline copy.
		static void DrawBannerFit(Graphics^ g, Image^ image, Rectangle dest) {
			DrawBannerContain(g, image, dest);
		}

		// Cover-fit crop with optional zoom toward a focal point (0–1 on the full image).
		static String^ BannerFile() { return L"aeroease-banner.jpg"; }
		static String^ LogoFile() { return L"aeroease-logo.png"; }
		static Font^ Tagline() { return FontOf(L"tagline", 12, FontStyle::Bold); }

		static Image^ LoadLogoMark() {
			if (logoMark != nullptr) return logoMark;
			array<String^>^ files = gcnew array<String^>{ L"aeroease-logo.png", L"aeroease-logo.jpg" };
			Bitmap^ src = nullptr;
			bool fromPng = false;
			for each (String^ file in files) {
				String^ path = AssetPath(file);
				if (!File::Exists(path)) continue;
				try {
					array<Byte>^ bytes = File::ReadAllBytes(path);
					MemoryStream^ ms = gcnew MemoryStream(bytes);
					src = dynamic_cast<Bitmap^>(Image::FromStream(ms));
					ms->Close();
					if (src != nullptr) {
						fromPng = file->EndsWith(L".png", StringComparison::OrdinalIgnoreCase);
						break;
					}
				}
				catch (Exception^) {
				}
			}
			if (src == nullptr) return nullptr;
			int w = src->Width;
			int h = src->Height;
			Bitmap^ dst = gcnew Bitmap(w, h, PixelFormat::Format32bppArgb);
			for (int y = 0; y < h; y++) {
				for (int x = 0; x < w; x++) {
					Color c = src->GetPixel(x, y);
					if (fromPng && c.A < 16) {
						dst->SetPixel(x, y, Color::FromArgb(0, 0, 0, 0));
						continue;
					}
					if (fromPng && c.A < 255) {
						dst->SetPixel(x, y, c);
						continue;
					}
					if (LogoBackdrop(c))
						dst->SetPixel(x, y, Color::FromArgb(0, 0, 0, 0));
					else
						dst->SetPixel(x, y, Color::FromArgb(255, c.R, c.G, c.B));
				}
			}
			delete src;
			logoMark = dst;
			return logoMark;
		}

		static void DrawBanner(Graphics^ g, Image^ image, Rectangle dest) {
			DrawCover(g, image, dest);
		}

		// Book / inner pages: full-bleed cover (aircraft visible) + left shade for title text only.
		static void DrawPageBanner(Graphics^ g, Image^ image, Rectangle dest) {
			if (dest.Width <= 0 || dest.Height <= 0) return;
			DrawCover(g, image, dest);
			using namespace System::Drawing::Drawing2D;
			int shadeW = Math::Min(dest.Width * 56 / 100, 680);
			Rectangle leftShade(dest.Left, dest.Top, shadeW, dest.Height);
			LinearGradientBrush^ brush = gcnew LinearGradientBrush(
				leftShade, Color::FromArgb(88, 0, 66, 80), Color::FromArgb(0, 0, 66, 80), LinearGradientMode::Horizontal);
			g->FillRectangle(brush, leftShade);
			delete brush;
			SolidBrush^ goldLine = gcnew SolidBrush(Color::FromArgb(160, 201, 169, 110));
			g->FillRectangle(goldLine, dest.X, dest.Bottom - 3, dest.Width, 3);
			delete goldLine;
		}

		static void DrawCoverFocus(Graphics^ g, Image^ image, Rectangle dest, float zoom, float focusX, float focusY) {
			if (image == nullptr || dest.Width <= 0 || dest.Height <= 0) {
				DrawCover(g, image, dest);
				return;
			}
			if (zoom < 0.82f) zoom = 0.82f;
			if (focusX < 0.0f) focusX = 0.0f;
			if (focusX > 1.0f) focusX = 1.0f;
			if (focusY < 0.0f) focusY = 0.0f;
			if (focusY > 1.0f) focusY = 1.0f;
			float imageRatio = (float)image->Width / (float)image->Height;
			float boxRatio = (float)dest.Width / (float)dest.Height;
			Rectangle cover;
			if (imageRatio > boxRatio) {
				int w = (int)(image->Height * boxRatio);
				cover = Rectangle((image->Width - w) / 2, 0, Math::Max(1, w), image->Height);
			}
			else {
				int h = (int)(image->Width / boxRatio);
				cover = Rectangle(0, (image->Height - h) / 2, image->Width, Math::Max(1, h));
			}
			int cropW = Math::Max(1, (int)(cover.Width / zoom));
			int cropH = Math::Max(1, (int)(cover.Height / zoom));
			int fx = (int)(image->Width * focusX);
			int fy = (int)(image->Height * focusY);
			int x = fx - cropW / 2;
			int y = fy - cropH / 2;
			if (x < 0) x = 0;
			if (y < 0) y = 0;
			if (x + cropW > image->Width) x = image->Width - cropW;
			if (y + cropH > image->Height) y = image->Height - cropH;
			Rectangle src(x, y, cropW, cropH);
			ConfigureGraphics(g);
			g->DrawImage(image, dest, src, GraphicsUnit::Pixel);
		}

		static Button^ Primary(String^ text, int width) {
			return MakeButton(text, width, Navy(), Color::White, false);
		}

		static Button^ GoldButton(String^ text, int width) {
			return MakeButton(text, width, Gold(), NavyDeep(), false);
		}

		static int ButtonTextWidth(String^ text, Font^ font) {
			if (text == nullptr || text->Length == 0) return 0;
			return TextRenderer::MeasureText(text, font,
				System::Drawing::Size(0, 0),
				TextFormatFlags::NoPadding | TextFormatFlags::SingleLine).Width;
		}

		static void EnsureButtonFitsText(Button^ button, int horizontalPad, int cornerRadius) {
			if (button == nullptr) return;
			int textW = ButtonTextWidth(button->Text, button->Font);
			int minW = textW + horizontalPad + Math::Max(0, cornerRadius) * 2;
			if (button->Width < minW) button->Width = minW;
		}

		static void Round(Control^ control, int radius) {
			Button^ button = dynamic_cast<Button^>(control);
			if (button != nullptr)
				EnsureButtonFitsText(button, 32, radius);
			int w = control->Width;
			int h = control->Height;
			if (w < 4 || h < 4) return;
			int d = Math::Min(radius * 2, Math::Min(w, h) - 1);
			GraphicsPath^ path = gcnew GraphicsPath();
			path->AddArc(0, 0, d, d, 180, 90);
			path->AddArc(w - d - 1, 0, d, d, 270, 90);
			path->AddArc(w - d - 1, h - d - 1, d, d, 0, 90);
			path->AddArc(0, h - d - 1, d, d, 90, 90);
			path->CloseFigure();
			control->Region = gcnew Region(path);
		}

		static Button^ Quiet(String^ text, int width) {
			return MakeButton(text, width, Color::White, Navy(), true);
		}

		static TextBox^ Field() {
			TextBox^ box = gcnew TextBox();
			box->BorderStyle = BorderStyle::FixedSingle;
			box->Font = Body();
			box->BackColor = Color::White;
			box->ForeColor = Ink();
			return box;
		}

		static ComboBox^ Picker() {
			ComboBox^ box = gcnew ComboBox();
			box->DropDownStyle = ComboBoxStyle::DropDownList;
			box->FlatStyle = FlatStyle::Flat;
			box->Font = Body();
			box->BackColor = Color::White;
			box->ForeColor = Ink();
			return box;
		}

		static DateTimePicker^ DateField() {
			DateTimePicker^ box = gcnew DateTimePicker();
			box->Format = DateTimePickerFormat::Custom;
			box->CustomFormat = L"dd MMM yyyy";
			box->Font = Body();
			return box;
		}

		static Label^ Caption(String^ text) {
			Label^ label = gcnew Label();
			label->Text = text;
			label->Font = Small();
			label->ForeColor = Muted();
			label->AutoSize = true;
			return label;
		}

		// Fixed-height headings — avoids vertical clip / sliced glyphs (Title 22pt, Section 15pt).
		static void StyleFormTitle(Label^ label) {
			label->AutoSize = false;
			label->TextAlign = ContentAlignment::MiddleLeft;
			label->UseMnemonic = false;
		}

		static void StyleFormHeading(Label^ label) {
			StyleFormTitle(label);
		}

		static void PinCaption(Label^ label) {
			label->AutoSize = false;
			label->TextAlign = ContentAlignment::MiddleLeft;
		}

		static Label^ WrapLabel(String^ text, Font^ font, Color color, int maxWidth) {
			Label^ label = gcnew Label();
			label->Text = text;
			label->Font = font;
			label->ForeColor = color;
			label->MaximumSize = System::Drawing::Size(maxWidth, 0);
			label->AutoSize = true;
			label->UseMnemonic = false;
			return label;
		}

		static StringFormat^ WordWrap() {
			StringFormat^ format = gcnew StringFormat();
			format->Trimming = StringTrimming::Word;
			return format;
		}

		static void StyleGrid(DataGridView^ grid) {
			grid->ReadOnly = true;
			grid->AllowUserToAddRows = false;
			grid->AllowUserToDeleteRows = false;
			grid->AllowUserToResizeRows = false;
			grid->RowHeadersVisible = false;
			grid->SelectionMode = DataGridViewSelectionMode::FullRowSelect;
			grid->MultiSelect = false;
			grid->BorderStyle = BorderStyle::None;
			grid->BackgroundColor = Color::White;
			grid->GridColor = Line();
			grid->EnableHeadersVisualStyles = false;
			grid->ColumnHeadersHeight = 44;
			grid->ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode::DisableResizing;
			grid->ColumnHeadersDefaultCellStyle->BackColor = Navy();
			grid->ColumnHeadersDefaultCellStyle->ForeColor = Color::White;
			grid->ColumnHeadersDefaultCellStyle->Font = ButtonFont();
			grid->ColumnHeadersDefaultCellStyle->SelectionBackColor = Navy();
			grid->DefaultCellStyle->Font = PageBody();
			grid->DefaultCellStyle->ForeColor = Ink();
			grid->DefaultCellStyle->SelectionBackColor = GoldSoft();
			grid->DefaultCellStyle->SelectionForeColor = Navy();
			grid->DefaultCellStyle->Padding = System::Windows::Forms::Padding(4, 0, 4, 0);
			grid->AlternatingRowsDefaultCellStyle->BackColor = Color::FromArgb(236, 248, 250);
			grid->RowTemplate->Height = 40;
			grid->AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode::Fill;
			grid->CellBorderStyle = DataGridViewCellBorderStyle::SingleHorizontal;
		}

		static void Info(String^ text) { Talk(text, L"AeroEase", false, false); }
		static void Error(String^ text) { Talk(text, L"Please check this", true, false); }
		static bool Confirm(String^ text) { return Talk(text, L"Please confirm", false, true); }

		// Held-seat prompt: false = continue booking (stay), true = go back to Home.
		static bool ConfirmLeaveBookingHome() {
			Form^ dialog = gcnew Form();
			dialog->Text = L"AeroEase";
			dialog->FormBorderStyle = FormBorderStyle::FixedDialog;
			dialog->StartPosition = FormStartPosition::CenterScreen;
			dialog->MaximizeBox = false;
			dialog->MinimizeBox = false;
			dialog->ShowInTaskbar = false;
			dialog->BackColor = Color::White;
			dialog->Font = Body();
			dialog->ClientSize = System::Drawing::Size(460, 230);

			Label^ heading = gcnew Label();
			heading->Text = L"Please confirm";
			heading->Font = Section();
			heading->ForeColor = Navy();
			StyleFormHeading(heading);
			heading->SetBounds(28, 22, 404, 32);

			Label^ body = gcnew Label();
			body->Text = L"You are holding a seat. Go back to Home, or continue this booking?";
			body->Font = Body();
			body->ForeColor = Ink();
			body->SetBounds(28, 58, 404, 96);

			Button^ cont = GoldButton(L"Yes, continue", 140);
			cont->SetBounds(148, 170, 140, 40);
			cont->DialogResult = System::Windows::Forms::DialogResult::Cancel;

			Button^ home = Quiet(L"Go back", 120);
			home->SetBounds(296, 170, 120, 40);
			home->DialogResult = System::Windows::Forms::DialogResult::OK;

			dialog->Controls->AddRange(gcnew array<Control^>{ heading, body, cont, home });
			dialog->AcceptButton = cont;
			dialog->CancelButton = cont;

			System::Windows::Forms::DialogResult result = dialog->ShowDialog();
			delete dialog;
			return result == System::Windows::Forms::DialogResult::OK;
		}

	private:
		static Dictionary<String^, Image^>^ cache;
		static Dictionary<String^, Font^>^ fonts;
		static Image^ logoMark = nullptr;

		static bool LogoBackdrop(Color c) {
			int r = c.R;
			int g = c.G;
			int b = c.B;
			if (r < 72 && g < 72 && b < 72) return false;
			if (r >= 238 && g >= 236 && b >= 228) return true;
			if (r >= 210 && g >= 200 && b >= 175 && Math::Abs(r - g) < 28) return true;
			return false;
		}

		static Font^ FontOf(String^ key, float size, FontStyle style) {
			if (fonts == nullptr) fonts = gcnew Dictionary<String^, Font^>();
			if (!fonts->ContainsKey(key))
				fonts[key] = gcnew Font(L"Segoe UI", size, style);
			return fonts[key];
		}

		static Button^ MakeButton(String^ text, int width, Color back, Color fore, bool border) {
			Button^ button = gcnew Button();
			button->Text = text;
			int minW = ButtonTextWidth(text, ButtonFont()) + 28;
			button->Size = System::Drawing::Size(Math::Max(width, minW), 40);
			button->TextAlign = ContentAlignment::MiddleCenter;
			button->FlatStyle = FlatStyle::Flat;
			button->FlatAppearance->BorderSize = border ? 1 : 0;
			button->FlatAppearance->BorderColor = Line();
			button->BackColor = back;
			button->ForeColor = fore;
			button->Font = ButtonFont();
			button->Cursor = Cursors::Hand;
			button->FlatAppearance->MouseOverBackColor = border ? GoldSoft() : Color::FromArgb(
				Math::Min(255, back.R + 16),
				Math::Min(255, back.G + 16),
				Math::Min(255, back.B + 16));
			return button;
		}

		static bool Talk(String^ text, String^ title, bool warn, bool ask) {
			Form^ dialog = gcnew Form();
			dialog->Text = L"AeroEase";
			dialog->FormBorderStyle = FormBorderStyle::FixedDialog;
			dialog->StartPosition = FormStartPosition::CenterScreen;
			dialog->MaximizeBox = false;
			dialog->MinimizeBox = false;
			dialog->ShowInTaskbar = false;
			dialog->BackColor = Color::White;
			dialog->Font = Body();
			dialog->ClientSize = System::Drawing::Size(460, 230);

			Label^ heading = gcnew Label();
			heading->Text = title;
			heading->Font = Section();
			heading->ForeColor = warn ? Danger() : Navy();
			StyleFormHeading(heading);
			heading->SetBounds(28, 22, 404, 32);

			Label^ body = gcnew Label();
			body->Text = text;
			body->Font = Body();
			body->ForeColor = Ink();
			body->SetBounds(28, 58, 404, 96);

			Button^ ok = GoldButton(ask ? L"Yes, continue" : L"OK", 140);
			ok->SetBounds(ask ? 168 : 292, 170, 140, 40);
			ok->DialogResult = ask ? DialogResult::OK : DialogResult::OK;

			dialog->Controls->Add(heading);
			dialog->Controls->Add(body);
			dialog->Controls->Add(ok);
			dialog->AcceptButton = ok;

			if (ask) {
				Button^ no = Quiet(L"Go back", 120);
				no->SetBounds(316, 170, 120, 40);
				no->DialogResult = DialogResult::Cancel;
				dialog->Controls->Add(no);
				dialog->CancelButton = no;
			}

			DialogResult result = dialog->ShowDialog();
			delete dialog;
			return result == DialogResult::OK;
		}
	};

	ref class BufferedPanel : Panel {
	public:
		BufferedPanel() {
			SetStyle(ControlStyles::AllPaintingInWmPaint | ControlStyles::OptimizedDoubleBuffer | ControlStyles::ResizeRedraw, true);
			UpdateStyles();
		}
	};

	// Home scroll host: stable solid backdrop, no relayout when the vertical scrollbar appears.
	ref class HomeScrollPanel : BufferedPanel {
	public:
		HomeScrollPanel() {
			AutoScroll = true;
			BackColor = Color::White;
			Padding = System::Windows::Forms::Padding(0);
			Margin = System::Windows::Forms::Padding(0);
			HorizontalScroll->Enabled = false;
			SetStyle(ControlStyles::ResizeRedraw, false);
			UpdateStyles();
		}
	protected:
		virtual void OnPaintBackground(PaintEventArgs^ e) override {
			Rectangle r = ClientRectangle;
			if (r.Width <= 0 || r.Height <= 0) return;
			SolidBrush^ fill = gcnew SolidBrush(BackColor);
			e->Graphics->FillRectangle(fill, r);
			delete fill;
		}
	};

	ref class BufferedFlowLayoutPanel : FlowLayoutPanel {
	public:
		BufferedFlowLayoutPanel() {
			SetStyle(ControlStyles::AllPaintingInWmPaint | ControlStyles::OptimizedDoubleBuffer | ControlStyles::UserPaint, true);
			SetStyle(ControlStyles::ResizeRedraw, false);
			UpdateStyles();
		}
	};

	ref class PaintedPanel : Panel {
	public:
		PaintedPanel() {
			SetStyle(ControlStyles::AllPaintingInWmPaint | ControlStyles::OptimizedDoubleBuffer | ControlStyles::UserPaint, true);
			SetStyle(ControlStyles::ResizeRedraw, false);
			UpdateStyles();
		}
	};

	ref class DestinationCard : PaintedPanel {
	public:
		String^ FromCode;
		String^ ToCode;
		String^ TitleText;
		String^ RegionText;
		String^ BlurbText;
		String^ FareText;
		Image^ Photo;

		bool Poster;
		bool FullBleed;

		DestinationCard() {
			FullBleed = false;
			Poster = false;
			Size = System::Drawing::Size(280, 400);
			Cursor = Cursors::Hand;
			Margin = System::Windows::Forms::Padding(10);
			posterCache = nullptr;
			posterCacheW = 0;
			posterCacheH = 0;
			posterCacheHover = false;
		}

		DestinationCard(bool poster) {
			FullBleed = false;
			Poster = poster;
			Size = poster ? System::Drawing::Size(264, 372) : System::Drawing::Size(280, 400);
			Cursor = Cursors::Hand;
			Margin = System::Windows::Forms::Padding(poster ? 10 : 10);
			posterCache = nullptr;
			posterCacheW = 0;
			posterCacheH = 0;
			posterCacheHover = false;
		}

	protected:
		void ClearPosterCache() {
			if (posterCache != nullptr) {
				delete posterCache;
				posterCache = nullptr;
			}
			posterCacheW = 0;
			posterCacheH = 0;
		}
		void PaintPoster(Graphics^ g, bool hoverState) {
			int photoH = 164;
			Theme::DrawCover(g, Photo, Rectangle(0, 0, Width, photoH));
			g->FillRectangle(gcnew SolidBrush(Color::White), 0, photoH, Width, Height - photoH);
			SolidBrush^ ink = gcnew SolidBrush(Theme::Ink());
			SolidBrush^ muted = gcnew SolidBrush(Theme::Muted());
			StringFormat^ wrap = Theme::WordWrap();
			wrap->FormatFlags = wrap->FormatFlags | StringFormatFlags::LineLimit;
			float textW = (float)Width - 28.0f;
			float titleY = (float)photoH + 12.0f;
			String^ title = TitleText == nullptr ? L"" : TitleText;
			float titleH = g->MeasureString(title, Theme::Section(), (int)textW, wrap).Height;
			titleH = Math::Max(34.0f, Math::Min(108.0f, titleH + 8.0f));
			g->DrawString(title, Theme::Section(), ink, RectangleF(14.0f, titleY, textW, titleH), wrap);
			float regionY = titleY + titleH + 6.0f;
			float regionH = (float)(Height - photoH) - (regionY - (float)photoH) - 10.0f;
			regionH = Math::Max(40.0f, Math::Min(56.0f, regionH));
			g->DrawString(RegionText == nullptr ? L"" : RegionText, Theme::Small(), muted, RectangleF(14.0f, regionY, textW, regionH), wrap);
			if (FareText != nullptr && FareText->Length > 0) {
				SolidBrush^ fare = gcnew SolidBrush(Theme::Navy());
				float fareY = (float)Height - 26.0f;
				g->DrawString(FareText, Theme::ButtonFont(), fare, RectangleF(14.0f, fareY, textW, 22.0f), wrap);
				delete fare;
			}
			Pen^ pen = gcnew Pen(hoverState ? Theme::Gold() : Theme::Line(), hoverState ? 2.0f : 1.0f);
			g->DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
			delete pen;
			delete wrap;
			delete muted;
			delete ink;
		}
		virtual void OnResize(EventArgs^ e) override {
			PaintedPanel::OnResize(e);
		}
		virtual void OnMouseEnter(EventArgs^ e) override {
			Panel::OnMouseEnter(e);
			hover = true;
			Invalidate();
		}
		virtual void OnMouseLeave(EventArgs^ e) override {
			Panel::OnMouseLeave(e);
			hover = false;
			Invalidate();
		}
		virtual void OnPaint(PaintEventArgs^ e) override {
			Graphics^ g = e->Graphics;
			g->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			g->SmoothingMode = SmoothingMode::AntiAlias;
			if (FullBleed) {
				Rectangle bounds = ClientRectangle;
				Theme::DrawBanner(g, Photo, bounds);
				if (hover) {
					SolidBrush^ glow = gcnew SolidBrush(Color::FromArgb(28, 255, 255, 255));
					g->FillRectangle(glow, bounds);
					delete glow;
				}
				int barH = Math::Min(108, Math::Max(72, Height / 3));
				Rectangle bar(0, Height - barH, Width, barH);
				LinearGradientBrush^ veil = gcnew LinearGradientBrush(
					bar, Color::FromArgb(0, 0, 72, 84), Color::FromArgb(210, 0, 88, 100), LinearGradientMode::Vertical);
				g->FillRectangle(veil, bar);
				delete veil;
				SolidBrush^ white = gcnew SolidBrush(Color::White);
				SolidBrush^ soft = gcnew SolidBrush(Color::FromArgb(220, 214, 244, 248));
				StringFormat^ fmt = Theme::WordWrap();
				fmt->Alignment = StringAlignment::Near;
				fmt->LineAlignment = StringAlignment::Near;
				float pad = 24.0f;
				float textW = (float)Width - pad * 2.0f;
				float titleY = (float)(Height - barH) + 14.0f;
				g->DrawString(TitleText == nullptr ? L"" : TitleText, Theme::Title(), white,
					RectangleF(pad, titleY, textW, 44.0f), fmt);
				g->DrawString(RegionText == nullptr ? L"" : RegionText, Theme::Section(), soft,
					RectangleF(pad, titleY + 40.0f, textW, 36.0f), fmt);
				delete fmt;
				delete soft;
				delete white;
				return;
			}
			if (Poster) {
				PaintPoster(g, hover);
				return;
			}
			g->Clear(Color::White);
			Theme::DrawCover(g, Photo, Rectangle(0, 0, Width, 168));
			SolidBrush^ ink = gcnew SolidBrush(Theme::Ink());
			SolidBrush^ muted = gcnew SolidBrush(Theme::Muted());
			SolidBrush^ blue = gcnew SolidBrush(Theme::Navy());
			StringFormat^ wrap = gcnew StringFormat();
			wrap->Trimming = StringTrimming::Word;
			g->DrawString(TitleText == nullptr ? L"" : TitleText, Theme::Section(), ink, RectangleF(16, 180, (float)Width - 32, 52), wrap);
			g->DrawString(RegionText == nullptr ? L"" : RegionText, Theme::Small(), muted, RectangleF(16, 234, (float)Width - 32, 36), wrap);
			g->DrawString(BlurbText == nullptr ? L"" : BlurbText, Theme::Small(), ink, RectangleF(16, 272, (float)Width - 32, 72), wrap);
			g->DrawString(FareText == nullptr ? L"" : FareText, Theme::ButtonFont(), blue, RectangleF(16, 352, (float)Width - 32, 28), wrap);
			Pen^ pen = gcnew Pen(hover ? Theme::Gold() : Theme::Line(), hover ? 2.0f : 1.0f);
			g->DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
			delete pen;
			delete wrap;
			delete blue;
			delete muted;
			delete ink;
		}

	private:
		bool hover;
		Bitmap^ posterCache;
		int posterCacheW;
		int posterCacheH;
		bool posterCacheHover;
	};

	ref class FeatureCard : PaintedPanel {
	public:
		String^ IconText;
		String^ TitleText;
		String^ BodyText;

		FeatureCard(String^ icon, String^ title, String^ body) {
			IconText = icon;
			TitleText = title;
			BodyText = body;
			Size = System::Drawing::Size(276, 188);
			BackColor = Color::White;
			Margin = System::Windows::Forms::Padding(10);
			Cursor = Cursors::Default;
		}

	protected:
		virtual void OnPaint(PaintEventArgs^ e) override {
			Graphics^ g = e->Graphics;
			g->SmoothingMode = SmoothingMode::AntiAlias;
			g->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			g->Clear(Color::White);
			Rectangle box(0, 0, Width - 1, Height - 1);
			using namespace System::Drawing::Drawing2D;
			GraphicsPath^ path = gcnew GraphicsPath();
			int r = 14;
			path->AddArc(box.X, box.Y, r, r, 180, 90);
			path->AddArc(box.Right - r, box.Y, r, r, 270, 90);
			path->AddArc(box.Right - r, box.Bottom - r, r, r, 0, 90);
			path->AddArc(box.X, box.Bottom - r, r, r, 90, 90);
			path->CloseFigure();
			g->DrawPath(gcnew Pen(Theme::Line()), path);
			delete path;
			SolidBrush^ sand = gcnew SolidBrush(Theme::Sand());
			g->FillRectangle(sand, 18, 18, 40, 40);
			delete sand;
			SolidBrush^ accent = gcnew SolidBrush(Theme::GoldDeep());
			g->DrawString(IconText == nullptr ? L"" : IconText, Theme::Section(), accent, 26, 24);
			delete accent;
			StringFormat^ wrap = Theme::WordWrap();
			g->DrawString(TitleText == nullptr ? L"" : TitleText, Theme::Section(), gcnew SolidBrush(Theme::Ink()), RectangleF(18, 68, (float)Width - 36, 36), wrap);
			g->DrawString(BodyText == nullptr ? L"" : BodyText, Theme::Small(), gcnew SolidBrush(Theme::Muted()), RectangleF(18, 100, (float)Width - 36, 78), wrap);
			delete wrap;
		}
	};

	ref class PerkCard : PaintedPanel {
	public:
		String^ TitleText;
		String^ BodyText;
		String^ IconText;

		PerkCard(String^ icon, String^ title, String^ body) {
			IconText = icon;
			TitleText = title;
			BodyText = body;
			Size = System::Drawing::Size(276, 204);
			BackColor = Color::White;
			Margin = System::Windows::Forms::Padding(10);
		}

	protected:
		virtual void OnPaint(PaintEventArgs^ e) override {
			Graphics^ g = e->Graphics;
			g->SmoothingMode = SmoothingMode::AntiAlias;
			g->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			g->Clear(Color::White);
			Pen^ edge = gcnew Pen(Theme::Line());
			g->DrawRectangle(edge, 0, 0, Width - 1, Height - 1);
			delete edge;
			SolidBrush^ badge = gcnew SolidBrush(Theme::Gold());
			g->FillRectangle(badge, Width - 62, 14, 48, 22);
			delete badge;
			g->DrawString(L"FREE", Theme::Small(), gcnew SolidBrush(Color::White), (float)Width - 54, 16);
			SolidBrush^ sand = gcnew SolidBrush(Theme::Sand());
			g->FillRectangle(sand, 18, 18, 44, 44);
			delete sand;
			g->DrawString(IconText == nullptr ? L"" : IconText, Theme::Section(), gcnew SolidBrush(Theme::GoldDeep()), 28, 26);
			StringFormat^ wrap = Theme::WordWrap();
			g->DrawString(TitleText == nullptr ? L"" : TitleText, Theme::Section(), gcnew SolidBrush(Theme::Ink()), RectangleF(18, 72, (float)Width - 36, 36), wrap);
			g->DrawString(BodyText == nullptr ? L"" : BodyText, Theme::Small(), gcnew SolidBrush(Theme::Muted()), RectangleF(18, 104, (float)Width - 36, 92), wrap);
			delete wrap;
		}
	};

	ref class NumberedTip : PaintedPanel {
	public:
		int Step;
		String^ TitleText;
		String^ BodyText;

		NumberedTip(int step, String^ title, String^ body) {
			Step = step;
			TitleText = title;
			BodyText = body;
			BackColor = Color::FromArgb(0, 88, 100);
		}

	protected:
		virtual void OnPaint(PaintEventArgs^ e) override {
			Graphics^ g = e->Graphics;
			g->SmoothingMode = SmoothingMode::AntiAlias;
			g->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			Rectangle box(0, 0, Width - 1, Height - 1);
			using namespace System::Drawing::Drawing2D;
			GraphicsPath^ path = gcnew GraphicsPath();
			int r = 12;
			path->AddArc(box.X, box.Y, r, r, 180, 90);
			path->AddArc(box.Right - r, box.Y, r, r, 270, 90);
			path->AddArc(box.Right - r, box.Bottom - r, r, r, 0, 90);
			path->AddArc(box.X, box.Bottom - r, r, r, 90, 90);
			path->CloseFigure();
			g->FillPath(gcnew SolidBrush(BackColor), path);
			g->DrawPath(gcnew Pen(Color::FromArgb(0, 121, 136)), path);
			delete path;
			SolidBrush^ mark = gcnew SolidBrush(Theme::Gold());
			g->FillRectangle(mark, 20, 20, 34, 34);
			delete mark;
			g->DrawString(Step.ToString(), Theme::Section(), gcnew SolidBrush(Color::White), 28, 22);
			StringFormat^ wrap = Theme::WordWrap();
			g->DrawString(TitleText == nullptr ? L"" : TitleText, Theme::Section(), Brushes::White, RectangleF(20, 58, (float)Width - 40, 32), wrap);
			g->DrawString(BodyText == nullptr ? L"" : BodyText, Theme::Small(), gcnew SolidBrush(Color::FromArgb(214, 244, 248)), RectangleF(20, 94, (float)Width - 40, 72), wrap);
			delete wrap;
		}
	};

	ref class BrandPanel : Panel {
	public:
		String^ Headline;
		String^ Copy;
		String^ FooterText;
		String^ Tagline;
		String^ PromoKicker;
		Image^ Photo;

		BrandPanel(String^ file, String^ headline, String^ copy) {
			SetStyle(ControlStyles::AllPaintingInWmPaint | ControlStyles::OptimizedDoubleBuffer | ControlStyles::ResizeRedraw, true);
			UpdateStyles();
			Headline = headline;
			Copy = copy;
			Tagline = L"YOUR JOURNEY, REDEFINED";
			PromoKicker = L"WELCOME ABOARD";
			FooterText = L"A smoother way to plan every journey.";
			Photo = Theme::LoadImage(file);
			Dock = DockStyle::Left;
			Width = 560;
		}

	protected:
		virtual void OnPaintBackground(PaintEventArgs^ e) override {
			Graphics^ g = e->Graphics;
			Theme::DrawCover(g, Photo, ClientRectangle);
			Rectangle bounds = ClientRectangle;
			LinearGradientBrush^ veil = gcnew LinearGradientBrush(
				bounds,
				Color::FromArgb(30, 0, 40, 48),
				Color::FromArgb(215, 0, 40, 48),
				LinearGradientMode::Vertical);
			g->FillRectangle(veil, bounds);
			delete veil;
			g->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			SolidBrush^ gold = gcnew SolidBrush(Theme::Gold());
			SolidBrush^ white = gcnew SolidBrush(Color::White);
			SolidBrush^ soft = gcnew SolidBrush(Color::FromArgb(214, 244, 248));
			int markTop = Height - 292;
			g->FillEllipse(white, 48, markTop, 42, 42);
			Pen^ wing = gcnew Pen(Theme::Navy(), 2.4f);
			g->SmoothingMode = SmoothingMode::AntiAlias;
			g->DrawLine(wing, 56, markTop + 22, 82, markTop + 12);
			g->DrawArc(wing, 58, markTop + 10, 24, 18, 200, 160);
			delete wing;
			SolidBrush^ champagne = gcnew SolidBrush(Theme::Gold());
			g->DrawString(PromoKicker == nullptr ? L"" : PromoKicker, Theme::ButtonFont(), champagne, 48, 72);
			delete champagne;
			g->DrawString(L"AeroEase", Theme::Section(), white, 48, 22);
			g->DrawString(Tagline == nullptr ? L"" : Tagline, Theme::Small(), soft, 48, 44);
			g->DrawString(Headline, Theme::Display(), white, RectangleF(48, (float)Height - 260, (float)Width - 80, 120));
			g->DrawString(Copy, Theme::Body(), soft, RectangleF(48, (float)Height - 112, (float)Width - 80, 80));
			if (!String::IsNullOrWhiteSpace(FooterText))
				g->DrawString(FooterText, Theme::Small(), gcnew SolidBrush(Color::FromArgb(180, 255, 255, 255)), RectangleF(48, (float)Height - 40, (float)Width - 80, 28));
			delete soft;
			delete white;
			delete gold;
		}
		virtual void OnResize(EventArgs^ e) override {
			Panel::OnResize(e);
		}
	};

	// Scroll host: solid tint only — full-banner paint here caused flicker/tearing while AutoScroll moves children.
	ref class PageBackdropPanel : BufferedPanel {
	public:
		PageBackdropPanel() {
			BackColor = Theme::GoldSoft();
			Padding = System::Windows::Forms::Padding(0);
			Margin = System::Windows::Forms::Padding(0);
			HorizontalScroll->Enabled = false;
		}
	protected:
		virtual void OnPaintBackground(PaintEventArgs^ e) override {
			Rectangle r = ClientRectangle;
			if (r.Width <= 0 || r.Height <= 0) return;
			SolidBrush^ fill = gcnew SolidBrush(BackColor);
			e->Graphics->FillRectangle(fill, r);
			delete fill;
		}
	};

	ref class BannerHeader : PaintedPanel {
		String^ Kicker;
		String^ Title;
		Bitmap^ baked;
		int bakedW;
		int bakedH;
		void Rebake() {
			if (baked != nullptr) {
				delete baked;
				baked = nullptr;
			}
			bakedW = 0;
			bakedH = 0;
		}
	public:
		BannerHeader(String^ kicker, String^ title) {
			Kicker = kicker;
			Title = title;
			Height = 252;
			BackColor = Theme::NavyDeep();
			Margin = System::Windows::Forms::Padding(0);
			Padding = System::Windows::Forms::Padding(0);
			Dock = DockStyle::Top;
			baked = nullptr;
			bakedW = 0;
			bakedH = 0;
			SetStyle(ControlStyles::OptimizedDoubleBuffer, true);
		}
	protected:
		virtual void OnPaint(PaintEventArgs^ e) override {
			Rectangle r = ClientRectangle;
			if (r.Width <= 0 || r.Height <= 0) return;
			if (baked == nullptr || bakedW != r.Width || bakedH != r.Height) {
				Rebake();
				baked = Theme::BakeBannerFrame(Theme::LoadImage(Theme::BannerFile()), r, true);
				bakedW = r.Width;
				bakedH = r.Height;
			}
			if (baked != nullptr)
				e->Graphics->DrawImage(baked, r);
			else
				Theme::DrawPageBanner(e->Graphics, Theme::LoadImage(Theme::BannerFile()), r);
			e->Graphics->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			SolidBrush^ gold = gcnew SolidBrush(Theme::Gold());
			SolidBrush^ white = gcnew SolidBrush(Color::White);
			StringFormat^ left = gcnew StringFormat();
			left->Alignment = StringAlignment::Near;
			left->LineAlignment = StringAlignment::Near;
			left->Trimming = StringTrimming::None;
			left->FormatFlags = StringFormatFlags::NoClip | StringFormatFlags::LineLimit;
			float copyW = (float)Math::Min(560.0, Math::Max(280.0, r.Width * 0.48));
			RectangleF kickerRect(40.0f, 48.0f, copyW, 28.0f);
			RectangleF titleRect(40.0f, 76.0f, copyW, 120.0f);
			e->Graphics->DrawString(Kicker == nullptr ? L"" : Kicker, Theme::ButtonFont(), gold, kickerRect, left);
			e->Graphics->DrawString(Title == nullptr ? L"" : Title, Theme::Hero(), white, titleRect, left);
			delete left;
			delete white;
			delete gold;
		}
		virtual void OnResize(EventArgs^ e) override {
			Rebake();
			Panel::OnResize(e);
		}
	};

	ref class AeroLogo : Control {
		Image^ mark;
	public:
		AeroLogo(bool) {
			mark = Theme::LoadLogoMark();
			SetStyle(ControlStyles::AllPaintingInWmPaint | ControlStyles::OptimizedDoubleBuffer | ControlStyles::ResizeRedraw | ControlStyles::UserPaint, true);
			Size = System::Drawing::Size(360, 104);
			BackColor = Theme::Navy();
		}

		static GraphicsPath^ RoundedRectPath(float x, float y, float w, float h, float radius) {
			float r = Math::Min(radius, Math::Min(w, h) / 2.0f);
			float d = r * 2.0f;
			GraphicsPath^ path = gcnew GraphicsPath();
			path->AddArc(x, y, d, d, 180, 90);
			path->AddArc(x + w - d, y, d, d, 270, 90);
			path->AddArc(x + w - d, y + h - d, d, d, 0, 90);
			path->AddArc(x, y + h - d, d, d, 90, 90);
			path->CloseFigure();
			return path;
		}

	protected:
		virtual void OnPaint(PaintEventArgs^ e) override {
			Graphics^ g = e->Graphics;
			g->SmoothingMode = SmoothingMode::HighQuality;
			g->InterpolationMode = InterpolationMode::HighQualityBicubic;
			g->TextRenderingHint = TextRenderingHint::ClearTypeGridFit;
			g->Clear(Theme::Navy());
			g->CompositingMode = CompositingMode::SourceOver;

			const int padLeft = 14;
			const int padRight = 10;
			const int boxSize = 58;
			const int textGap = 12;
			const int boxRadius = 10;
			int boxX = padLeft;
			int boxY = Math::Max(6, (Height - boxSize) / 2);

			Color boxColor = Color::FromArgb(0, 72, 88);
			GraphicsPath^ boxPath = RoundedRectPath((float)boxX, (float)boxY, (float)boxSize, (float)boxSize, (float)boxRadius);
			SolidBrush^ boxBrush = gcnew SolidBrush(boxColor);
			g->FillPath(boxBrush, boxPath);
			delete boxBrush;

			const int iconPad = 7;
			int inner = boxSize - iconPad * 2;
			int iconX = boxX + iconPad;
			int iconY = boxY + iconPad;
			if (mark != nullptr && mark->Width > 0 && mark->Height > 0) {
				float ratio = (float)mark->Width / (float)mark->Height;
				int iw = inner;
				int ih = (int)(iw / ratio);
				if (ih > inner) {
					ih = inner;
					iw = (int)(ih * ratio);
				}
				iconX = boxX + (boxSize - iw) / 2;
				iconY = boxY + (boxSize - ih) / 2;
				g->DrawImage(mark, iconX, iconY, iw, ih);
			}
			else {
				SolidBrush^ gold = gcnew SolidBrush(Theme::Gold());
				StringFormat^ mid = gcnew StringFormat();
				mid->Alignment = StringAlignment::Center;
				mid->LineAlignment = StringAlignment::Center;
				RectangleF ae((float)boxX, (float)boxY, (float)boxSize, (float)boxSize);
				g->DrawString(L"AE", Theme::Section(), gold, ae, mid);
				delete mid;
				delete gold;
			}
			delete boxPath;

			String^ brand = L"AeroEase";
			String^ taglineText = L"Philippine Air Travel, Made Easy";
			float textX = (float)(boxX + boxSize + textGap);
			float textW = (float)Math::Max(80, Width - (int)textX - padRight);

			System::Drawing::Font^ brandFont = Theme::Section();
			System::Drawing::Font^ tagFont = Theme::Body();
			SizeF brandSize = g->MeasureString(brand, brandFont);
			StringFormat^ tagFmt = gcnew StringFormat();
			tagFmt->Alignment = StringAlignment::Near;
			tagFmt->LineAlignment = StringAlignment::Near;
			tagFmt->Trimming = StringTrimming::EllipsisCharacter;
			SizeF tagSize = g->MeasureString(taglineText, tagFont, (int)textW, tagFmt);
			float blockH = brandSize.Height + 3.0f + tagSize.Height;
			float textY = ((float)Height - blockH) / 2.0f;

			SolidBrush^ white = gcnew SolidBrush(Color::White);
			SolidBrush^ soft = gcnew SolidBrush(Color::FromArgb(215, 235, 245, 248));
			g->DrawString(brand, brandFont, white, textX, textY);
			RectangleF tagRect(textX, textY + brandSize.Height + 3.0f, textW, Math::Max(18.0f, blockH - brandSize.Height - 3.0f));
			g->DrawString(taglineText, tagFont, soft, tagRect, tagFmt);

			delete tagFmt;
			delete soft;
			delete white;
		}

		virtual void OnResize(EventArgs^ e) override {
			Control::OnResize(e);
			Invalidate();
		}
	};
}
