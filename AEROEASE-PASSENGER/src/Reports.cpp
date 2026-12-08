#include "Reports.h"

#using <System.dll>
#using <System.Drawing.dll>
#using <System.Windows.Forms.dll>
#using "AeroEase.QuestReports.dll"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::IO;
	using namespace System::Reflection;
	using namespace System::Drawing;
	using namespace System::Drawing::Printing;
	using namespace System::Windows::Forms;
	using namespace System::Data;
	using namespace AeroEase::QuestReports;

	static Color Ink() { return Color::FromArgb(24, 32, 46); }
	static Color Navy() { return Color::FromArgb(10, 24, 48); }
	static Color Gold() { return Color::FromArgb(184, 146, 74); }
	static Color Muted() { return Color::FromArgb(102, 112, 125); }

	static Assembly^ LoadStartupAssembly(String^ fileName) {
		String^ path = Path::Combine(Application::StartupPath, fileName);
		if (!File::Exists(path)) return nullptr;
		try { return Assembly::LoadFrom(path); }
		catch (Exception^) { return nullptr; }
	}

	void Reports::PrepareQuestPdf() {
		static bool ready = false;
		if (ready) return;
		try {
			LoadStartupAssembly(L"System.Numerics.Vectors.dll");
			LoadStartupAssembly(L"QuestPDF.dll");
			QuestPdfReports::Warmup();
			ready = true;
		}
		catch (Exception^) {}
	}

	static BookingReportDto^ MapBooking(BookingView^ booking) {
		if (booking == nullptr) return nullptr;
		BookingReportDto^ dto = gcnew BookingReportDto();
		dto->Pnr = booking->Pnr;
		dto->Passenger = booking->Passenger;
		dto->FlightNumber = booking->FlightNumber;
		dto->OriginCode = booking->OriginCode;
		dto->DestCode = booking->DestCode;
		dto->OriginCity = booking->OriginCity;
		dto->DestCity = booking->DestCity;
		dto->Depart = booking->Depart;
		dto->Arrive = booking->Arrive;
		dto->Seat = booking->Seat;
		dto->Cabin = booking->Cabin;
		dto->Ticket = booking->Ticket;
		dto->TicketStatus = booking->TicketStatus;
		dto->Document = booking->Document;
		dto->Status = booking->Status;
		dto->Receipt = booking->Receipt;
		dto->ReceiptStatus = booking->ReceiptStatus;
		dto->PaymentMethod = booking->PaymentMethod;
		dto->PaymentRef = booking->PaymentRef;
		dto->PaymentStatus = booking->PaymentStatus;
		dto->Base = booking->Base;
		dto->Discount = booking->Discount;
		dto->Taxes = booking->Taxes;
		dto->Fees = booking->Fees;
		dto->Total = booking->Total;
		return dto;
	}

	static void Header(Graphics^ g, Rectangle margin, String^ kicker, String^ title) {
		SolidBrush^ navy = gcnew SolidBrush(Navy());
		g->FillRectangle(navy, margin.Left, margin.Top, margin.Width, 78);
		delete navy;
		g->DrawString(L"AEROEASE  PASSENGER", gcnew Font(L"Segoe UI", 9, FontStyle::Bold), Brushes::White, (float)margin.Left + 16, (float)margin.Top + 12);
		g->DrawString(kicker, gcnew Font(L"Segoe UI", 8), gcnew SolidBrush(Gold()), (float)margin.Left + 16, (float)margin.Top + 30);
		g->DrawString(title, gcnew Font(L"Segoe UI", 16, FontStyle::Bold), Brushes::White, (float)margin.Left + 16, (float)margin.Top + 46);
	}

	static void Footer(Graphics^ g, Rectangle margin, String^ note) {
		Pen^ pen = gcnew Pen(Gold(), 1.5f);
		g->DrawLine(pen, margin.Left, margin.Bottom - 28, margin.Right, margin.Bottom - 28);
		delete pen;
		g->DrawString(note, gcnew Font(L"Segoe UI", 8), gcnew SolidBrush(Muted()), (float)margin.Left, (float)margin.Bottom - 22);
	}

	static void LinePair(Graphics^ g, int x, int% y, int width, String^ label, String^ value) {
		g->DrawString(label, gcnew Font(L"Segoe UI", 8), gcnew SolidBrush(Muted()), (float)x, (float)y);
		g->DrawString(value == nullptr ? L"" : value, gcnew Font(L"Segoe UI", 11, FontStyle::Bold), gcnew SolidBrush(Ink()), (float)x, (float)y + 14);
		y += 40;
	}

	ref class TicketPrint {
	public:
		BookingView^ Booking;
		void Show() {
			PrintDocument^ doc = gcnew PrintDocument();
			doc->DocumentName = L"AeroEase E-Ticket " + Booking->Pnr;
			doc->PrintPage += gcnew PrintPageEventHandler(this, &TicketPrint::Paint);
			PrintPreviewDialog^ preview = gcnew PrintPreviewDialog();
			preview->Document = doc;
			preview->Width = 980;
			preview->Height = 760;
			preview->ShowDialog();
			delete preview;
		}
		void Paint(Object^, PrintPageEventArgs^ e) {
			Graphics^ g = e->Graphics;
			Rectangle m = e->MarginBounds;
			Header(g, m, L"ELECTRONIC TICKET", Booking->Pnr);
			int y = m.Top + 100;
			LinePair(g, m.Left, y, m.Width, L"PASSENGER", Booking->Passenger);
			LinePair(g, m.Left, y, m.Width, L"FLIGHT", Booking->FlightNumber + L"   " + Booking->OriginCode + L" to " + Booking->DestCode);
			g->DrawString(Booking->OriginCity + L"  " + Booking->Depart.ToString(L"ddd, dd MMM yyyy  HH:mm"), gcnew Font(L"Segoe UI", 10), gcnew SolidBrush(Ink()), (float)m.Left, (float)y);
			y += 22;
			g->DrawString(Booking->DestCity + L"  " + Booking->Arrive.ToString(L"ddd, dd MMM yyyy  HH:mm"), gcnew Font(L"Segoe UI", 10), gcnew SolidBrush(Ink()), (float)m.Left, (float)y);
			y += 36;
			LinePair(g, m.Left, y, m.Width, L"SEAT", Booking->Seat + L"   " + Booking->Cabin);
			LinePair(g, m.Left, y, m.Width, L"TICKET", Booking->Ticket + L"   " + Booking->TicketStatus);
			LinePair(g, m.Left, y, m.Width, L"DOCUMENT", Booking->Document);
			LinePair(g, m.Left, y, m.Width, L"STATUS", Booking->Status);
			g->DrawString(L"Present this ticket with a matching photo ID. Fare, taxes, and the passenger service charge are on the receipt.", gcnew Font(L"Segoe UI", 9), gcnew SolidBrush(Muted()), RectangleF((float)m.Left, (float)y + 8, (float)m.Width, 48));
			Footer(g, m, L"AeroEase Passenger report  ·  system generated  ·  " + DateTime::Now.ToString(L"dd MMM yyyy HH:mm"));
			e->HasMorePages = false;
		}
	};

	ref class ReceiptPrint {
	public:
		BookingView^ Booking;
		void Show() {
			PrintDocument^ doc = gcnew PrintDocument();
			doc->DocumentName = L"AeroEase Receipt " + Booking->Receipt;
			doc->PrintPage += gcnew PrintPageEventHandler(this, &ReceiptPrint::Paint);
			PrintPreviewDialog^ preview = gcnew PrintPreviewDialog();
			preview->Document = doc;
			preview->Width = 980;
			preview->Height = 760;
			preview->ShowDialog();
			delete preview;
		}
		void Row(Graphics^ g, Rectangle m, int% y, String^ label, String^ amount) {
			g->DrawString(label, gcnew Font(L"Segoe UI", 10), gcnew SolidBrush(Ink()), (float)m.Left, (float)y);
			StringFormat^ right = gcnew StringFormat();
			right->Alignment = StringAlignment::Far;
			g->DrawString(amount, gcnew Font(L"Segoe UI", 10), gcnew SolidBrush(Ink()), RectangleF((float)m.Left, (float)y, (float)m.Width, 20), right);
			delete right;
			y += 24;
		}
		void Paint(Object^, PrintPageEventArgs^ e) {
			Graphics^ g = e->Graphics;
			Rectangle m = e->MarginBounds;
			Header(g, m, L"OFFICIAL RECEIPT", Booking->Receipt);
			int y = m.Top + 100;
			LinePair(g, m.Left, y, m.Width, L"RECEIVED FROM", Booking->Passenger);
			LinePair(g, m.Left, y, m.Width, L"BOOKING", Booking->Pnr + L"   " + Booking->FlightNumber);
			LinePair(g, m.Left, y, m.Width, L"PAYMENT", Booking->PaymentMethod + L"   " + Booking->PaymentRef + L"   " + Booking->PaymentStatus);
			y += 6;
			Row(g, m, y, L"Fare", Booking->Base.ToString(L"N2"));
			Row(g, m, y, L"Less discount", Booking->Discount.ToString(L"N2"));
			Row(g, m, y, L"Taxes (12%)", Booking->Taxes.ToString(L"N2"));
			Row(g, m, y, L"Passenger service charge", Booking->Fees.ToString(L"N2"));
			Pen^ pen = gcnew Pen(Gold(), 1.2f);
			g->DrawLine(pen, m.Left, y, m.Right, y);
			delete pen;
			y += 10;
			g->DrawString(L"Total", gcnew Font(L"Segoe UI", 12, FontStyle::Bold), gcnew SolidBrush(Navy()), (float)m.Left, (float)y);
			StringFormat^ right = gcnew StringFormat();
			right->Alignment = StringAlignment::Far;
			g->DrawString(L"PHP " + Booking->Total.ToString(L"N2"), gcnew Font(L"Segoe UI", 12, FontStyle::Bold), gcnew SolidBrush(Navy()), RectangleF((float)m.Left, (float)y, (float)m.Width, 24), right);
			delete right;
			Footer(g, m, L"Receipt status: " + Booking->ReceiptStatus + L"  ·  " + DateTime::Now.ToString(L"dd MMM yyyy HH:mm"));
			e->HasMorePages = false;
		}
	};

	ref class TablePrint {
	public:
		String^ Title;
		String^ Kicker;
		String^ Note;
		DataTable^ Table;
		bool Landscape;
		int Index;
		void Show() {
			Index = 0;
			PrintDocument^ doc = gcnew PrintDocument();
			doc->DocumentName = Title;
			doc->DefaultPageSettings->Landscape = Landscape;
			doc->PrintPage += gcnew PrintPageEventHandler(this, &TablePrint::Paint);
			PrintPreviewDialog^ preview = gcnew PrintPreviewDialog();
			preview->Document = doc;
			preview->Width = 1100;
			preview->Height = 760;
			preview->ShowDialog();
			delete preview;
		}
		void Paint(Object^, PrintPageEventArgs^ e) {
			Graphics^ g = e->Graphics;
			Rectangle m = e->MarginBounds;
			Header(g, m, Kicker, Title);
			int y = m.Top + 92;
			g->DrawString(Note, gcnew Font(L"Segoe UI", 8), gcnew SolidBrush(Muted()), (float)m.Left, (float)y);
			y += 22;
			int cols = Table->Columns->Count;
			if (cols == 0) { e->HasMorePages = false; return; }
			int colWidth = m.Width / cols;
			SolidBrush^ head = gcnew SolidBrush(Color::FromArgb(244, 236, 216));
			g->FillRectangle(head, m.Left, y, m.Width, 22);
			delete head;
			for (int c = 0; c < cols; c++) {
				g->DrawString(Table->Columns[c]->ColumnName, gcnew Font(L"Segoe UI", 7.5f, FontStyle::Bold), gcnew SolidBrush(Navy()), (float)m.Left + c * colWidth + 4, (float)y + 4);
			}
			y += 26;
			Font^ cell = gcnew Font(L"Segoe UI", 8);
			while (Index < Table->Rows->Count && y < m.Bottom - 48) {
				for (int c = 0; c < cols; c++) {
					Object^ value = Table->Rows[Index][c];
					String^ text = L"";
					if (value != nullptr && value != DBNull::Value) {
						if (value->GetType() == DateTime::typeid)
							text = Convert::ToDateTime(value).ToString(L"dd MMM HH:mm");
						else text = Convert::ToString(value);
					}
					g->DrawString(text, cell, gcnew SolidBrush(Ink()), RectangleF((float)m.Left + c * colWidth + 4, (float)y, (float)colWidth - 8, 18));
				}
				y += 18;
				Index++;
			}
			delete cell;
			Footer(g, m, L"Page item " + Index.ToString() + L" of " + Table->Rows->Count.ToString());
			e->HasMorePages = Index < Table->Rows->Count;
		}
	};

	void Reports::Ticket(BookingView^ booking) {
		if (booking == nullptr) return;
		PrepareQuestPdf();
		try {
			QuestPdfReports::ShowTicket(MapBooking(booking));
		}
		catch (Exception^ ex) {
			MessageBox::Show(L"QuestPDF could not open the e-ticket.\r\n\r\n" + ex->Message + L"\r\n\r\nUsing print preview instead.", L"AeroEase reports", MessageBoxButtons::OK, MessageBoxIcon::Warning);
			TicketPrint^ paper = gcnew TicketPrint();
			paper->Booking = booking;
			paper->Show();
		}
	}

	void Reports::Receipt(BookingView^ booking) {
		if (booking == nullptr) return;
		PrepareQuestPdf();
		try {
			QuestPdfReports::ShowReceipt(MapBooking(booking));
		}
		catch (Exception^ ex) {
			MessageBox::Show(L"QuestPDF could not open the receipt.\r\n\r\n" + ex->Message + L"\r\n\r\nUsing print preview instead.", L"AeroEase reports", MessageBoxButtons::OK, MessageBoxIcon::Warning);
			ReceiptPrint^ paper = gcnew ReceiptPrint();
			paper->Booking = booking;
			paper->Show();
		}
	}

	void Reports::ReservationRegister(Session^ user, DataTable^ rows, String^ filterNote) {
		TablePrint^ paper = gcnew TablePrint();
		paper->Kicker = L"RESERVATION REGISTER";
		paper->Title = user->FullName;
		paper->Note = filterNote;
		paper->Table = rows;
		paper->Landscape = true;
		paper->Show();
	}

	void Reports::Inventory(DateTime day, DataTable^ rows) {
		TablePrint^ paper = gcnew TablePrint();
		paper->Kicker = L"FLIGHT INVENTORY";
		paper->Title = day.ToString(L"dd MMMM yyyy");
		paper->Note = L"Open and booked seats for scheduled AeroEase services.";
		paper->Table = rows;
		paper->Landscape = true;
		paper->Show();
	}
}