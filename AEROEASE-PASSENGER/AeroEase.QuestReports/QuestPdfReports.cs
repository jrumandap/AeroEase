using System;
using System.Diagnostics;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace AeroEase.QuestReports
{
    public static class QuestPdfReports
    {
        static readonly Color Teal = Color.FromHex("#0097A7");
        static readonly Color TealDeep = Color.FromHex("#006978");
        static readonly Color Gold = Color.FromHex("#C9A96E");
        static readonly Color GoldPale = Color.FromHex("#F4ECD8");
        static readonly Color Ivory = Color.FromHex("#E8F8FA");
        static readonly Color Ink = Color.FromHex("#18202E");
        static readonly Color Muted = Color.FromHex("#66707D");
        static readonly Color Line = Color.FromHex("#D5E8EC");
        static readonly Color White = Colors.White;

        static QuestPdfReports()
        {
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static void Warmup()
        {
            _ = LicenseType.Community;
            QuestPDF.Settings.License = LicenseType.Community;
        }

        public static void ShowTicket(BookingReportDto booking)
        {
            if (booking == null) return;
            OpenPdf(CreateTicketDocument(booking), $"AeroEase_Ticket_{booking.Pnr}");
        }

        public static IDocument CreateTicketDocument(BookingReportDto booking)
        {
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(18);
                    page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(8).FontColor(Ink));
                    page.Content().AlignTop().Column(col =>
                    {
                        col.Spacing(5);
                        ComposeTicketHeader(col, booking.Pnr);
                        col.Item().Element(c => ComposeRouteCard(c, booking));
                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            ReceiptMetaCell(t, "Passenger", booking.Passenger);
                            ReceiptMetaCell(t, "Seat & cabin", booking.Seat + "  ·  " + booking.Cabin);
                            ReceiptMetaCell(t, "Ticket", booking.Ticket + "  ·  " + booking.TicketStatus);
                            ReceiptMetaCell(t, "Document", booking.Document);
                        });
                        col.Item().Element(c => StatusStrip(c,
                            $"Booking {booking.Status}  ·  Flight {booking.FlightNumber}", true));
                        col.Item().Background(Ivory).Border(1).BorderColor(Line).Padding(6)
                            .Text("E-ticket confirms your reservation. Fare is on your official receipt. Bring matching photo ID.")
                            .FontSize(7).FontColor(Muted);
                        col.Item().PaddingTop(6).AlignCenter()
                            .Text("AeroEase Passenger  ·  e-ticket  ·  " + DateTime.Now.ToString("dd MMM yyyy HH:mm"))
                            .FontSize(7).FontColor(Muted);
                    });
                });
            });
        }

        public static void ShowReceipt(BookingReportDto booking)
        {
            if (booking == null) return;
            OpenPdf(CreateReceiptDocument(booking), $"AeroEase_Receipt_{booking.Receipt}");
        }

        public static IDocument CreateReceiptDocument(BookingReportDto booking)
        {
            string payLine = $"{booking.PaymentMethod}  ·  {booking.PaymentRef}  ·  {booking.PaymentStatus}";
            return Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(18);
                    page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(8).FontColor(Ink));
                    page.Content().AlignTop().Column(col =>
                    {
                        col.Spacing(5);

                        col.Item().Height(48).Row(row =>
                        {
                            row.ConstantItem(5).Background(Gold);
                            row.RelativeItem().Background(Teal).Padding(8).Row(inner =>
                            {
                                var plane = AirplaneLogo();
                                if (plane != null)
                                    inner.ConstantItem(68).Height(32).Image(plane).FitArea();
                                inner.RelativeItem().PaddingLeft(6).AlignMiddle().Column(text =>
                                {
                                    text.Item().Text("AEROEASE  ·  OFFICIAL RECEIPT").FontSize(7).Bold().FontColor(White);
                                    text.Item().Text(booking.Receipt).FontSize(12).Bold().FontColor(GoldPale);
                                });
                            });
                        });

                        col.Item().Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn();
                                c.RelativeColumn();
                                c.RelativeColumn();
                            });
                            ReceiptMetaCell(t, "Received from", booking.Passenger);
                            ReceiptMetaCell(t, "Booking", booking.Pnr + "  ·  " + booking.FlightNumber);
                            ReceiptMetaCell(t, "Payment", payLine);
                        });

                        col.Item().Border(1).BorderColor(Line).Table(t =>
                        {
                            t.ColumnsDefinition(c =>
                            {
                                c.RelativeColumn(2);
                                c.RelativeColumn(1);
                            });
                            t.Header(h =>
                            {
                                h.Cell().Background(TealDeep).Padding(6)
                                    .Text("FARE BREAKDOWN").FontSize(7).Bold().FontColor(White);
                                h.Cell().Background(TealDeep).Padding(6).AlignRight()
                                    .Text("AMOUNT").FontSize(7).Bold().FontColor(White);
                            });
                            ReceiptAmountRow(t, "Base fare", booking.Base);
                            ReceiptAmountRow(t, "Less discount", booking.Discount);
                            ReceiptAmountRow(t, "Taxes (12%)", booking.Taxes);
                            ReceiptAmountRow(t, "Service charge", booking.Fees);
                            t.Cell().Background(TealDeep).Padding(6).Text("Total paid (PHP)").FontSize(8).Bold().FontColor(GoldPale);
                            t.Cell().Background(TealDeep).Padding(6).AlignRight()
                                .Text($"PHP {booking.Total:N2}").FontSize(12).Bold().FontColor(White);
                        });

                        col.Item().PaddingTop(4).AlignCenter()
                            .Text("Receipt status: " + booking.ReceiptStatus).FontSize(8).Bold().FontColor(TealDeep);

                        col.Item().PaddingTop(8).AlignCenter().Text(text =>
                        {
                            text.Span("AeroEase Passenger  ·  keep for your records  ·  system generated  ·  ")
                                .FontSize(7).FontColor(Muted);
                            text.Span(DateTime.Now.ToString("dd MMM yyyy HH:mm")).FontSize(7).FontColor(Muted);
                        });
                    });
                });
            });
        }

        static void ReceiptMetaCell(TableDescriptor table, string label, string value)
        {
            table.Cell().Border(1).BorderColor(Line).Padding(5).Column(col =>
            {
                col.Item().Text(label.ToUpper()).FontSize(6).Bold().FontColor(Muted);
                col.Item().PaddingTop(1).Text(value ?? "").FontSize(7).Bold().FontColor(Ink);
            });
        }

        static void ReceiptAmountRow(TableDescriptor table, string label, decimal amount)
        {
            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(4).PaddingHorizontal(8)
                .Text(label).FontSize(8);
            table.Cell().BorderBottom(1).BorderColor(Line).PaddingVertical(4).PaddingHorizontal(8).AlignRight()
                .Text(FormatPeso(amount)).FontSize(8);
        }

        static void PageFrame(PageDescriptor page, int margin)
        {
            page.Size(PageSizes.A4);
            page.Margin(margin);
            page.DefaultTextStyle(x => x.FontFamily("Lato").FontSize(10).FontColor(Ink));
            page.Background().Padding(2).Border(1).BorderColor(Line);
        }

        static Image LoadImageFromFolder(params string[] names)
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            foreach (string name in names)
            {
                string path = Path.Combine(root, "image", name);
                if (File.Exists(path))
                    return Image.FromFile(path);
            }
            return null;
        }

        static Image AirplaneLogo()
        {
            return LoadImageFromFolder("aeroease-airplane.png", "aeroease-airplane.jpg");
        }

        static Image BrandLogo()
        {
            var plane = AirplaneLogo();
            if (plane != null) return plane;
            return LoadImageFromFolder("aeroease-logo.png", "aeroease-logo.jpg");
        }

        static void ComposeTicketHeader(ColumnDescriptor col, string pnr)
        {
            var logo = AirplaneLogo() ?? BrandLogo();
            col.Item().Row(row =>
            {
                row.ConstantItem(5).Background(Gold);
                row.RelativeItem().Background(Teal).Padding(8).Row(inner =>
                {
                    if (logo != null)
                        inner.ConstantItem(72).Height(34).Image(logo).FitArea();
                    inner.RelativeItem().PaddingLeft(8).AlignMiddle().Column(brand =>
                    {
                        brand.Item().Text("AEROEASE  ·  E-TICKET").FontSize(8).Bold().FontColor(White);
                        brand.Item().Text(pnr).FontSize(16).Bold().FontColor(GoldPale);
                        brand.Item().Text("Present at check-in with valid photo ID.").FontSize(7).FontColor(GoldPale);
                    });
                });
            });
            col.Item().PaddingTop(6).LineHorizontal(1).LineColor(Gold);
        }

        static void ComposeRouteCard(IContainer container, BookingReportDto booking)
        {
            container.Border(1).BorderColor(Line).Background(White).Column(col =>
            {
                col.Item().Background(Ivory).Padding(6).Text("ITINERARY").FontSize(7).Bold().FontColor(TealDeep);
                col.Item().Padding(8).Row(row =>
                {
                    row.RelativeItem().Column(dep =>
                    {
                        dep.Item().Text(booking.OriginCode).FontSize(18).Bold().FontColor(Teal);
                        dep.Item().Text(booking.OriginCity).FontSize(9).FontColor(Ink);
                        dep.Item().PaddingTop(4).Text($"{booking.Depart:ddd, dd MMM yyyy}  {booking.Depart:HH:mm}").FontSize(9).FontColor(Muted);
                    });
                    row.ConstantItem(64).AlignCenter().AlignMiddle().Column(mid =>
                    {
                        mid.Item().AlignCenter().Text("▶").FontSize(11).FontColor(Gold);
                        mid.Item().AlignCenter().Text(booking.FlightNumber).FontSize(8).Bold().FontColor(TealDeep);
                    });
                    row.RelativeItem().AlignRight().Column(arr =>
                    {
                        arr.Item().AlignRight().Text(booking.DestCode).FontSize(18).Bold().FontColor(Teal);
                        arr.Item().AlignRight().Text(booking.DestCity).FontSize(9).FontColor(Ink);
                        arr.Item().PaddingTop(4).AlignRight().Text($"{booking.Arrive:ddd, dd MMM yyyy}  {booking.Arrive:HH:mm}").FontSize(9).FontColor(Muted);
                    });
                });
            });
        }

        static void FareLine(ColumnDescriptor col, string label, decimal amount, bool compact = false, bool emphasis = false)
        {
            int pad = compact ? 4 : 5;
            col.Item().PaddingVertical(pad).BorderBottom(1).BorderColor(Line).Row(row =>
            {
                row.RelativeItem().Text(label).FontSize(compact ? 9 : 10).FontColor(emphasis ? TealDeep : Ink);
                var amt = row.ConstantItem(110).AlignRight().Text(FormatPeso(amount)).FontSize(compact ? 9 : 10);
                if (emphasis && amount > 0) amt.Bold();
                amt.FontColor(emphasis && amount > 0 ? Teal : Ink);
            });
        }

        static string FormatPeso(decimal amount)
        {
            if (amount < 0) return $"-PHP {Math.Abs(amount):N2}";
            return $"PHP {amount:N2}";
        }

        static void InfoCard(IContainer container, string label, string value, bool compact)
        {
            int pad = compact ? 8 : 12;
            container.Border(1).BorderColor(Line).Background(White).Padding(pad).Column(col =>
            {
                col.Item().Text(label.ToUpper()).FontSize(7).Bold().FontColor(Muted);
                col.Item().PaddingTop(compact ? 4 : 6).Text(value ?? "")
                    .FontSize(compact ? 9 : 11).Bold().FontColor(Ink).LineHeight(1.2f);
            });
        }

        static void StatusStrip(IContainer container, string text, bool compact)
        {
            int pad = compact ? 8 : 10;
            container.Background(GoldPale).Border(1).BorderColor(Gold).Padding(pad)
                .AlignCenter().Text(text).FontSize(8).Bold().FontColor(TealDeep);
        }

        static void ComposeFooter(ColumnDescriptor col, string note)
        {
            col.Item().PaddingTop(12).BorderTop(1).BorderColor(Line).PaddingTop(6)
                .Text(note).FontSize(7).FontColor(Muted);
        }

        static void OpenPdf(IDocument document, string fileStem)
        {
            string safe = string.Join("_", (fileStem ?? "report").Split(Path.GetInvalidFileNameChars()));
            string path = Path.Combine(Path.GetTempPath(), safe + ".pdf");
            document.GeneratePdf(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
    }
}