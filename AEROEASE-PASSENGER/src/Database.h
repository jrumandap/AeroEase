#pragma once
#include "Models.h"

namespace AeroEasePassenger {

	using namespace System;
	using namespace System::Data;

	ref class Database abstract sealed {
	public:
		static String^ AppConnectionString();
		static void Initialize();
		static String^ StatusLine();
		static String^ Friendly(Exception^ ex);
		static void Audit(String^ actor, String^ action, String^ entity, String^ entityId, String^ details);

		static bool Register(String^ fullName, String^ email, String^ phone, String^ password, String^% error);
		static Session^ Login(String^ email, String^ password, String^% error);
		static bool UpdateProfile(Session^ session, String^ fullName, String^ phone, String^ newPassword, String^% error);

		static DataTable^ Airports();
		static DataTable^ Destinations();
		static DestinationSpot^ FindDestination(String^ title, String^ toCode, String^ fromCode);
		static Decimal LowestFare(String^ fromCode, String^ toCode);
		static DataTable^ SearchFlights(String^ fromCode, String^ toCode, DateTime day, String^ cabin, String^ sort);
		static FlightView^ LoadFlight(int flightId);
		static DataTable^ Seats(int flightId);
		static FareQuote^ Quote(Decimal economyBase, String^ cabin, String^ promo, bool insurance, String^% error);
		static String^ CabinLabel(String^ cabin);
		static String^ CabinPerks(String^ cabin);

		static bool LockSeat(int flightId, int seatId, int customerId, String^% error);
		static void ReleaseSeat(int seatId, int customerId);
		static int CompleteBooking(Session^ session, BookingDraft^ draft, String^% error);
		static void DeclinePayment(Session^ session, BookingDraft^ draft, String^ reason);

		static DataTable^ MyBookings(int customerId, String^ query, String^ status);
		static BookingView^ LoadBooking(int reservationId, int customerId);
		static bool UpdatePassenger(int customerId, int reservationId, String^ first, String^ last, DateTime dob, String^ gender, String^ nationality, String^ docType, String^ docNumber, String^% error);
		static bool ArchiveBooking(int customerId, int reservationId, String^% error);
		static bool CheckIn(int customerId, int reservationId, String^ actorEmail, String^% error);
		static DataTable^ Inventory(DateTime day);
		static DataTable^ RecentAudit(String^ email);

		static bool Backup(String^ path, String^% error);
		static bool Restore(String^ path, String^ actor, String^% error);
	};
}
