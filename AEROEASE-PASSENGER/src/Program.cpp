#include "Database.h"
#include "LoginForm.h"
#include "MainForm.h"
#include "Reports.h"

#using <System.dll>
#using <System.Drawing.dll>
#using <System.Windows.Forms.dll>

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Windows::Forms;
	using namespace System::Drawing;
	using namespace System::IO;
	using namespace System::Text;
	using namespace System::Data;
	using namespace System::IO;
	using namespace System::Reflection;

	ref class AssemblyLoader {
	public:
		static Assembly^ Resolve(Object^, ResolveEventArgs^ args) {
			AssemblyName^ wanted = gcnew AssemblyName(args->Name);
			if (wanted->Name == L"System.Numerics.Vectors") {
				String^ path = Path::Combine(Application::StartupPath, L"System.Numerics.Vectors.dll");
				if (File::Exists(path)) {
					try { return Assembly::LoadFrom(path); }
					catch (Exception^) {}
				}
			}
			return nullptr;
		}
		static void Install() {
			AppDomain::CurrentDomain->AssemblyResolve += gcnew ResolveEventHandler(&Resolve);
		}
	};

	static void Step(StringBuilder^ log, String^ name, bool ok, String^ detail) {
		log->Append(ok ? L"OK   " : L"FAIL ");
		log->Append(name);
		if (!String::IsNullOrEmpty(detail)) {
			log->Append(L" | ");
			log->Append(detail);
		}
		log->AppendLine();
	}

	String^ RunFlow(Session^ juan) {
		StringBuilder^ log = gcnew StringBuilder();
		String^ error = nullptr;
		String^ backup = Path::Combine(Application::StartupPath, L"flow-backup.sql");
		bool saved = false;
		try {
		saved = Database::Backup(backup, error);
		Step(log, L"backup", saved, saved ? backup : error);

		Session^ bad = Database::Login(L"juan@aeroease.ph", L"wrong-password", error);
		Step(log, L"reject bad password", bad == nullptr, error);

		DataTable^ airports = Database::Airports();
		Step(log, L"airports", airports->Rows->Count >= 13, airports->Rows->Count.ToString());
		DataTable^ spots = Database::Destinations();
		Step(log, L"destinations", spots->Rows->Count >= 10, spots->Rows->Count.ToString());
		Decimal lowest = Database::LowestFare(L"MNL", L"MPH");
		Step(log, L"lowest fare", lowest == Decimal(2890), lowest.ToString());

		DateTime day = DateTime::Today.AddDays(1);
		DataTable^ found = Database::SearchFlights(L"MNL", L"MPH", day, L"Economy", L"Lowest fare");
		Step(log, L"search", found->Rows->Count > 0, found->Rows->Count.ToString() + L" flights");
		DataTable^ vipSearch = Database::SearchFlights(L"MNL", L"MPH", day, L"VIP", L"Departure");
		Step(log, L"vip search", vipSearch->Rows->Count > 0, vipSearch->Rows->Count.ToString());
		DataTable^ inventory = Database::Inventory(day);
		Step(log, L"inventory", inventory->Rows->Count > 0, inventory->Rows->Count.ToString());

		if (found->Rows->Count == 0) {
			Step(log, L"booking flow", false, L"No flight to book.");
		}
		else {
			int flightId = Convert::ToInt32(found->Rows[0][L"flight_id"]);
			FlightView^ flight = Database::LoadFlight(flightId);
			Step(log, L"flight details", flight != nullptr && flight->EcoLeft > 0, flight == nullptr ? L"missing" : flight->FlightNumber + L" eco " + flight->EcoLeft.ToString());

			DataTable^ mine = Database::MyBookings(juan->CustomerId, L"JL9K2Q", L"Confirmed");
			bool demoOk = false;
			if (mine->Rows->Count > 0) {
				BookingView^ demo = Database::LoadBooking(Convert::ToInt32(mine->Rows[0][L"reservation_id"]), juan->CustomerId);
				demoOk = demo != nullptr && demo->Pnr == L"JL9K2Q" && demo->Seat == L"4A" && demo->Total == Decimal::Parse(L"3421.80") && demo->Ticket->Length > 0;
				Step(log, L"demo ticket", demoOk, demo == nullptr ? L"missing" : demo->Passenger + L" " + demo->Seat + L" " + demo->Total.ToString());
			}
			else Step(log, L"demo ticket", false, L"JL9K2Q was not listed");

			String^ quoteError = nullptr;
			FareQuote^ quote = Database::Quote(Decimal(2890), L"Economy", L"AERO10", false, quoteError);
			FareQuote^ badQuote = Database::Quote(Decimal(2890), L"Economy", L"NOPE", false, quoteError);
			Step(log, L"promo AERO10", quote != nullptr && quote->Total == Decimal::Parse(L"3098.12"), quote == nullptr ? L"null" : quote->Total.ToString());
			Step(log, L"reject promo", badQuote == nullptr, quoteError);

			String^ email = L"flow" + DateTime::Now.ToString(L"HHmmss") + L"@aeroease.ph";
			bool created = Database::Register(L"Maria Santos", email, L"09181234567", L"AeroEase123", error);
			Step(log, L"register", created, created ? email : error);
			bool duplicate = Database::Register(L"Maria Santos", email, L"09181234567", L"AeroEase123", error);
			Step(log, L"reject duplicate", !duplicate, error);
			Session^ maria = Database::Login(email, L"AeroEase123", error);
			Step(log, L"new login", maria != nullptr, maria == nullptr ? error : maria->FullName);

			if (flight != nullptr && maria != nullptr) {
				int seatId = 0;
				String^ seatNo = L"";
				DataTable^ seats = Database::Seats(flight->FlightId);
				for each (DataRow^ row in seats->Rows) {
					String^ status = Convert::ToString(row[L"seat_status"])->Trim();
					String^ cabin = Convert::ToString(row[L"seat_class"])->Trim();
					if (status == L"Available" && cabin == L"Economy") {
						seatId = Convert::ToInt32(row[L"seat_id"]);
						seatNo = Convert::ToString(row[L"seat_number"])->Trim();
						break;
					}
				}
				Step(log, L"open seat", seatId > 0, seatNo);
				BookingDraft^ draft = gcnew BookingDraft();
				draft->Flight = flight;
				draft->SeatId = seatId;
				draft->SeatNumber = seatNo;
				draft->Cabin = L"Economy";
				draft->FirstName = L"Maria";
				draft->LastName = L"Santos";
				draft->Gender = L"Female";
				draft->Nationality = L"Filipino";
				draft->DocType = L"Passport";
				draft->DocNumber = L"P7654321";
				draft->Dob = DateTime(1996, 8, 2);
				draft->PayMethod = L"GCash";
				draft->PayHint = L"4567";
				draft->Promo = L"AERO10";
				draft->WantInsurance = false;
				draft->Fare = Database::Quote(flight->BaseFare, draft->Cabin, draft->Promo, false, error);
				bool locked = Database::LockSeat(flight->FlightId, seatId, maria->CustomerId, error);
				Step(log, L"lock seat", locked, locked ? seatNo : error);
				draft->Held = locked;
				Database::DeclinePayment(maria, draft, L"Gateway declined a card ending in 0000.");
				DataTable^ afterDecline = Database::Seats(flight->FlightId);
				bool released = false;
				for each (DataRow^ row in afterDecline->Rows) {
					if (Convert::ToInt32(row[L"seat_id"]) == seatId)
						released = Convert::ToString(row[L"seat_status"])->Trim() == L"Available";
				}
				Step(log, L"decline releases seat", released, seatNo);
				locked = Database::LockSeat(flight->FlightId, seatId, maria->CustomerId, error);
				draft->Held = locked;
				draft->PayMethod = L"GCash";
				int reservationId = locked ? Database::CompleteBooking(maria, draft, error) : 0;
				Step(log, L"pay and book", reservationId > 0, reservationId > 0 ? reservationId.ToString() : error);
				if (reservationId > 0) {
					BookingView^ ticket = Database::LoadBooking(reservationId, maria->CustomerId);
					bool ticketOk = ticket != nullptr && ticket->Passenger == L"Maria Santos" && ticket->Total == draft->Fare->Total && ticket->Receipt->Length > 0;
					Step(log, L"e-ticket", ticketOk, ticket == nullptr ? L"missing" : ticket->Pnr + L" " + ticket->Total.ToString() + L" " + ticket->Ticket);
					bool edited = Database::UpdatePassenger(maria->CustomerId, reservationId, L"Maria", L"Reyes", DateTime(1996, 8, 2), L"Female", L"Filipino", L"Passport", L"P7654321", error);
					BookingView^ changed = Database::LoadBooking(reservationId, maria->CustomerId);
					Step(log, L"update passenger", edited && changed != nullptr && changed->Passenger == L"Maria Reyes", edited ? (changed == nullptr ? L"missing" : changed->Passenger) : error);
					DataTable^ listed = Database::MyBookings(maria->CustomerId, L"Reyes", L"Confirmed");
					Step(log, L"filter trips", listed->Rows->Count == 1, listed->Rows->Count.ToString());
					bool archived = Database::ArchiveBooking(maria->CustomerId, reservationId, error);
					BookingView^ gone = Database::LoadBooking(reservationId, maria->CustomerId);
					Step(log, L"archive", archived && gone != nullptr && gone->Status == L"Archived" && gone->TicketStatus == L"Void", archived ? gone->Status + L" " + gone->TicketStatus : error);
				}
				bool profile = Database::UpdateProfile(maria, L"Maria Santos", L"09180001111", L"", error);
				Step(log, L"profile", profile && maria->Phone == L"09180001111", profile ? maria->Phone : error);
			}
		}

		DataTable^ audit = Database::RecentAudit(juan->Email);
		Step(log, L"audit", audit->Rows->Count > 0, audit->Rows->Count.ToString());

		String^ junk = Path::Combine(Application::StartupPath, L"flow-invalid.sql");
		File::WriteAllText(junk, L"SELECT 1;");
		bool rejected = !Database::Restore(junk, juan->Email, error);
		Step(log, L"reject bad restore", rejected, error);
		}
		catch (Exception^ ex) {
			Step(log, L"unexpected", false, ex->Message);
		}
		if (saved) {
			bool restored = Database::Restore(backup, juan->Email, error);
			Step(log, L"restore", restored, restored ? L"demo database returned" : error);
			Session^ again = Database::Login(L"juan@aeroease.ph", L"AeroEase123", error);
			DataTable^ still = nullptr;
			if (again != nullptr) still = Database::MyBookings(again->CustomerId, L"JL9K2Q", L"Confirmed");
			bool survived = still != nullptr && still->Rows->Count == 1;
			String^ survivedNote = L"JL9K2Q";
			if (again == nullptr) survivedNote = error;
			Step(log, L"demo survived restore", survived, survivedNote);
		}
		return log->ToString();
	}

	ref class BootForm : Form {
	public:
		BootForm() {
			FormBorderStyle = ::System::Windows::Forms::FormBorderStyle::None;
			StartPosition = FormStartPosition::CenterScreen;
			ClientSize = System::Drawing::Size(520, 210);
			BackColor = Color::FromArgb(21, 101, 192);
			Label^ mark = gcnew Label();
			mark->Text = L"AeroEase";
			mark->ForeColor = Color::White;
			mark->Font = gcnew System::Drawing::Font(L"Segoe UI", 26, FontStyle::Bold);
			mark->AutoSize = true;
			mark->Location = Point(40, 52);
			Label^ sub = gcnew Label();
			sub->Text = L"Opening your flights";
			sub->ForeColor = Color::White;
			sub->Font = gcnew System::Drawing::Font(L"Segoe UI", 11);
			sub->AutoSize = true;
			sub->Location = Point(44, 118);
			Controls->Add(mark);
			Controls->Add(sub);
		}
	};
}

