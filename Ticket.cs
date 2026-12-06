using System;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace AeroEase
{
    public static class Ticket
    {
        public static string GeneratePdf(BookingInfo b, PassengerInfo pax)
        {
            if (b == null || pax == null || !b.IsTicketReleased)
                throw new InvalidOperationException("Ticket can only be generated after administrator approval.");

            string safePax = string.Concat(pax.FullName.Where(c => char.IsLetterOrDigit(c) || c == '_'));
            string filePath = Path.Combine(
                PassengerStore.OutputFolder,
                "Ticket_" + b.PnrCode + "_" + pax.TicketNumber + "_" + safePax + ".pdf");

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(28);
                    page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor(Colors.Black));

                    page.Header().Background(Colors.Blue.Darken4).Padding(16).Row(row =>
                    {
                        row.RelativeItem().Column(col =>
                        {
                            col.Item().Text("AEROEASE BOARDING PASS / E-TICKET").FontSize(15).Bold().FontColor(Colors.White);
                            col.Item().Text(b.Flight.Airline + "  |  " + b.Flight.Aircraft).FontSize(9).FontColor(Colors.Amber.Accent2);
                        });
                        row.ConstantItem(170).AlignRight().Column(col =>
                        {
                            col.Item().Text("TICKET NO.").FontSize(8).Bold().FontColor(Colors.Grey.Lighten2);
                            col.Item().Text(pax.TicketNumber).FontSize(11).Bold().FontColor(Colors.Amber.Accent2);
                        });
                    });

                    page.Content().PaddingVertical(16).Column(col =>
                    {
                        col.Spacing(12);

                        col.Item().Border(1.5f).BorderColor(Colors.Amber.Darken2).Background(Colors.Amber.Lighten5).Padding(14).Column(routeCol =>
                        {
                            routeCol.Item().Text("PNR: " + b.PnrCode + "   |   STATUS: " + b.TicketStatus.ToUpper()).Bold().FontColor(Colors.Blue.Darken4);
                            routeCol.Item().PaddingTop(6).Text(b.Flight.Origin.Code + "  ->  " + b.Flight.Destination.Code).FontSize(22).Bold().FontColor(Colors.Blue.Darken4);
                            routeCol.Item().Text(
                                b.Flight.Origin.City + " (" + b.Flight.Origin.Name + ") to " +
                                b.Flight.Destination.City + " (" + b.Flight.Destination.Name + ")");
                        });

                        col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(14).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });

                            table.Cell().PaddingBottom(8).Text("PASSENGER NAME\n" + pax.FullName + " (" + pax.PassengerType + ")").Bold();
                            table.Cell().PaddingBottom(8).Text("FLIGHT NUMBER\n" + b.Flight.FlightNumber).Bold();

                            table.Cell().PaddingBottom(8).Text("DEPARTURE\n" + b.Flight.Departure.ToString("ddd, MMM dd, yyyy  hh:mm tt"));
                            table.Cell().PaddingBottom(8).Text("ARRIVAL\n" + b.Flight.Arrival.ToString("ddd, MMM dd, yyyy  hh:mm tt"));

                            string seat = pax.AssignedSeat != null
                                ? pax.AssignedSeat.SeatNumber + " (" + pax.AssignedSeat.SeatClass + ")"
                                : "Assigned at Check-In";

                            table.Cell().PaddingBottom(8).Text("SEAT NUMBER\n" + seat).Bold().FontColor(Colors.Blue.Darken4);
                            table.Cell().PaddingBottom(8).Text("BOARDING INFO\nGate opens 60 mins prior; closes 20 mins before departure.");

                            table.Cell().Text("IDENTIFICATION\n" + pax.DocumentType + ": " + pax.DocumentNumber);
                            table.Cell().Text("APPROVAL\n" + b.ReservationStatus + (string.IsNullOrWhiteSpace(b.ApprovedBy) ? "" : " by " + b.ApprovedBy));
                        });
                    });

                    page.Footer().AlignCenter().Text(
                        "Arrive at least 2 hours before departure and bring a valid ID.")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                });
            }).GeneratePdf(filePath);

            return filePath;
        }
    }
}