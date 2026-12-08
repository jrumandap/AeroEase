#include "LoginForm.h"
#include "Database.h"
#include "Theme.h"
#using <System.dll>
#using <System.Drawing.dll>
#using <System.Windows.Forms.dll>

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Drawing;
	using namespace System::Windows::Forms;

	LoginForm::LoginForm() {
		User = nullptr;
		photoFile = Theme::BannerFile();
		Text = L"AeroEase  ·  Sign in";
		FormBorderStyle = ::System::Windows::Forms::FormBorderStyle::FixedDialog;
		StartPosition = FormStartPosition::CenterParent;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		ClientSize = System::Drawing::Size(520, 500);
		Font = Theme::Body();
		DoubleBuffered = true;
		Paint += gcnew PaintEventHandler(this, &LoginForm::BackdropPaint);
		Resize += gcnew EventHandler(this, &LoginForm::LayoutCard);

		card = gcnew Panel();
		card->Size = System::Drawing::Size(400, 362);
		card->BackColor = Color::FromArgb(248, 252, 255);
		Theme::Round(card, 14);

		Label^ kicker = Theme::Caption(L"AEROEASE ACCOUNT");
		kicker->ForeColor = Theme::GoldDeep();
		kicker->Font = Theme::ButtonFont();
		kicker->AutoSize = false;
		kicker->TextAlign = ContentAlignment::MiddleLeft;
		kicker->SetBounds(28, 24, 344, 20);
		Label^ title = gcnew Label();
		title->Text = L"Welcome back";
		title->Font = Theme::Title();
		title->ForeColor = Theme::Ink();
		Theme::StyleFormTitle(title);
		title->SetBounds(28, 44, 344, 44);
		Label^ sub = gcnew Label();
		sub->Text = L"Enter your email and password.";
		sub->Font = Theme::Body();
		sub->ForeColor = Theme::Muted();
		sub->AutoSize = false;
		sub->TextAlign = ContentAlignment::MiddleLeft;
		sub->SetBounds(28, 92, 344, 22);

		Label^ emailLabel = Theme::Caption(L"EMAIL");
		emailLabel->AutoSize = false;
		emailLabel->TextAlign = ContentAlignment::MiddleLeft;
		emailLabel->SetBounds(28, 122, 344, 18);
		email = Theme::Field();
		email->SetBounds(28, 142, 344, 34);

		Label^ passwordLabel = Theme::Caption(L"PASSWORD");
		passwordLabel->AutoSize = false;
		passwordLabel->TextAlign = ContentAlignment::MiddleLeft;
		passwordLabel->SetBounds(28, 184, 344, 18);
		password = Theme::Field();
		password->UseSystemPasswordChar = true;
		password->SetBounds(28, 204, 344, 34);

		message = gcnew Label();
		message->ForeColor = Theme::Danger();
		message->Font = Theme::Small();
		message->SetBounds(28, 248, 344, 32);

		Button^ signIn = Theme::Primary(L"Login   \u2192", 344);
		signIn->SetBounds(28, 290, 344, 44);
		signIn->Click += gcnew EventHandler(this, &LoginForm::SignInClick);
		Theme::Round(signIn, 10);

		card->Controls->AddRange(gcnew array<Control^>{ kicker, title, sub, emailLabel, email, passwordLabel, password, message, signIn });
		Controls->Add(card);
		AcceptButton = signIn;
		LayoutCard(nullptr, nullptr);
	}

	void LoginForm::BackdropPaint(Object^, PaintEventArgs^ e) {
		Theme::ConfigureGraphics(e->Graphics);
		Theme::DrawBanner(e->Graphics, Theme::LoadImage(photoFile), ClientRectangle);
		SolidBrush^ veil = gcnew SolidBrush(Color::FromArgb(118, 0, 72, 84));
		e->Graphics->FillRectangle(veil, ClientRectangle);
		delete veil;
	}

	void LoginForm::PrefillEmail(String^ address) {
		if (email == nullptr || String::IsNullOrWhiteSpace(address)) return;
		email->Text = address->Trim();
		if (password != nullptr) password->Focus();
	}

	void LoginForm::LayoutCard(Object^, EventArgs^) {
		if (card == nullptr) return;
		int x = Math::Max(8, (ClientSize.Width - card->Width) / 2);
		int y = Math::Max(8, ClientSize.Height - card->Height - 20);
		card->Location = Point(x, y);
		card->BringToFront();
	}

	void LoginForm::SignInClick(Object^, EventArgs^) {
		message->Text = L"";
		try {
			if (String::IsNullOrWhiteSpace(email->Text) || String::IsNullOrWhiteSpace(password->Text)) {
				message->Text = L"Enter your email and password.";
				return;
			}
			String^ error = nullptr;
			User = Database::Login(email->Text, password->Text, error);
			if (User == nullptr) {
				message->Text = error;
				return;
			}
			DialogResult = System::Windows::Forms::DialogResult::OK;
		}
		catch (Exception^ ex) {
			message->Text = Database::Friendly(ex);
		}
	}
}