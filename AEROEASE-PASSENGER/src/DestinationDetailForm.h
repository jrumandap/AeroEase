#pragma once
#include "Models.h"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Windows::Forms;
	using namespace System::Drawing;

	ref class DestinationDetailForm : Form {
	public:
		DestinationDetailForm(DestinationSpot^ spot);

	private:
		DestinationSpot^ spot;
		Panel^ hero;
		Panel^ footerPanel;
		Button^ footerClose;
		Button^ footerSearch;
		void HeroPaint(Object^ sender, PaintEventArgs^ e);
		void SearchClick(Object^ sender, EventArgs^ e);
		void FooterResize(Object^ sender, EventArgs^ e);
	};
}