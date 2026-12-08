#pragma once
#include "Assemblies.h"
#include "Models.h"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Windows::Forms;
	using namespace System::Drawing;

	ref class RegisterForm : Form {
	public:
		Session^ NewSession;
		RegisterForm();

	private:
		Panel^ card;
		TextBox^ fullName;
		TextBox^ email;
		TextBox^ phone;
		TextBox^ password;
		TextBox^ confirm;
		Label^ message;
		String^ photoFile;
		void CreateClick(Object^ sender, EventArgs^ e);
		void BackdropPaint(Object^ sender, PaintEventArgs^ e);
		void LayoutCard(Object^ sender, EventArgs^ e);
	};
}