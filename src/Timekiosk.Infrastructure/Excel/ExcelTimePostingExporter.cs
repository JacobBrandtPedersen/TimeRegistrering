using ClosedXML.Excel;
using Microsoft.Extensions.Configuration;
using TimeKiosk.Application.Interfaces;
using TimeKiosk.Domain.Entities;

namespace TimeKiosk.Infrastructure.Export;

public sealed class ExcelTimePostingExporter : ITimePostingExporter
{
    private static readonly SemaphoreSlim _lock = new(1, 1);
    private readonly string _filePath;

    public ExcelTimePostingExporter(IConfiguration config)
    {
        _filePath = config["ExcelExport:FilePath"]
            ?? throw new InvalidOperationException("Missing config: ExcelExport:FilePath");
    }

    public async Task ExportAsync(TimePosting posting, CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            using var wb = File.Exists(_filePath) ? new XLWorkbook(_filePath) : new XLWorkbook();
            var ws = wb.Worksheets.FirstOrDefault() ?? wb.AddWorksheet("TimePostings");

            // Header hvis arket er tomt
            if (ws.LastRowUsed() is null)
            {
                ws.Cell(1, 1).Value = "Id";
                ws.Cell(1, 2).Value = "EmployeeNo";
                ws.Cell(1, 3).Value = "ProdOrderNo";
                ws.Cell(1, 4).Value = "OperationNo";
                ws.Cell(1, 5).Value = "FromUtc";
                ws.Cell(1, 6).Value = "ToUtc";
                ws.Cell(1, 7).Value = "Minutes";
                ws.Cell(1, 8).Value = "Status";
                ws.Cell(1, 9).Value = "Attempts";
                ws.Cell(1, 10).Value = "LastError";
                ws.Cell(1, 11).Value = "CreatedUtc";
            }

            var nextRow = (ws.LastRowUsed()?.RowNumber() ?? 1) + 1;

            ws.Cell(nextRow, 1).Value = posting.Id.ToString();
            ws.Cell(nextRow, 2).Value = posting.EmployeeNo;
            ws.Cell(nextRow, 3).Value = posting.ProdOrderNo;
            ws.Cell(nextRow, 4).Value = posting.OperationNo;
            ws.Cell(nextRow, 5).Value = posting.FromUtc;
            ws.Cell(nextRow, 6).Value = posting.ToUtc;
            ws.Cell(nextRow, 7).Value = posting.Minutes;
            ws.Cell(nextRow, 8).Value = posting.Status.ToString();
            ws.Cell(nextRow, 9).Value = posting.Attempts;
            ws.Cell(nextRow, 10).Value = posting.LastError;
            ws.Cell(nextRow, 11).Value = posting.CreatedUtc;

            wb.SaveAs(_filePath);
        }
        finally
        {
            _lock.Release();
        }
    }
}