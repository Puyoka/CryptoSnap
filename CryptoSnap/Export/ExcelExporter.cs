using ClosedXML.Excel;
using CryptoSnap.Models;

namespace CryptoSnap.Export;

public class ExcelExporter
{
    private static readonly string[] Headers =
        ["Coin", "Mennyiség", "USD Ár", "USD Érték", "HUF Érték"];

    public Task ExportAsync(Snapshot snapshot, string outputPath, CancellationToken cancellationToken = default)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Snapshot");

        WriteHeaders(ws);
        WriteEntries(ws, snapshot.Entries);
        WriteTotals(ws, snapshot);

        ws.Columns().AdjustToContents();
        wb.SaveAs(outputPath);

        return Task.CompletedTask;
    }

    public Task ExportAsync(IReadOnlyList<Snapshot> snapshots, string outputPath, CancellationToken cancellationToken = default)
    {
        using var wb = new XLWorkbook();

        foreach (var snapshot in snapshots)
        {
            var ws = wb.Worksheets.Add($"#{snapshot.Id} {snapshot.CreatedAt:yyyy-MM-dd}");
            WriteHeaders(ws);
            WriteEntries(ws, snapshot.Entries);
            WriteTotals(ws, snapshot);
            ws.Columns().AdjustToContents();
        }

        wb.SaveAs(outputPath);
        return Task.CompletedTask;
    }

    private static void WriteHeaders(IXLWorksheet ws)
    {
        for (var col = 0; col < Headers.Length; col++)
        {
            var cell = ws.Cell(1, col + 1);
            cell.Value = Headers[col];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#2E75B6");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
    }

    private static void WriteEntries(IXLWorksheet ws, IEnumerable<PortfolioEntry> entries)
    {
        var row = 2;
        foreach (var e in entries)
        {
            ws.Cell(row, 1).Value = e.Symbol;
            ws.Cell(row, 2).Value = (double)e.Amount;
            ws.Cell(row, 3).Value = (double)e.PriceUsd;
            ws.Cell(row, 4).Value = (double)e.ValueUsd;
            ws.Cell(row, 5).Value = (double)e.ValueHuf;

            ws.Cell(row, 2).Style.NumberFormat.Format = "#,##0.0000";
            ws.Cell(row, 3).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 4).Style.NumberFormat.Format = "#,##0.00";
            ws.Cell(row, 5).Style.NumberFormat.Format = "#,##0.00";

            if (row % 2 == 0)
                ws.Range(row, 1, row, 5).Style.Fill.BackgroundColor = XLColor.FromHtml("#EBF3FB");

            row++;
        }
    }

    private static void WriteTotals(IXLWorksheet ws, Snapshot snapshot)
    {
        var totalRow = snapshot.Entries.Count + 2;

        ws.Cell(totalRow, 1).Value = "TOTAL";
        ws.Cell(totalRow, 4).Value = (double)snapshot.TotalValueUsd;
        ws.Cell(totalRow, 5).Value = (double)snapshot.TotalValueHuf;

        ws.Range(totalRow, 1, totalRow, 5).Style.Font.Bold = true;
        ws.Range(totalRow, 1, totalRow, 5).Style.Fill.BackgroundColor = XLColor.FromHtml("#D6E4F0");

        ws.Cell(totalRow, 4).Style.NumberFormat.Format = "#,##0.00";
        ws.Cell(totalRow, 5).Style.NumberFormat.Format = "#,##0.00";
    }
}
