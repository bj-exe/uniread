using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.Rendering;
using System.Globalization;

namespace UniRead.Models;

public static class AnalyticsExport
{
    private record Sheet(string Name, string[] Headers, IEnumerable<object[]> Rows);

    private static IEnumerable<Sheet> Sheets(AnalyticsViewModel model)
    {
        var f = model.Filter;
        yield return new Sheet("Summary", ["Metric", "Value"],
        [
            ["Date range", f.Label], ["Subject", f.Subject ?? "All subjects"],
            ["Minimum PHP", f.MinPrice], ["Maximum PHP", f.MaxPrice],
            ["Active listings", model.Summary.ActiveListings], ["Books sold", model.Summary.SoldListings],
            ["Average days to sell", model.Summary.SoldListings == 0 ? null : model.Summary.AvgDaysToSell],
            ["Fastest subject", model.FastestSubjectText], ["Top subject", model.TopSubjectText]
        ]);
        yield return new Sheet("Subject demand", ["Subject", "Active", "Sold", "Views", "Avg. days"],
            model.Subjects.Select(x => new object[] { x.Subject, x.ActiveCount, x.SoldCount, x.TotalViews, x.AvgDays }));
        foreach (var (name, chart) in new[] { ("Subject", model.SubjectChart), ("Price in PHP", model.PriceChart), ("Condition", model.ConditionChart) })
            yield return new Sheet("Sales by " + name, [name, "Sold", "Avg. days"],
                chart.Items.Select(x => new object[] { x.Label, x.SoldCount, x.Value }));
        yield return new Sheet("Top textbooks", ["Title", "Subject", "Sold", "Avg. PHP", "Avg. days"],
            model.Textbooks.Select(x => new object[] { x.Title, x.Subject, x.SoldCount, x.AvgPrice, x.AvgDays }));
        yield return new Sheet("Listings", ["Title", "Subject", "Condition", "PHP", "Views", "Listed", "Sold", "Days"],
            model.Listings.Select(x => new object[] { x.Title, x.Subject, x.Condition, x.Price, x.Views, x.Listed, x.Sold, x.Days }));
    }

    public static byte[] Excel(AnalyticsViewModel model)
    {
        using var workbook = new XLWorkbook();
        foreach (var sheet in Sheets(model))
        {
            var ws = workbook.AddWorksheet(sheet.Name);
            for (int col = 1; col <= sheet.Headers.Length; col++)
            {
                ws.Cell(1, col).Value = sheet.Headers[col - 1];
                ws.Column(col).Width = col == 1 ? 44 : col == 2 ? 32 : 17;
            }
            var header = ws.Range(1, 1, 1, sheet.Headers.Length);
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#1C2A63");
            header.Style.Font.FontColor = XLColor.White;
            header.Style.Font.Bold = true;
            ws.SheetView.FreezeRows(1);
            int row = 1;
            foreach (var values in sheet.Rows)
            {
                row++;
                for (int i = 0; i < values.Length; i++)
                {
                    var cell = ws.Cell(row, i + 1);
                    var value = values[i];
                    if (value == null) continue;
                    cell.Value = XLCellValue.FromObject(value);
                    if (value is double or decimal) cell.Style.NumberFormat.Format = "#,##0.00";
                    if (value is DateTime) cell.Style.DateFormat.Format = "yyyy-mm-dd";
                }
            }
            if (row > 1) ws.Range(1, 1, row, sheet.Headers.Length).SetAutoFilter();
        }
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static byte[] Pdf(AnalyticsViewModel model)
    {
        var document = new Document();
        document.Info.Title = "UniRead sales and demand";
        var normal = document.Styles[StyleNames.Normal];
        normal.Font.Name = "Arial";
        normal.Font.Size = 9;
        var section = document.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.Orientation = Orientation.Landscape;
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(1.6);
        var navy = Color.FromRgb(28, 42, 99);
        var title = section.AddParagraph("UniRead   /   Sales and demand");
        title.Format.Font.Size = 19;
        title.Format.Font.Color = navy;
        title.Format.Font.Bold = true;
        var footer = section.Footers.Primary.AddParagraph($"UniRead     {DateTime.Now:yyyy-MM-dd HH:mm}     /     ");
        footer.AddPageField();
        foreach (var sheet in Sheets(model))
        {
            var heading = section.AddParagraph(sheet.Name);
            heading.Format.SpaceBefore = Unit.FromPoint(12);
            heading.Format.SpaceAfter = Unit.FromPoint(5);
            heading.Format.Font.Bold = true;
            heading.Format.Font.Size = 12;
            heading.Format.KeepWithNext = true;
            if (sheet.Name == "Listings") heading.Format.PageBreakBefore = true;
            var table = section.AddTable();
            int count = sheet.Headers.Length;
            for (int i = 0; i < count; i++)
                table.AddColumn(Unit.FromCentimeter(i == 0 ? 7 : i == 1 ? 4.5 : 14.5 / (count - 2)));
            table.TopPadding = table.BottomPadding = Unit.FromPoint(4);
            var header = table.AddRow();
            header.HeadingFormat = true;
            header.Shading.Color = navy;
            header.Format.Font.Color = Colors.White;
            for (int i = 0; i < count; i++) header.Cells[i].AddParagraph(sheet.Headers[i]);
            int n = 0;
            foreach (var values in sheet.Rows)
            {
                var row = table.AddRow();
                if (++n % 2 == 1) row.Shading.Color = Color.FromRgb(244, 245, 248);
                for (int i = 0; i < count; i++)
                {
                    var text = values[i] switch
                    {
                        null => "—",
                        DateTime date => date.ToString("yyyy-MM-dd"),
                        double or decimal => string.Format(CultureInfo.InvariantCulture, "{0:N2}", values[i]),
                        _ => values[i].ToString()
                    };
                    row.Cells[i].AddParagraph(text);
                }
            }
            if (n == 0) table.AddRow().Cells[0].AddParagraph("No matching records");
        }
        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var output = new MemoryStream();
        renderer.PdfDocument.Save(output, false);
        return output.ToArray();
    }
}
