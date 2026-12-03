using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using NTA.APPLICATION.Models;
using PdfSharp.Fonts;

namespace NTA.DOCUMENTS;

/// <summary>Shared look of the PDF files. Arial is used because it carries the ₱ sign.</summary>
internal static class Pdf
{
    public static readonly Color Ink = new(21, 33, 40), Muted = new(98, 112, 120), Line = new(217, 224, 227), Head = new(244, 246, 246), Brand = new(23, 109, 97);

    static Pdf() => GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    public static Document New(string title, bool landscape)
    {
        var doc = new Document { Info = { Title = title } };
        var normal = doc.Styles["Normal"]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 9;
        normal.Font.Color = Ink;
        var section = doc.AddSection();
        section.PageSetup = doc.DefaultPageSetup.Clone();
        // The size is set outright: the default page setup already carries a width and height, so
        // changing only the orientation would leave the page portrait and cut columns off.
        section.PageSetup.Orientation = Orientation.Portrait;
        section.PageSetup.PageWidth = Unit.FromCentimeter(landscape ? 29.7 : 21);
        section.PageSetup.PageHeight = Unit.FromCentimeter(landscape ? 21 : 29.7);
        section.PageSetup.LeftMargin = section.PageSetup.RightMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.TopMargin = Unit.FromCentimeter(1.5);
        section.PageSetup.BottomMargin = Unit.FromCentimeter(1.6);
        var footer = section.Footers.Primary.AddParagraph();
        footer.Format.Font.Size = 8;
        footer.Format.Font.Color = Muted;
        footer.AddText(title + "   ·   page ");
        footer.AddPageField();
        footer.AddText(" of ");
        footer.AddNumPagesField();
        return doc;
    }

    public static void Heading(Section section, string text, string? sub = null)
    {
        var p = section.AddParagraph(text);
        p.Format.Font.Size = 15;
        p.Format.Font.Bold = true;
        p.Format.SpaceAfter = 2;
        if (string.IsNullOrEmpty(sub)) return;
        var s = section.AddParagraph(sub);
        s.Format.Font.Color = Muted;
        s.Format.SpaceAfter = 6;
    }

    public static void Subheading(Section section, string text, int before = 10)
    {
        var p = section.AddParagraph(text);
        p.Format.Font.Size = 10.5;
        p.Format.Font.Bold = true;
        p.Format.Font.Color = Brand;
        p.Format.SpaceBefore = before;
        p.Format.SpaceAfter = 3;
        p.Format.KeepWithNext = true;
    }

    public static Table NewTable(Section section, (string Title, double Cm, bool Right)[] columns)
    {
        var table = section.AddTable();
        table.Borders.Color = Line;
        table.Borders.Width = 0.5;
        table.TopPadding = table.BottomPadding = 2;
        table.Format.Font.Size = 8;
        foreach (var (_, cm, right) in columns)
            table.AddColumn(Unit.FromCentimeter(cm)).Format.Alignment = right ? ParagraphAlignment.Right : ParagraphAlignment.Left;
        var head = table.AddRow();
        head.HeadingFormat = true;
        head.Shading.Color = Head;
        head.Format.Font.Bold = true;
        head.Format.Font.Color = Muted;
        for (var i = 0; i < columns.Length; i++) head.Cells[i].AddParagraph(columns[i].Title);
        return table;
    }

    public static Row AddRow(Table table, params string[] cells)
    {
        var row = table.AddRow();
        for (var i = 0; i < cells.Length; i++) row.Cells[i].AddParagraph(cells[i]);
        return row;
    }

