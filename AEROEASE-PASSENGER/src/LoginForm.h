#pragma once
#include "Models.h"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Windows::Forms;
	using namespace System::Drawing;

	ref class LoginForm : Form {
	public:
		Session^ User;
		LoginForm();
		void PrefillEmail(String^ address);

	private:
		Panel^ card;
		TextBox^ email;
		TextBox^ password;
		Label^ message;
		String^ photoFile;
		void SignInClick(Object^ sender, EventArgs^ e);
		void BackdropPaint(Object^ sender, PaintEventArgs^ e);
		void LayoutCard(Object^ sender, EventArgs^ e);
	};
}