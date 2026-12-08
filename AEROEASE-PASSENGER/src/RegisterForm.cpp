#include "RegisterForm.h"
#include "Database.h"
#include "Theme.h"

#using <System.dll>
#using <System.Drawing.dll>
#using <System.Windows.Forms.dll>

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Drawing;
	using namespace System::Windows::Forms;

	static bool HasLetterAndDigit(String^ value) {
		bool letter = false;
		bool digit = false;
		for each (Char ch in value) {
			if (Char::IsLetter(ch)) letter = true;
			if (Char::IsDigit(ch)) digit = true;
		}
		return letter && digit;
	}

	static bool PhoneOk(String^ value) {
		int digits = 0;
		for each (Char ch in value) if (Char::IsDigit(ch)) digits++;
		return digits >= 10 && digits <= 13;
	}

	static bool EmailOk(String^ value) {
		int at = value->IndexOf(L'@');
		return at > 0 && value->LastIndexOf(L'.') > at + 1 && value->IndexOf(L' ') < 0;
	}

	RegisterForm::RegisterForm() {
		NewSession = nullptr;
		photoFile = Theme::BannerFile();
		Text = L"AeroEase  ·  Create account";
		FormBorderStyle = ::System::Windows::Forms::FormBorderStyle::FixedDialog;
		StartPosition = FormStartPosition::CenterParent;
		MaximizeBox = false;
		MinimizeBox = false;
		ShowInTaskbar = false;
		ClientSize = System::Drawing::Size(540, 640);
		Font = Theme::Body();
		DoubleBuffered = true;
		Paint += gcnew PaintEventHandler(this, &RegisterForm::BackdropPaint);
		Resize += gcnew EventHandler(this, &RegisterForm::LayoutCard);

		card = gcnew Panel();
		card->Size = System::Drawing::Size(420, 548);
		card->BackColor = Color::FromArgb(252, 252, 250);
		Theme::Round(card, 14);

		int y = 22;
		Label^ kicker = Theme::Caption(L"GET STARTED");
		kicker->ForeColor = Theme::GoldDeep();
		kicker->Font = Theme::ButtonFont();
		kicker->AutoSize = false;
		kicker->TextAlign = ContentAlignment::MiddleLeft;
		kicker->SetBounds(28, y, 364, 20);
		Label^ title = gcnew Label();
		title->Text = L"Create account";
		title->Font = Theme::Title();
		title->ForeColor = Theme::Navy();
		Theme::StyleFormTitle(title);
		title->SetBounds(28, y + 22, 364, 44);
		Label^ lead = gcnew Label();
		lead->Text = L"Complete the form to register.";
		lead->Font = Theme::Body();
		lead->ForeColor = Theme::Muted();
		lead->AutoSize = false;
		lead->TextAlign = ContentAlignment::MiddleLeft;
		lead->SetBounds(28, y + 70, 364, 22);

		y = 118;
		Label^ nameLabel = Theme::Caption(L"FULL NAME");
		nameLabel->AutoSize = false;
		nameLabel->TextAlign = ContentAlignment::MiddleLeft;
		nameLabel->SetBounds(28, y, 364, 18);
		fullName = Theme::Field();
		fullName->SetBounds(28, y + 18, 364, 32);
		fullName->MaxLength = 120;

		y = 176;
		Label^ emailLabel = Theme::Caption(L"EMAIL");
		emailLabel->AutoSize = false;
		emailLabel->TextAlign = ContentAlignment::MiddleLeft;
		emailLabel->SetBounds(28, y, 364, 18);
		email = Theme::Field();
		email->SetBounds(28, y + 18, 364, 32);
		email->MaxLength = 120;

		y = 234;
		Label^ phoneLabel = Theme::Caption(L"MOBILE NUMBER");
		phoneLabel->AutoSize = false;
		phoneLabel->TextAlign = ContentAlignment::MiddleLeft;
		phoneLabel->SetBounds(28, y, 364, 18);
		phone = Theme::Field();
		phone->SetBounds(28, y + 18, 364, 32);
		phone->MaxLength = 20;

		y = 292;
		Label^ passwordLabel = Theme::Caption(L"PASSWORD");
		passwordLabel->AutoSize = false;
		passwordLabel->TextAlign = ContentAlignment::MiddleLeft;
		passwordLabel->SetBounds(28, y, 170, 18);
		password = Theme::Field();
		password->SetBounds(28, y + 18, 170, 32);
		password->UseSystemPasswordChar = true;
		password->MaxLength = 64;
		Label^ confirmLabel = Theme::Caption(L"CONFIRM");
		confirmLabel->AutoSize = false;
		confirmLabel->TextAlign = ContentAlignment::MiddleLeft;
		confirmLabel->SetBounds(222, y, 170, 18);
		confirm = Theme::Field();
		confirm->SetBounds(222, y + 18, 170, 32);
		confirm->UseSystemPasswordChar = true;
		confirm->MaxLength = 64;

		message = gcnew Label();
		message->ForeColor = Theme::Danger();
		message->Font = Theme::Small();
		message->SetBounds(28, 358, 364, 32);

		Button^ create = Theme::Primary(L"Create Account   \u2192", 364);
		create->SetBounds(28, 398, 364, 44);
		create->Click += gcnew EventHandler(this, &RegisterForm::CreateClick);
		Theme::Round(create, 10);

		Label^ hint = gcnew Label();
		hint->Text = L"At least 8 characters, with a letter and a number.";
		hint->ForeColor = Theme::Muted();
		hint->Font = Theme::Small();
		hint->SetBounds(28, 454, 364, 36);

		card->Controls->AddRange(gcnew array<Control^>{
			kicker, title, lead, nameLabel, fullName, emailLabel, email, phoneLabel, phone,
			passwordLabel, password, confirmLabel, confirm, message, create, hint });
		Controls->Add(card);
		AcceptButton = create;
		LayoutCard(nullptr, nullptr);
	}

	void RegisterForm::BackdropPaint(Object^, PaintEventArgs^ e) {
		Theme::ConfigureGraphics(e->Graphics);
		Theme::DrawBanner(e->Graphics, Theme::LoadImage(photoFile), ClientRectangle);
		SolidBrush^ veil = gcnew SolidBrush(Color::FromArgb(118, 0, 72, 84));
		e->Graphics->FillRectangle(veil, ClientRectangle);
		delete veil;
	}

	void RegisterForm::LayoutCard(Object^, EventArgs^) {
		if (card == nullptr) return;
		int x = Math::Max(8, (ClientSize.Width - card->Width) / 2);
		int y = Math::Max(8, ClientSize.Height - card->Height - 16);
		card->Location = Point(x, y);
		card->BringToFront();
	}

	void RegisterForm::CreateClick(Object^, EventArgs^) {
		message->Text = L"";
		try {
			if (fullName->Text->Trim()->Length < 2) { message->Text = L"Enter your full name."; return; }
			if (!EmailOk(email->Text->Trim())) { message->Text = L"Enter a valid email address."; return; }
			if (!PhoneOk(phone->Text)) { message->Text = L"Enter a mobile number with 10 to 13 digits."; return; }
			if (password->Text->Length < 8 || !HasLetterAndDigit(password->Text)) {
				message->Text = L"Password needs 8 characters, including a letter and a number.";
				return;
			}
			if (password->Text != confirm->Text) { message->Text = L"The passwords do not match."; return; }
			String^ error = nullptr;
			if (!Database::Register(fullName->Text, email->Text, phone->Text, password->Text, error)) {
				message->Text = error;
				return;
			}
			NewSession = Database::Login(email->Text, password->Text, error);
			if (NewSession != nullptr)
				Theme::Info(L"Your account was saved in MariaDB. You are signed in.");
			else
				Theme::Info(L"Your account was saved. Use Login with the email and password you just registered.");
			DialogResult = System::Windows::Forms::DialogResult::OK;
		}
		catch (Exception^ ex) {
			message->Text = Database::Friendly(ex);
		}
	}
}