    public static byte[] Save(Document doc)
    {
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, false);
        return stream.ToArray();
    }

    /// <summary>Two columns of "label: value" lines under a heading.</summary>
    public static void Facts(Section section, double width, params (string Label, string Value)[] facts)
    {
        var table = section.AddTable();
        table.TopPadding = table.BottomPadding = 1;
        foreach (var share in new[] { .13, .37, .13, .37 }) table.AddColumn(Unit.FromCentimeter(width * share));
        for (var i = 0; i < facts.Length; i += 2)
        {
            var row = table.AddRow();
            for (var k = 0; k < 2 && i + k < facts.Length; k++)
            {
                var label = row.Cells[k * 2].AddParagraph(facts[i + k].Label);
                label.Format.Font.Color = Muted;
                row.Cells[k * 2 + 1].AddParagraph(facts[i + k].Value.Length == 0 ? "—" : facts[i + k].Value);
            }
        }
        section.AddParagraph().Format.SpaceAfter = 2;
    }
}

internal static class Xlsx
{
    public static void Header(IXLRow row, int columns)
    {
        var range = row.Cells(1, columns);
        range.Style.Font.Bold = true;
        range.Style.Fill.BackgroundColor = XLColor.FromHtml("#e3f1ee");
        range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
    }

    /// <summary>Text that looks like a formula must stay text.</summary>
    public static void Text(IXLCell cell, string value) => cell.SetValue(value);

    public static byte[] Save(XLWorkbook book)
    {
        using var stream = new MemoryStream();
        book.SaveAs(stream);
        return stream.ToArray();
    }
}

/// <summary>The club's official tournament roster (and an internal copy with payments).</summary>
public static class RosterExport
{
    public static byte[] ToPdf(RosterDocument d)
    {
        var doc = Pdf.New($"{d.Event}: roster of {d.Club}", landscape: true);
        var section = doc.LastSection;
        Pdf.Heading(section, d.Event, $"Roster of {d.Club}, {d.Branch}" + (d.Internal ? "   ·   INTERNAL COPY, do not send to the organizer" : ""));
        if (!d.IsSubmitted)
        {
            var draft = section.AddParagraph("DRAFT, not submitted");
            draft.Format.Font.Bold = true;
            draft.Format.Font.Size = 12;
            draft.Format.SpaceAfter = 4;
        }
        Pdf.Facts(section, 26.7, ("Date", d.Date), ("Venue", d.Venue), ("Organizer", d.Organizer), ("Entries", d.Rows.Count.ToString()),
            ("Prepared by", $"{d.PreparedBy}, {d.PreparedOn}"), ("Status", d.IsSubmitted ? d.SubmittedText : "Draft"));

        var columns = new List<(string, double, bool)>
        {
            ("#", 0.9, true), ("Athlete", d.Internal ? 4.6 : 5.4, false), ("Birthdate", 2.3, false), ("Age", 1.1, true), ("Gender", 1.6, false), ("Belt", 2.0, false),
            ("Level", 2.4, false), ("Weight", 1.8, true), ("Weight class", 2.4, false), ("Discipline", 2.0, false), ("Division", d.Internal ? 3.6 : 4.8, false)
        };
        if (d.Internal) columns.Add(("Payment", 2.0, false));
        var table = Pdf.NewTable(section, columns.ToArray());
        foreach (var group in d.Rows.GroupBy(r => r.Division).OrderBy(g => g.Key))
        {
            var band = table.AddRow();
            band.Cells[0].MergeRight = columns.Count - 1;
            band.Cells[0].Format.Alignment = ParagraphAlignment.Left;
            band.Shading.Color = new Color(250, 251, 251);
            band.KeepWith = 1;
            var p = band.Cells[0].AddParagraph($"{group.Key}  ({group.Count()})");
            p.Format.Font.Bold = true;
            foreach (var r in group)
            {
                var cells = new List<string>
                {
                    r.Number.ToString(), r.Athlete, r.Birthdate.ToString("MMM d, yyyy"), r.Age.ToString(), r.Gender, r.Belt, r.Level,
                    $"{r.WeightKg:0.##} kg", r.WeightClass.Length == 0 ? "—" : r.WeightClass, r.Discipline, r.Division
                };
                if (d.Internal) cells.Add(r.Payment);
                Pdf.AddRow(table, cells.ToArray());
            }
        }
        var total = section.AddParagraph($"Total: {d.Rows.Count} entr{(d.Rows.Count == 1 ? "y" : "ies")} in {d.Rows.Select(r => r.Division).Distinct().Count()} division(s): " +
                                         $"{d.Rows.Count(r => r.Gender == "Female")} female, {d.Rows.Count(r => r.Gender == "Male")} male.");
        total.Format.SpaceBefore = 6;
        total.Format.Font.Bold = true;
        var sign = section.AddParagraph("Certified correct:  ______________________________        Date:  ____________________");
        sign.Format.SpaceBefore = 26;
        var name = section.AddParagraph("Coach / club representative, name and signature");
        name.Format.Font.Color = Pdf.Muted;
        name.Format.Font.Size = 8;
        return Pdf.Save(doc);
    }

