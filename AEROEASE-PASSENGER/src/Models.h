#pragma once
#include "Assemblies.h"

namespace AeroEasePassenger {

	using namespace System;

	ref class Session {
	public:
		int CustomerId;
		String^ FullName;
		String^ Email;
		String^ Phone;
	};

	ref class AirportItem {
	public:
		String^ Code;
		String^ City;
		String^ Name;
		String^ Label;
		virtual String^ ToString() override { return Label; }
	};

	ref class DestinationSpot {
	public:
		String^ Title;
		String^ Region;
		String^ Blurb;
		String^ Highlights;
		String^ ImageFile;
		String^ FromCode;
		String^ ToCode;
	};

	ref class FareQuote {
	public:
		Decimal Base;
		Decimal Taxes;
		Decimal Fees;
		Decimal Discount;
		Decimal Insurance;
		Decimal Total;
		String^ Note;
	};

	ref class FlightView {
	public:
		int FlightId;
		String^ FlightNumber;
		String^ OriginCode;
		String^ OriginCity;
		String^ OriginName;
		String^ DestCode;
		String^ DestCity;
		String^ DestName;
		String^ Title;
		String^ Blurb;
		String^ ImageFile;
		DateTime Depart;
		DateTime Arrive;
		Decimal BaseFare;
		String^ Aircraft;
		String^ Registration;
		String^ Status;
		int EcoLeft;
		int PrefLeft;
		int VipLeft;
	};

	ref class BookingDraft {
	public:
		FlightView^ Flight;
		int SeatId;
		String^ SeatNumber;
		String^ Cabin;
		bool Held;
		FareQuote^ Fare;
		String^ FirstName;
		String^ LastName;
		String^ Gender;
		String^ Nationality;
		String^ DocType;
		String^ DocNumber;
		DateTime Dob;
		String^ PayMethod;
		String^ Promo;
		String^ PayHint;
		bool WantInsurance;
	};

	ref class BookingView {
	public:
		int ReservationId;
		String^ Pnr;
		String^ Status;
		DateTime BookedAt;
		String^ FlightNumber;
		String^ OriginCode;
		String^ OriginCity;
		String^ DestCode;
		String^ DestCity;
		DateTime Depart;
		DateTime Arrive;
		String^ Seat;
		String^ Cabin;
		String^ Passenger;
		String^ Gender;
		String^ Nationality;
		DateTime Dob;
		String^ Document;
		String^ Ticket;
		String^ TicketStatus;
		String^ Receipt;
		String^ ReceiptStatus;
		String^ PaymentMethod;
		String^ PaymentStatus;
		String^ PaymentRef;
		Decimal Base;
		Decimal Taxes;
		Decimal Fees;
		Decimal Discount;
		Decimal Total;
		Decimal InsurancePremium;
		String^ InsurancePlan;
		String^ CabinPerks;
		String^ Email;
		bool CanEdit;
	};

	ref class SeatInfo {
	public:
		int SeatId;
		String^ Number;
		String^ Cabin;
		String^ Status;
		int LockedBy;
	};
}
