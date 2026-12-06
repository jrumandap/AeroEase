using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace AeroEase
{
    public static class Receipt
    {
        public static string GeneratePdf(BookingInfo b)
        {
            string filePath = Path.Combine(
                PassengerStore.OutputFolder,
                "Receipt_" + b.ReceiptNumber + "_" + b.PnrCode + ".pdf");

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
                            col.Item().Text("AEROEASE AIRLINES").FontSize(18).Bold().FontColor(Colors.White);
                            col.Item().Text("Official Payment Receipt").FontSize(9).FontColor(Colors.Amber.Accent2);
                        });
                        row.ConstantItem(180).AlignRight().Column(col =>
                        {
                            col.Item().Text("RECEIPT NO.").FontSize(8).Bold().FontColor(Colors.Grey.Lighten2);
                            col.Item().Text(b.ReceiptNumber).FontSize(12).Bold().FontColor(Colors.Amber.Accent2);
                        });
                    });

                    page.Content().PaddingVertical(14).Column(col =>
                    {
                        col.Spacing(10);

                        col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(12).Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });

                            table.Cell().Text("Booking Reference (PNR): " + b.PnrCode).Bold();
                            table.Cell().AlignRight().Text("Payment Date: " + b.PaidAt.ToString("MMM dd, yyyy hh:mm tt"));

                            table.Cell().Text("Reservation Status: " + b.ReservationStatus).Bold().FontColor(Colors.Orange.Darken2);
                            table.Cell().AlignRight().Text("Payment Status: " + b.PaymentStatus).Bold();

                            table.Cell().Text("Payment Method: " + b.PaymentMethod);
                            table.Cell().AlignRight().Text("Reference No.: " + b.PaymentReference);

                            table.Cell().ColumnSpan(2).PaddingTop(4).Text(
                                "Flight: " + b.Flight.FlightNumber + " (" + b.Flight.Airline + ")  |  " +
                                b.Flight.Origin.Code + " (" + b.Flight.Origin.City + ") -> " +
                                b.Flight.Destination.Code + " (" + b.Flight.Destination.City + ")  |  " +
                                b.Flight.Departure.ToString("MMM dd, yyyy hh:mm tt"));
                        });

                        col.Item().Text("PASSENGERS COVERED").Bold().FontColor(Colors.Blue.Darken4);
                        col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(paxCol =>
                        {
                            paxCol.Spacing(4);
                            foreach (PassengerInfo p in b.Passengers)
                            {
                                string seat = p.AssignedSeat != null ? p.AssignedSeat.SeatNumber : "Unassigned";
                                paxCol.Item().Text(
                                    p.FullName + " (" + p.PassengerType + ")  -  Seat " + seat + "  -  " + p.AppliedDiscountLabel);
                            }
                        });

                        col.Item().Text("FARE & PAYMENT BREAKDOWN").Bold().FontColor(Colors.Blue.Darken4);
                        col.Item().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(12).Column(fareCol =>
                        {
                            fareCol.Spacing(5);
                            AddLine(fareCol, "Base Fare", PassengerStore.Money(b.Fare.BaseAmount));
                            if (b.Fare.SeatUpgradeFees > 0)
                                AddLine(fareCol, "Seat Fees", PassengerStore.Money(b.Fare.SeatUpgradeFees));
                            AddLine(fareCol, "Child Discount", "-" + PassengerStore.Money(b.Fare.ChildDiscount));
                            AddLine(fareCol, "Senior Citizen Discount", "-" + PassengerStore.Money(b.Fare.SeniorDiscount));
                            AddLine(fareCol, "PWD Discount", "-" + PassengerStore.Money(b.Fare.PwdDiscount));
                            if (b.Fare.PromoDiscount > 0)
                                AddLine(fareCol, "Promo Discount", "-" + PassengerStore.Money(b.Fare.PromoDiscount));
                            AddLine(fareCol, "Taxes (" + (PassengerStore.TaxRate * 100).ToString("0") + "%)", PassengerStore.Money(b.Fare.Taxes));
                            AddLine(fareCol, "Service Fees", PassengerStore.Money(b.Fare.Fees));

                            fareCol.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                            fareCol.Item().Row(r =>
                            {
                                r.RelativeItem().Text("TOTAL AMOUNT PAID").FontSize(12).Bold().FontColor(Colors.Blue.Darken4);
                                r.ConstantItem(150).AlignRight().Text(PassengerStore.Money(b.Fare.Total)).FontSize(12).Bold().FontColor(Colors.Blue.Darken4);
                            });
                        });
                    });

                    page.Footer().AlignCenter().Text(
                        "Payment receipt only. Official flight tickets are issued after Administrator approval.")
                        .FontSize(8).FontColor(Colors.Grey.Darken1);
                });
            }).GeneratePdf(filePath);

            return filePath;
        }

        private static void AddLine(ColumnDescriptor col, string label, string amount)
        {
            col.Item().Row(r =>
            {
                r.RelativeItem().Text(label);
                r.ConstantItem(150).AlignRight().Text(amount).SemiBold();
            });
        }
    }
}