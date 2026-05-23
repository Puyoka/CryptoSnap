using CryptoSnap.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CryptoSnap.Export;

public class PdfExporter
{
    private static readonly string[] Headers =
        ["Coin", "Mennyiség", "USD Ár", "USD Érték", "HUF Érték"];

    static PdfExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task ExportAsync(Snapshot snapshot, string outputPath, CancellationToken cancellationToken = default)
    {
        BuildDocument(snapshot).GeneratePdf(outputPath);
        return Task.CompletedTask;
    }

    public Task ExportAsync(IReadOnlyList<Snapshot> snapshots, string outputPath, CancellationToken cancellationToken = default)
    {
        if (snapshots.Count == 0) return Task.CompletedTask;
        BuildDocument(snapshots[0]).GeneratePdf(outputPath);
        return Task.CompletedTask;
    }

    private static IDocument BuildDocument(Snapshot snapshot) =>
        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(2, Unit.Centimetre);

                page.Header().Column(col =>
                {
                    col.Item()
                       .Text("CryptoSnap Portfolio Report")
                       .Bold()
                       .FontSize(20);

                    col.Item()
                       .PaddingTop(4)
                       .Text($"{snapshot.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC  |  USD/HUF: {snapshot.UsdHufRate:F2}")
                       .FontSize(10)
                       .FontColor(Colors.Grey.Medium);
                });

                page.Content().PaddingTop(20).Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(50);  // Coin
                        c.RelativeColumn();    // Mennyiség
                        c.RelativeColumn();    // USD Ár
                        c.RelativeColumn();    // USD Érték
                        c.RelativeColumn();    // HUF Érték
                    });

                    table.Header(h =>
                    {
                        foreach (var label in Headers)
                        {
                            h.Cell()
                             .Background("#2E75B6")
                             .Padding(6)
                             .AlignCenter()
                             .Text(t =>
                             {
                                 t.DefaultTextStyle(s => s.Bold().FontColor("#FFFFFF"));
                                 t.Span(label);
                             });
                        }
                    });

                    var rowIndex = 0;
                    foreach (var entry in snapshot.Entries)
                    {
                        var bg = rowIndex++ % 2 == 0 ? "#FFFFFF" : "#EBF3FB";

                        table.Cell().Background(bg).Padding(6).Text(entry.Symbol);
                        table.Cell().Background(bg).Padding(6).AlignRight().Text($"{entry.Amount:F4}");
                        table.Cell().Background(bg).Padding(6).AlignRight().Text($"{entry.PriceUsd:N2}");
                        table.Cell().Background(bg).Padding(6).AlignRight().Text($"{entry.ValueUsd:N2}");
                        table.Cell().Background(bg).Padding(6).AlignRight().Text($"{entry.ValueHuf:N2}");
                    }

                    const string totalBg = "#D6E4F0";
                    table.Cell().Background(totalBg).Padding(6)
                         .Text(t => { t.DefaultTextStyle(s => s.Bold()); t.Span("TOTAL"); });
                    table.Cell().Background(totalBg).Padding(6).Text(string.Empty);
                    table.Cell().Background(totalBg).Padding(6).Text(string.Empty);
                    table.Cell().Background(totalBg).Padding(6).AlignRight()
                         .Text(t => { t.DefaultTextStyle(s => s.Bold()); t.Span($"{snapshot.TotalValueUsd:N2}"); });
                    table.Cell().Background(totalBg).Padding(6).AlignRight()
                         .Text(t => { t.DefaultTextStyle(s => s.Bold()); t.Span($"{snapshot.TotalValueHuf:N2}"); });
                });

                page.Footer()
                    .AlignCenter()
                    .Text($"Generálva: {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC")
                    .FontSize(8)
                    .FontColor(Colors.Grey.Medium);
            });
        });
}
