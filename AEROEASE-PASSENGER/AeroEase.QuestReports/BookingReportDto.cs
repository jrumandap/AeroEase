using System;

namespace AeroEase.QuestReports
{
    public sealed class BookingReportDto
    {
        public string Pnr { get; set; } = "";
        public string Passenger { get; set; } = "";
        public string FlightNumber { get; set; } = "";
        public string OriginCode { get; set; } = "";
        public string DestCode { get; set; } = "";
        public string OriginCity { get; set; } = "";
        public string DestCity { get; set; } = "";
        public DateTime Depart { get; set; }
        public DateTime Arrive { get; set; }
        public string Seat { get; set; } = "";
        public string Cabin { get; set; } = "";
        public string Ticket { get; set; } = "";
        public string TicketStatus { get; set; } = "";
        public string Document { get; set; } = "";
        public string Status { get; set; } = "";
        public string Receipt { get; set; } = "";
        public string ReceiptStatus { get; set; } = "";
        public string PaymentMethod { get; set; } = "";
        public string PaymentRef { get; set; } = "";
        public string PaymentStatus { get; set; } = "";
        public decimal Base { get; set; }
        public decimal Discount { get; set; }
        public decimal Taxes { get; set; }
        public decimal Fees { get; set; }
        public decimal Total { get; set; }
    }
}