    public static byte[] ToXlsx(RosterDocument d)
    {
        using var book = new XLWorkbook();
        var ws = book.AddWorksheet("Roster");
        var line = 1;
        void Fact(string label, string value)
        {
            Xlsx.Text(ws.Cell(line, 1), label);
            ws.Cell(line, 1).Style.Font.Bold = true;
            Xlsx.Text(ws.Cell(line, 2), value);
            line++;
        }
        Fact("Event", d.Event);
        Fact("Club", $"{d.Club}, {d.Branch}");
        Fact("Date", d.Date);
        Fact("Venue", d.Venue);
        Fact("Organizer", d.Organizer);
        Fact("Prepared by", $"{d.PreparedBy}, {d.PreparedOn}");
        Fact("Status", d.IsSubmitted ? d.SubmittedText : "DRAFT, not submitted");
        if (d.Internal) Fact("Copy", "INTERNAL, do not send to the organizer");
        line++;
        var titles = new List<string> { "#", "Athlete", "Birthdate", "Age", "Gender", "Belt", "Level", "Weight (kg)", "Weight class", "Discipline", "Division" };
        if (d.Internal) titles.Add("Payment");
        for (var i = 0; i < titles.Count; i++) ws.Cell(line, i + 1).SetValue(titles[i]);
        Xlsx.Header(ws.Row(line), titles.Count);
        var top = line++;
        foreach (var r in d.Rows.OrderBy(r => r.Division).ThenBy(r => r.Athlete))
        {
            ws.Cell(line, 1).SetValue(r.Number);
            Xlsx.Text(ws.Cell(line, 2), r.Athlete);
            ws.Cell(line, 3).SetValue(r.Birthdate.ToDateTime(TimeOnly.MinValue));
            ws.Cell(line, 3).Style.DateFormat.Format = "mmm d, yyyy";
            ws.Cell(line, 4).SetValue(r.Age);
            Xlsx.Text(ws.Cell(line, 5), r.Gender);
            Xlsx.Text(ws.Cell(line, 6), r.Belt);
            Xlsx.Text(ws.Cell(line, 7), r.Level);
            ws.Cell(line, 8).SetValue(r.WeightKg);
            Xlsx.Text(ws.Cell(line, 9), r.WeightClass);
            Xlsx.Text(ws.Cell(line, 10), r.Discipline);
            Xlsx.Text(ws.Cell(line, 11), r.Division);
            if (d.Internal) Xlsx.Text(ws.Cell(line, 12), r.Payment);
            line++;
        }
        ws.Cell(line + 1, 2).SetValue($"Total: {d.Rows.Count}");
        ws.Cell(line + 1, 2).Style.Font.Bold = true;
        ws.SheetView.FreezeRows(top);
        ws.Columns().AdjustToContents(top, line);
        ws.Column(1).Width = 14;
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.FitToPages(1, 0);
        return Xlsx.Save(book);
    }
}

