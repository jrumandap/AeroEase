#pragma once
#include "Models.h"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Data;

	ref class Reports abstract sealed {
	public:
		static void PrepareQuestPdf();
		static void Ticket(BookingView^ booking);
		static void Receipt(BookingView^ booking);
		static void ReservationRegister(Session^ user, DataTable^ rows, String^ filterNote);
		static void Inventory(DateTime day, DataTable^ rows);
	};
}