using namespace AeroEasePassenger;
using namespace System;
using namespace System::Windows::Forms;
using namespace System::IO;

[STAThreadAttribute]
int main(array<String^>^ args) {
	AssemblyLoader::Install();
	Application::EnableVisualStyles();
	Application::SetCompatibleTextRenderingDefault(false);
	bool check = args != nullptr && args->Length > 0 && (args[0] == L"--check" || args[0] == L"--flow");
	bool flow = args != nullptr && args->Length > 0 && args[0] == L"--flow";
	BootForm^ boot = nullptr;
	try {
		if (!check) {
			boot = gcnew BootForm();
			boot->Show();
			Application::DoEvents();
		}
		Database::Initialize();
		if (check) {
			String^ error = nullptr;
			Session^ session = Database::Login(L"juan@aeroease.ph", L"AeroEase123", error);
			String^ line = Database::StatusLine();
			line += session == nullptr ? L" login=FAIL " + error : L" login=OK " + session->FullName;
			if (flow && session != nullptr) {
				line += L"\r\n--- rubric self-test (CRUD, search, backup/restore, security) ---\r\n";
				line += RunFlow(session);
			}
			File::WriteAllText(Path::Combine(Application::StartupPath, L"startup-check.txt"), line);
			return (session == nullptr || line->Contains(L"FAIL")) ? 2 : 0;
		}
	}
	catch (Exception^ ex) {
		if (boot != nullptr) boot->Close();
		if (check) {
			File::WriteAllText(Path::Combine(Application::StartupPath, L"startup-check.txt"), ex->ToString());
			return 1;
		}
		MessageBox::Show(L"AeroEase could not open MariaDB.\r\nStart MySQL in XAMPP, then open AeroEase again.\r\n\r\n" + ex->Message, L"AeroEase");
		return 1;
	}
	if (boot != nullptr) {
		boot->Close();
		delete boot;
	}

	try {
		try { Reports::PrepareQuestPdf(); } catch (Exception^) {}
		MainForm^ desk = gcnew MainForm(nullptr);
		desk->ShowDialog();
		delete desk;
	}
	catch (Exception^ ex) {
		MessageBox::Show(L"AeroEase closed unexpectedly while opening the home screen.\r\n\r\n" + ex->Message, L"AeroEase");
		return 1;
	}
	return 0;
}