/// <summary>A promotion test's participants (internal: payment and results included).</summary>
public static class TestListExport
{
    private static readonly string[] Titles = ["#", "Athlete", "Belt", "Testing for", "Sessions", "Payment", "Result"];

    public static byte[] ToPdf(TestListDocument d)
    {
        var doc = Pdf.New($"{d.Event}: participants", landscape: false);
        var section = doc.LastSection;
        Pdf.Heading(section, d.Event, $"Promotion test participants, {d.Club}, {d.Branch}   ·   INTERNAL");
        Pdf.Facts(section, 18, ("Date", d.Date), ("Venue", d.Venue), ("Status", d.Status), ("Participants", d.Rows.Count.ToString()), ("Prepared by", $"{d.PreparedBy}, {d.PreparedOn}"));
        var table = Pdf.NewTable(section, [("#", 1, true), ("Athlete", 5.2, false), ("Belt", 2.3, false), ("Testing for", 2.3, false), ("Sessions", 1.8, true), ("Payment", 2.7, false), ("Result", 2.7, false)]);
        foreach (var r in d.Rows) Pdf.AddRow(table, r.Number.ToString(), r.Athlete, r.FromBelt, r.TargetBelt, r.Sessions, r.Payment, r.Result);
        return Pdf.Save(doc);
    }

    public static byte[] ToXlsx(TestListDocument d)
    {
        using var book = new XLWorkbook();
        var ws = book.AddWorksheet("Participants");
        Xlsx.Text(ws.Cell(1, 1), $"{d.Event}, {d.Date}");
        ws.Cell(1, 1).Style.Font.Bold = true;
        Xlsx.Text(ws.Cell(2, 1), $"{d.Club}, {d.Branch} · {d.Status} · prepared by {d.PreparedBy}, {d.PreparedOn}");
        for (var i = 0; i < Titles.Length; i++) ws.Cell(4, i + 1).SetValue(Titles[i]);
        Xlsx.Header(ws.Row(4), Titles.Length);
        var line = 5;
        foreach (var r in d.Rows)
        {
            ws.Cell(line, 1).SetValue(r.Number);
            var texts = new[] { r.Athlete, r.FromBelt, r.TargetBelt, r.Sessions, r.Payment, r.Result };
            for (var i = 0; i < texts.Length; i++) Xlsx.Text(ws.Cell(line, i + 2), texts[i]);
            line++;
        }
        ws.SheetView.FreezeRows(4);
        ws.Columns(2, 7).AdjustToContents(4, line);
        ws.Column(1).Width = 6;
        return Xlsx.Save(book);
    }
}

