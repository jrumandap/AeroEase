using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AeroEase
{
    public static class Ticket
    {
        private const int MaxPassengersPerDocument = 15;

        private static readonly string Navy = "#092653";
        private static readonly string Blue = "#1554A5";
        private static readonly string Gold = "#F5B51B";
        private static readonly string LightBlue = "#EAF3FF";
        private static readonly string Dark = "#14233D";
        private static readonly string Gray = "#64748B";
        private static readonly string BorderColor = "#D7E3F3";

        public static string GeneratePdf(BookingInfo b, PassengerInfo pax)
        {
            if (b == null || pax == null || !b.IsTicketReleased)
            {
                throw new InvalidOperationException(
                    "Ticket can only be generated after administrator approval.");
            }

            return GenerateBatchPdf(b, new List<PassengerInfo> { pax });
        }

        // One PDF for the whole booking: one ticket page per passenger.
        // 4 reserved passengers = 4 ticket pages in the same file.
        public static string GenerateForBooking(BookingInfo b)
        {
            if (b == null || !b.IsTicketReleased)
            {
                throw new InvalidOperationException(
                    "Ticket can only be generated after administrator approval.");
            }

            if (b.Passengers == null || b.Passengers.Count == 0)
            {
                throw new ArgumentException(
                    "At least one passenger is required to generate a ticket.");
            }

            string dateTag = DateTime.Now.ToString("yyMMdd");
            for (int i = 0; i < b.Passengers.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(b.Passengers[i].TicketNumber))
                {
                    b.Passengers[i].TicketNumber = "TKT-" + dateTag + "-" +
                        b.ReservationId.ToString("D3") + "-" + (i + 1).ToString("D2");
                }
            }

            string path = GenerateBatchPdf(b, b.Passengers);
            foreach (PassengerInfo p in b.Passengers)
            {
                p.TicketPdfPath = path;
            }

            return path;
        }

        public static string GenerateBatchPdf(
            BookingInfo b,
            IEnumerable<PassengerInfo> passengers)
        {
            if (b == null || !b.IsTicketReleased)
            {
                throw new InvalidOperationException(
                    "Ticket can only be generated after administrator approval.");
            }

            List<PassengerInfo> paxList = passengers?
                .Where(p => p != null)
                .ToList() ?? new List<PassengerInfo>();

            if (paxList.Count == 0)
            {
                throw new ArgumentException(
                    "At least one passenger is required to generate a ticket.");
            }

            if (paxList.Count > MaxPassengersPerDocument)
            {
                throw new InvalidOperationException(
                    "Maximum of " + MaxPassengersPerDocument +
                    " passengers is allowed per ticket document.");
            }

            Directory.CreateDirectory(PassengerStore.OutputFolder);

            string fileName = paxList.Count == 1
                ? "Ticket_" + b.PnrCode + "_" +
                  paxList[0].TicketNumber + "_" +
                  SanitizeFileName(paxList[0].FullName) + ".pdf"
                : "Tickets_" + b.PnrCode + "_" +
                  paxList.Count + "pax.pdf";

            string filePath = EnsureWritable(
                Path.Combine(PassengerStore.OutputFolder, fileName));

            string approval = b.ReservationStatus +
                (string.IsNullOrWhiteSpace(b.ApprovedBy)
                    ? ""
                    : " by " + b.ApprovedBy);

            Document.Create(container =>
            {
                for (int paxIndex = 0; paxIndex < paxList.Count; paxIndex++)
                {
                    PassengerInfo pax = paxList[paxIndex];
                    int paxNo = paxIndex + 1;
                    int paxTotal = paxList.Count;
                    string passengerName = pax.FullName;

                    string seat = pax.AssignedSeat != null
                        ? pax.AssignedSeat.SeatNumber + " (" +
                          pax.AssignedSeat.SeatClass + ")"
                        : "Assigned at Check-In";

                    container.Page(page =>
                    {
                        page.Size(PageSizes.A4.Landscape());
                        page.Margin(18);
                        page.PageColor(Colors.White);

                        page.DefaultTextStyle(x =>
                            x.FontFamily("Lato")
                             .FontSize(10)
                             .FontColor(Dark));

                        page.Header()
                            .Background(Navy)
                            .Padding(14)
                            .Row(row =>
                            {
                                row.RelativeItem().Column(col =>
                                {
                                    col.Item()
                                        .Text("AEROEASE AIRLINES")
                                        .FontSize(21)
                                        .Bold()
                                        .FontColor(Colors.White);

                                    col.Item()
                                        .Text("EVERY FLIGHT, A BETTER EXPERIENCE")
                                        .FontSize(8)
                                        .SemiBold()
                                        .FontColor(Gold);
                                });

                                row.ConstantItem(180)
                                    .AlignRight()
                                    .Column(col =>
                                    {
                                        col.Item()
                                            .AlignRight()
                                            .Text("AIRLINE E-TICKET")
                                            .FontSize(16)
                                            .Bold()
                                            .FontColor(Colors.White);

                                        col.Item()
                                            .AlignRight()
                                            .Text("BOARDING PASS")
                                            .FontSize(9)
                                            .FontColor(Gold);
                                    });

                                row.ConstantItem(190)
                                    .AlignRight()
                                    .Column(col =>
                                    {
                                        col.Item()
                                            .AlignRight()
                                            .Text("TICKET NUMBER")
                                            .FontSize(8)
                                            .Bold()
                                            .FontColor(Colors.Grey.Lighten2);

                                        col.Item()
                                            .AlignRight()
                                            .Background(Gold)
                                            .Padding(6)
                                            .Text(pax.TicketNumber)
                                            .FontSize(11)
                                            .Bold()
                                            .FontColor(Navy);

                                        col.Item()
                                            .AlignRight()
                                            .PaddingTop(2)
                                            .Text("PASSENGER " + paxNo + " OF " + paxTotal)
                                            .FontSize(8)
                                            .Bold()
                                            .FontColor(Colors.Grey.Lighten2);
                                    });
                            });

                        page.Content()
                            .PaddingTop(10)
                            .Column(col =>
                            {
                                col.Spacing(9);

                                col.Item()
                                    .Background(LightBlue)
                                    .BorderLeft(5)
                                    .BorderColor(Gold)
                                    .Padding(10)
                                    .Row(row =>
                                    {
                                        row.RelativeItem()
                                            .Column(info =>
                                            {
                                                info.Item()
                                                    .Text("BOOKING REFERENCE")
                                                    .FontSize(8)
                                                    .Bold()
                                                    .FontColor(Gray);

                                                info.Item()
                                                    .Text("PNR: " + b.PnrCode)
                                                    .FontSize(12)
                                                    .Bold()
                                                    .FontColor(Navy);
                                            });

                                        row.RelativeItem()
                                            .AlignRight()
                                            .Column(info =>
                                            {
                                                info.Item()
                                                    .AlignRight()
                                                    .Text("TICKET STATUS")
                                                    .FontSize(8)
                                                    .Bold()
                                                    .FontColor(Gray);

                                                info.Item()
                                                    .AlignRight()
                                                    .Text(b.TicketStatus.ToUpper())
                                                    .FontSize(12)
                                                    .Bold()
                                                    .FontColor(Blue);
                                            });
                                    });

                                col.Item()
                                    .Border(1)
                                    .BorderColor(BorderColor)
                                    .Background("#F8FBFF")
                                    .Padding(12)
                                    .Row(row =>
                                    {
                                        row.RelativeItem(3)
                                            .Column(origin =>
                                            {
                                                origin.Item()
                                                    .Text(b.Flight.Origin.Code)
                                                    .FontSize(28)
                                                    .Bold()
                                                    .FontColor(Navy);

                                                origin.Item()
                                                    .Text(b.Flight.Origin.City.ToUpper())
                                                    .FontSize(11)
                                                    .Bold()
                                                    .FontColor(Blue);

                                                origin.Item()
                                                    .Text(b.Flight.Origin.Name)
                                                    .FontSize(8)
                                                    .FontColor(Gray);
                                            });

                                        row.RelativeItem(2)
                                            .AlignCenter()
                                            .AlignMiddle()
                                            .Column(route =>
                                            {
                                                route.Item()
                                                    .AlignCenter()
                                                    .Text("FLIGHT")
                                                    .FontSize(15)
                                                    .Bold()
                                                    .FontColor(Gold);

                                                route.Item()
                                                    .AlignCenter()
                                                    .Text("DIRECT ROUTE")
                                                    .FontSize(8)
                                                    .Bold()
                                                    .FontColor(Gray);
                                            });

                                        row.RelativeItem(3)
                                            .Column(destination =>
                                            {
                                                destination.Item()
                                                    .AlignRight()
                                                    .Text(b.Flight.Destination.Code)
                                                    .FontSize(28)
                                                    .Bold()
                                                    .FontColor(Navy);

                                                destination.Item()
                                                    .AlignRight()
                                                    .Text(b.Flight.Destination.City.ToUpper())
                                                    .FontSize(11)
                                                    .Bold()
                                                    .FontColor(Blue);

                                                destination.Item()
                                                    .AlignRight()
                                                    .Text(b.Flight.Destination.Name)
                                                    .FontSize(8)
                                                    .FontColor(Gray);
                                            });
                                    });

                                col.Item()
                                    .Border(1)
                                    .BorderColor(BorderColor)
                                    .Padding(12)
                                    .Row(row =>
                                    {
                                        row.RelativeItem()
                                            .Column(left =>
                                            {
                                                left.Spacing(8);

                                                left.Item()
                                                    .Text("PASSENGER INFORMATION")
                                                    .FontSize(10)
                                                    .Bold()
                                                    .FontColor(Navy);

                                                left.Item()
                                                    .LineHorizontal(1)
                                                    .LineColor(BorderColor);

                                                left.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("PASSENGER NAME")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(passengerName)
                                                            .FontSize(14)
                                                            .Bold()
                                                            .FontColor(Dark);
                                                    });

                                                left.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("DEPARTURE")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(b.Flight.Departure.ToString(
                                                                "ddd, MMM dd, yyyy  hh:mm tt"))
                                                            .FontSize(10)
                                                            .Bold();
                                                    });

                                                left.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("SEAT NUMBER")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(seat)
                                                            .FontSize(11)
                                                            .Bold()
                                                            .FontColor(Blue);
                                                    });

                                                left.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("IDENTIFICATION")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(pax.DocumentType + ": " +
                                                                  pax.DocumentNumber)
                                                            .FontSize(10);
                                                    });
                                            });

                                        row.ConstantItem(1)
                                            .Background(BorderColor);

                                        row.RelativeItem()
                                            .PaddingLeft(16)
                                            .Column(right =>
                                            {
                                                right.Spacing(8);

                                                right.Item()
                                                    .Text("FLIGHT INFORMATION")
                                                    .FontSize(10)
                                                    .Bold()
                                                    .FontColor(Navy);

                                                right.Item()
                                                    .LineHorizontal(1)
                                                    .LineColor(BorderColor);

                                                right.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("FLIGHT NUMBER")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(b.Flight.FlightNumber)
                                                            .FontSize(14)
                                                            .Bold()
                                                            .FontColor(Navy);
                                                    });

                                                right.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("ARRIVAL")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(b.Flight.Arrival.ToString(
                                                                "ddd, MMM dd, yyyy  hh:mm tt"))
                                                            .FontSize(10)
                                                            .Bold();
                                                    });

                                                right.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("BOARDING INFORMATION")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(
                                                                "Gate opens 60 minutes prior " +
                                                                "to departure. Boarding closes " +
                                                                "20 minutes before departure.")
                                                            .FontSize(9);
                                                    });

                                                right.Item()
                                                    .Column(field =>
                                                    {
                                                        field.Item()
                                                            .Text("APPROVAL STATUS")
                                                            .FontSize(8)
                                                            .Bold()
                                                            .FontColor(Gray);

                                                        field.Item()
                                                            .Text(approval)
                                                            .FontSize(10)
                                                            .Bold()
                                                            .FontColor(Blue);
                                                    });
                                            });
                                    });
                            });

                        page.Footer()
                            .PaddingTop(8)
                            .Background(Navy)
                            .Padding(10)
                            .Row(row =>
                            {
                                row.RelativeItem()
                                    .Column(footer =>
                                    {
                                        footer.Item()
                                            .Text("AEROEASE AIRLINES")
                                            .FontSize(10)
                                            .Bold()
                                            .FontColor(Colors.White);

                                        footer.Item()
                                            .Text("Every Flight, A Better Experience")
                                            .FontSize(8)
                                            .FontColor(Gold);
                                    });

                                row.RelativeItem()
                                    .AlignRight()
                                    .AlignMiddle()
                                    .Text("THANK YOU FOR FLYING WITH AEROEASE")
                                    .FontSize(8)
                                    .Bold()
                                    .FontColor(Colors.White);
                            });
                    });
                }
            }).GeneratePdf(filePath);

            return filePath;
        }

        // If the PDF is still open in a viewer, write to a new file name instead of crashing.
        private static string EnsureWritable(string path)
        {
            if (!File.Exists(path)) return path;

            try
            {
                using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                }
                return path;
            }
            catch (IOException)
            {
                return Path.Combine(
                    Path.GetDirectoryName(path),
                    Path.GetFileNameWithoutExtension(path) + "_" +
                    DateTime.Now.ToString("HHmmss") + ".pdf");
            }
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return "Passenger";
            }

            return string.Concat(name.Where(c =>
                char.IsLetterOrDigit(c) || c == '_'));
        }
    }
}