#include "DestinationDetailForm.h"
#include "Theme.h"
#using <System.dll>
#using <System.Drawing.dll>
#using <System.Windows.Forms.dll>

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Drawing;
	using namespace System::Windows::Forms;

	DestinationDetailForm::DestinationDetailForm(DestinationSpot^ info) {
		footerPanel = nullptr;
		footerClose = nullptr;
		footerSearch = nullptr;
		spot = info;
		Text = spot != nullptr && spot->Title != nullptr ? spot->Title + L"  ·  AeroEase" : L"Destination";
		FormBorderStyle = System::Windows::Forms::FormBorderStyle::FixedDialog;
		StartPosition = FormStartPosition::CenterParent;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		Font = Theme::Body();
		const int pad = 28;
		const int innerW = 504;
		const int formW = innerW + pad * 2;
		BackColor = Color::FromArgb(248, 252, 255);
		Padding = System::Windows::Forms::Padding(0);

		Panel^ body = gcnew Panel();
		body->Dock = DockStyle::Fill;
		body->BackColor = BackColor;
		body->Padding = System::Windows::Forms::Padding(0);
		body->AutoScroll = true;

		hero = gcnew BufferedPanel();
		hero->Dock = DockStyle::Top;
		hero->Height = 184;
		hero->Margin = System::Windows::Forms::Padding(0);
		hero->Padding = System::Windows::Forms::Padding(0);
		hero->BackColor = Theme::Navy();
		hero->Paint += gcnew PaintEventHandler(this, &DestinationDetailForm::HeroPaint);

		Label^ kicker = Theme::Caption(spot == nullptr ? L"" : spot->Region);
		kicker->ForeColor = Theme::GoldDeep();
		kicker->Font = Theme::ButtonFont();
		kicker->AutoSize = false;
		kicker->SetBounds(pad, 12, innerW, 22);

		Label^ title = gcnew Label();
		title->Text = spot == nullptr ? L"Destination" : spot->Title;
		title->Font = Theme::Title();
		title->ForeColor = Theme::Ink();
		Theme::StyleFormTitle(title);
		title->TextAlign = ContentAlignment::TopLeft;
		title->SetBounds(pad, 34, innerW, 56);

		int measuredTitleH = TextRenderer::MeasureText(
			title->Text, title->Font, System::Drawing::Size(innerW, 0), TextFormatFlags::WordBreak).Height + 10;
		title->Height = Math::Max(56, measuredTitleH);
		int aboutGap = Math::Max(8, (int)(title->Height * 0.25f));
		int aboutTop = title->Top + title->Height + aboutGap;
		const int aboutMaxH = 140;

		Label^ aboutHead = Theme::Caption(L"ABOUT THIS PLACE");
		aboutHead->ForeColor = Theme::Muted();
		aboutHead->SetBounds(pad, aboutTop, innerW, 20);

		Label^ about = gcnew Label();
		about->Text = spot == nullptr ? L"" : spot->Blurb;
		about->Font = Theme::PageBody();
		about->ForeColor = Theme::Ink();
		about->AutoSize = false;
		about->UseMnemonic = false;
		about->TextAlign = ContentAlignment::TopLeft;
		about->SetBounds(pad, aboutTop + 22, innerW, aboutMaxH);
		about->MaximumSize = System::Drawing::Size(innerW, aboutMaxH);
		about->Height = Math::Min(aboutMaxH, Math::Max(40, TextRenderer::MeasureText(about->Text, about->Font, about->MaximumSize, TextFormatFlags::WordBreak).Height + 8));

		Label^ spotsHead = Theme::Caption(L"MUST-SEE SPOTS");
		spotsHead->ForeColor = Theme::Muted();
		int spotsY = about->Bottom + 14;
		spotsHead->SetBounds(pad, spotsY, innerW, 20);

		Label^ spots = gcnew Label();
		spots->Text = spot == nullptr ? L"" : spot->Highlights;
		spots->Font = Theme::Body();
		spots->ForeColor = Theme::Ink();
		spots->AutoSize = false;
		spots->UseMnemonic = false;
		spots->TextAlign = ContentAlignment::TopLeft;
		const int spotsMaxH = 220;
		spots->SetBounds(pad, spotsY + 22, innerW, spotsMaxH);
		spots->MaximumSize = System::Drawing::Size(innerW, spotsMaxH);
		spots->Height = Math::Min(spotsMaxH, Math::Max(48, TextRenderer::MeasureText(spots->Text, spots->Font, spots->MaximumSize, TextFormatFlags::WordBreak).Height + 10));

		Panel^ foot = gcnew Panel();
		foot->Dock = DockStyle::Bottom;
		foot->Height = 60;
		foot->BackColor = BackColor;
		foot->Padding = System::Windows::Forms::Padding(pad, 10, pad, 10);

		Button^ close = Theme::Quiet(L"Close", 112);
		close->Height = 40;
		close->Anchor = static_cast<AnchorStyles>(AnchorStyles::Left | AnchorStyles::Top);
		close->DialogResult = System::Windows::Forms::DialogResult::Cancel;
		Theme::Round(close, 10);

		Button^ search = Theme::Primary(L"Search flights", 220);
		search->Height = 40;
		search->Anchor = static_cast<AnchorStyles>(AnchorStyles::Left | AnchorStyles::Top | AnchorStyles::Right);
		search->Click += gcnew EventHandler(this, &DestinationDetailForm::SearchClick);
		Theme::Round(search, 10);

		foot->Controls->Add(close);
		foot->Controls->Add(search);
		foot->Resize += gcnew EventHandler(this, &DestinationDetailForm::FooterResize);
		footerPanel = foot;
		footerClose = close;
		footerSearch = search;
		FooterResize(foot, EventArgs::Empty);

		body->Controls->Add(kicker);
		body->Controls->Add(title);
		body->Controls->Add(aboutHead);
		body->Controls->Add(about);
		body->Controls->Add(spotsHead);
		body->Controls->Add(spots);
		body->Controls->Add(foot);

		int bodyNeed = spots->Bottom + 16;
		int bodyMin = 360;
		int clientH = hero->Height + Math::Max(bodyMin, bodyNeed + foot->Height);
		clientH = Math::Min(740, Math::Max(600, clientH));
		ClientSize = System::Drawing::Size(formW, clientH);

		Controls->Add(body);
		Controls->Add(hero);
		AcceptButton = search;
		CancelButton = close;
	}

	void DestinationDetailForm::HeroPaint(Object^, PaintEventArgs^ e) {
		Rectangle r = hero->ClientRectangle;
		if (r.Width <= 0 || r.Height <= 0) return;
		Image^ photo = spot == nullptr ? nullptr : Theme::LoadImage(spot->ImageFile);
		Theme::ConfigureGraphics(e->Graphics);
		SolidBrush^ base = gcnew SolidBrush(Theme::Navy());
		e->Graphics->FillRectangle(base, r);
		delete base;
		Theme::DrawCover(e->Graphics, photo, r);
		Drawing::Drawing2D::LinearGradientBrush^ veil = gcnew Drawing::Drawing2D::LinearGradientBrush(
			r, Color::FromArgb(0, 0, 72, 84), Color::FromArgb(120, 0, 88, 100), Drawing::Drawing2D::LinearGradientMode::Vertical);
		e->Graphics->FillRectangle(veil, r);
		delete veil;
	}

	void DestinationDetailForm::FooterResize(Object^ sender, EventArgs^) {
		Panel^ foot = dynamic_cast<Panel^>(sender);
		if (foot == nullptr || footerClose == nullptr || footerSearch == nullptr) return;
		int padL = foot->Padding.Left;
		int padR = foot->Padding.Right;
		int top = foot->Padding.Top;
		int innerW = foot->Width - padL - padR;
		int gap = 10;
		int closeW = footerClose->Width;
		footerClose->Location = Point(padL, top);
		footerSearch->SetBounds(padL + closeW + gap, top, Math::Max(120, innerW - closeW - gap), 40);
		Theme::Round(footerClose, 10);
		Theme::Round(footerSearch, 10);
	}

	void DestinationDetailForm::SearchClick(Object^, EventArgs^) {
		DialogResult = System::Windows::Forms::DialogResult::OK;
		Close();
	}
}