/// <summary>The Reports screen as a PDF (figures, graphs, tables) and as a workbook (one sheet per table, real numbers).</summary>
public static class ReportExport
{
    public static byte[] ToPdf(ReportData d)
    {
        var doc = Pdf.New($"{d.Club} report, {d.Period}", landscape: false);
        var section = doc.LastSection;
        Pdf.Heading(section, "Club report", $"{d.Club}, {d.Branch}   ·   {d.Period}   ·   compared with {d.ComparedWith}");
        var prepared = section.AddParagraph($"Prepared by {d.PreparedBy}, {d.PreparedOn}. Income only: the CRMS records no expenses.");
        prepared.Format.Font.Size = 8;
        prepared.Format.Font.Color = Pdf.Muted;

        Pdf.Subheading(section, "Key figures");
        var kpis = Pdf.NewTable(section, [("Area", 2.4, false), ("Figure", 5.2, false), ("This period", 3.2, true), ("Before", 3.2, true), ("Note", 4, false)]);
        foreach (var k in d.Kpis) Pdf.AddRow(kpis, k.Group, k.Name, k.Value, k.Previous ?? "as of today", k.Note);

        foreach (var chart in d.Charts)
        {
            Pdf.Subheading(section, $"{chart.Title}, {Lower(chart.Subtitle)}", 14);
            if (chart.IsEmpty)
            {
                section.AddParagraph(chart.EmptyText).Format.Font.Color = Pdf.Muted;
                continue;
            }
            var image = section.AddParagraph();
            image.Format.KeepWithNext = true;
            var picture = image.AddImage("base64:" + Convert.ToBase64String(ChartRenderer.Render(chart, 680, 230, 2f).Png));
            picture.Width = Unit.FromCentimeter(17.8);
            picture.LockAspectRatio = true;
            ChartTable(section, chart);
        }

        Pdf.Subheading(section, "Unpaid balances by age, as of today", 14);
        var aging = Pdf.NewTable(section, [("Age", 6, false), ("Charges", 3, true), ("Amount", 4, true)]);
        foreach (var a in d.Aging) Pdf.AddRow(aging, a.Bucket, a.Charges.ToString("#,##0"), Money(a.Amount));
        Pdf.AddRow(aging, "Total", d.Aging.Sum(a => a.Charges).ToString("#,##0"), Money(d.Aging.Sum(a => a.Amount))).Format.Font.Bold = true;

        Pdf.Subheading(section, "What the figures mean", 14);
        foreach (var k in d.Kpis)
        {
            var p = section.AddParagraph();
            p.Format.Font.Size = 8;
            p.Format.SpaceAfter = 1;
            p.AddFormattedText(k.Name + ": ", TextFormat.Bold);
            p.AddText(k.Definition);
        }
        return Pdf.Save(doc);
    }

    private static void ChartTable(Section section, ReportChart chart)
    {
        var width = 17.8;
        var first = 4.0;
        // A heat map's day outside the period is NaN: an empty cell.
        string Value(double v) => double.IsNaN(v) ? "" : chart.IsMoney ? Money((decimal)v) : v.ToString("#,##0");
        // A long single series (e.g. 26 weeks) reads better in three side-by-side blocks.
        if (chart.Series.Count == 1 && chart.Labels.Length > 10)
        {
            const int blocks = 3;
            var perBlock = (chart.Labels.Length + blocks - 1) / blocks;
            var compact = Pdf.NewTable(section, Enumerable.Range(0, blocks).SelectMany(_ => new[] { (chart.LabelHeader, 3.3, false), (chart.Series[0].Name, 2.4, true) }).ToArray());
            for (var r = 0; r < perBlock; r++)
                Pdf.AddRow(compact, Enumerable.Range(0, blocks).SelectMany(b => b * perBlock + r < chart.Labels.Length
                    ? new[] { chart.Labels[b * perBlock + r].Replace('\n', ' '), Value(chart.Series[0].Values[b * perBlock + r]) } : ["", ""]).ToArray());
            return;
        }
        var columns = new List<(string, double, bool)> { (chart.LabelHeader, first, false) };
        columns.AddRange(chart.Series.Select(s => (s.Name, (width - first) / Math.Max(3, chart.Series.Count + 1), true)));
        var total = chart.Series.Count > 1 && chart.Kind is ReportChartKind.StackedColumns or ReportChartKind.Heatmap;
        if (total) columns.Add(("Total", (width - first) / Math.Max(3, chart.Series.Count + 1), true));
        var table = Pdf.NewTable(section, columns.ToArray());
        for (var i = 0; i < chart.Labels.Length; i++)
        {
            var cells = new List<string> { chart.Labels[i].Replace('\n', ' ') };
            cells.AddRange(chart.Series.Select(s => Value(s.Values[i])));
            if (total) cells.Add(Value(chart.Series.Where(s => !double.IsNaN(s.Values[i])).Sum(s => s.Values[i])));
            Pdf.AddRow(table, cells.ToArray());
        }
    }

    public static byte[] ToXlsx(ReportData d)
    {
        using var book = new XLWorkbook();
        var ws = book.AddWorksheet("Key figures");
        Xlsx.Text(ws.Cell(1, 1), $"{d.Club}, {d.Branch}");
        ws.Cell(1, 1).Style.Font.Bold = true;
        Xlsx.Text(ws.Cell(2, 1), $"{d.Period}, compared with {d.ComparedWith}. Prepared by {d.PreparedBy}, {d.PreparedOn}.");
        string[] titles = ["Area", "Figure", "This period", "Value", "Before", "Note", "Definition"];
        for (var i = 0; i < titles.Length; i++) ws.Cell(4, i + 1).SetValue(titles[i]);
        Xlsx.Header(ws.Row(4), titles.Length);
        var line = 5;
        foreach (var k in d.Kpis)
        {
            Xlsx.Text(ws.Cell(line, 1), k.Group);
            Xlsx.Text(ws.Cell(line, 2), k.Name);
            Xlsx.Text(ws.Cell(line, 3), k.Value);
            ws.Cell(line, 4).SetValue(k.Number);   // the figure as a number, for calculations
            Xlsx.Text(ws.Cell(line, 5), k.Previous ?? "as of today");
            Xlsx.Text(ws.Cell(line, 6), k.Note);
            Xlsx.Text(ws.Cell(line, 7), k.Definition);
            line++;
        }
        ws.SheetView.FreezeRows(4);
        ws.Columns(1, 6).AdjustToContents(4, line);
        ws.Column(7).Width = 90;

        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Key figures" };
        foreach (var chart in d.Charts)
        {
            var name = new string(chart.Title.Where(c => !"[]*?/\\:".Contains(c)).ToArray());
            name = name.Length > 31 ? name[..31] : name;
            if (!used.Add(name)) continue;
            var sheet = book.AddWorksheet(name);
            Xlsx.Text(sheet.Cell(1, 1), $"{chart.Title}, {Lower(chart.Subtitle)}");
            sheet.Cell(1, 1).Style.Font.Bold = true;
            Xlsx.Text(sheet.Cell(3, 1), chart.LabelHeader);
            for (var s = 0; s < chart.Series.Count; s++) Xlsx.Text(sheet.Cell(3, s + 2), chart.Series[s].Name);
            Xlsx.Header(sheet.Row(3), chart.Series.Count + 1);
            for (var i = 0; i < chart.Labels.Length; i++)
            {
                Xlsx.Text(sheet.Cell(i + 4, 1), chart.Labels[i].Replace('\n', ' '));
                for (var s = 0; s < chart.Series.Count; s++)
                {
                    var cell = sheet.Cell(i + 4, s + 2);
                    if (double.IsNaN(chart.Series[s].Values[i])) continue;   // a heat map's day outside the period
                    if (chart.IsMoney)
                    {
                        cell.SetValue((decimal)chart.Series[s].Values[i]);
                        cell.Style.NumberFormat.Format = "₱#,##0.00";
                    }
                    else cell.SetValue((int)chart.Series[s].Values[i]);
                }
            }
            sheet.Columns().AdjustToContents(3, chart.Labels.Length + 4);
        }

        var aging = book.AddWorksheet("Unpaid by age");
        string[] heads = ["Age", "Charges", "Amount"];
        for (var i = 0; i < heads.Length; i++) aging.Cell(1, i + 1).SetValue(heads[i]);
        Xlsx.Header(aging.Row(1), heads.Length);
        for (var i = 0; i < d.Aging.Count; i++)
        {
            Xlsx.Text(aging.Cell(i + 2, 1), d.Aging[i].Bucket);
            aging.Cell(i + 2, 2).SetValue(d.Aging[i].Charges);
            aging.Cell(i + 2, 3).SetValue(d.Aging[i].Amount);
            aging.Cell(i + 2, 3).Style.NumberFormat.Format = "₱#,##0.00";
        }
        aging.Columns().AdjustToContents();
        return Xlsx.Save(book);
    }

    private static string Money(decimal amount) => "₱" + amount.ToString("#,##0.00");

    private static string Lower(string text) => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];
}
