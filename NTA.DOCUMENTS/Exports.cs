using System.Security.Cryptography;
using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using NTA.APPLICATION.Models;
using PdfSharp.Fonts;
using PdfSharp.Pdf.Security;

namespace NTA.DOCUMENTS;

/// <summary>Shared look of the PDF files. Arial is used because it carries the ₱ sign.</summary>
internal static class Pdf
{
    public static readonly Color Ink = new(21, 33, 40), Muted = new(98, 112, 120), Line = new(217, 224, 227), Head = new(244, 246, 246), Brand = new(23, 109, 97);

    static Pdf() => GlobalFontSettings.UseWindowsFontsUnderWindows = true;

    /// <param name="reference">An export's reference number, printed in every page's footer (reports).</param>
    public static Document New(string title, bool landscape, string? reference = null)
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
        Footer(section.Footers.Primary, title, reference);
        if (reference is not null)
        {
            // Pages 2 on carry a running header; the first page has the report's own header band.
            section.PageSetup.DifferentFirstPageHeaderFooter = true;
            Footer(section.Footers.FirstPage, title, reference);
            var header = section.Headers.Primary.AddParagraph(title);
            header.Format.Font.Size = 7.5;
            header.Format.Font.Color = Muted;
            header.Format.Alignment = ParagraphAlignment.Right;
            header.Format.Borders.Bottom.Width = 0.5;
            header.Format.Borders.Bottom.Color = Line;
            header.Format.Borders.DistanceFromBottom = 2;
        }
        return doc;
    }

    private static void Footer(HeaderFooter footer, string title, string? reference)
    {
        var p = footer.AddParagraph();
        p.Format.Font.Size = 8;
        p.Format.Font.Color = Muted;
        p.AddText(title + (reference is null ? "" : $"   ·   Ref {reference}") + "   ·   page ");
        p.AddPageField();
        p.AddText(" of ");
        p.AddNumPagesField();
    }

    /// <summary>A numbered section heading with a rule under it, and an optional line saying what the section is.</summary>
    public static void Numbered(Section section, int number, string title, string? sub = null)
    {
        var p = section.AddParagraph();
        p.Format.SpaceBefore = 16;
        p.Format.SpaceAfter = 3;
        p.Format.KeepWithNext = true;
        p.Format.Borders.Bottom.Width = 0.75;
        p.Format.Borders.Bottom.Color = Line;
        p.Format.Borders.DistanceFromBottom = 3;
        var n = p.AddFormattedText($"{number}   ");
        n.Font.Size = 11;
        n.Font.Bold = true;
        n.Font.Color = Brand;
        var t = p.AddFormattedText(title);
        t.Font.Size = 11;
        t.Font.Bold = true;
        if (string.IsNullOrEmpty(sub)) return;
        var s = section.AddParagraph(sub);
        s.Format.Font.Size = 8;
        s.Format.Font.Color = Muted;
        s.Format.SpaceAfter = 5;
        s.Format.KeepWithNext = true;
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

    /// <param name="locked">A snapshot (reports): opens and prints without a password, but can't be edited.</param>
    public static byte[] Save(Document doc, bool locked = false)
    {
        var renderer = new PdfDocumentRenderer { Document = doc };
        renderer.RenderDocument();
        if (locked) Lock(renderer.PdfDocument);
        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream, false);
        return stream.ToArray();
    }

    /// <summary>
    /// No password to open or print. Editing, comments, form filling and moving pages need the owner password, which is
    /// random and kept nowhere, so nobody (the club included) can change the file: a changed copy is a different file,
    /// and the reference number in the audit log tells the original. Copying text out stays allowed (quoting a figure
    /// doesn't change the snapshot). AES encryption.
    /// </summary>
    private static void Lock(PdfSharp.Pdf.PdfDocument pdf)
    {
        var security = pdf.SecuritySettings;
        security.OwnerPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24));
        pdf.SecurityHandler.SetEncryption(PdfDefaultEncryption.V4UsingAES);
        security.PermitModifyDocument = false;
        security.PermitAnnotations = false;
        security.PermitFormsFill = false;
        security.PermitAssembleDocument = false;
        security.PermitPrint = true;
        security.PermitFullQualityPrint = true;
        security.PermitExtractContent = true;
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

/// <summary>
/// The Reports screen as a PDF, the only export (QA round, 2026-12-16: the Excel copy was removed, since a report is a
/// snapshot to keep, not a workbook to rework). Read top to bottom: a header band with the reference number; the facts;
/// 1 what needs attention (the report's own findings, each with its rule); 2 the key figures by area, against the period
/// before; 3-8 the six graphs, each with its table; 9 unpaid balances by age; 10 how each figure is counted. The file is
/// locked (Pdf.Lock): it opens and prints without a password, but can't be edited.
/// </summary>
public static class ReportExport
{
    private const double Width = 18.0;
    private static readonly Color White = new(255, 255, 255), Zebra = new(249, 250, 250), Band = new(232, 240, 238);

    public static byte[] ToPdf(ReportData d, string reference)
    {
        var title = $"{d.Club} report, {d.Period}";
        var doc = Pdf.New(title, landscape: false, reference);
        doc.Info.Subject = $"Club report, {d.Branch}, {d.Period}";
        doc.Info.Author = d.PreparedBy;
        doc.Info.Keywords = reference;
        var section = doc.LastSection;

        HeaderBand(section, d, reference);
        Pdf.Facts(section, Width, ("Branches", d.Scope.Length > 0 ? d.Scope : d.Branch), ("Reference", reference),
            ("Prepared by", d.PreparedBy), ("Prepared on", d.PreparedOn));
        var note = section.AddParagraph("A locked snapshot of the figures as they stood when it was prepared: it opens and prints, but can't be edited. " +
                                        "The reference number is kept in the audit log. Income only: the CRMS records no expenses.");
        note.Format.Font.Size = 7.5;
        note.Format.Font.Color = Pdf.Muted;

        var n = 1;
        Pdf.Numbered(section, n++, "What needs attention",
            "Figures in this report that crossed a written-down line, the most serious first. Each says which rule flagged it and what to do about it.");
        Findings(section, d.Findings);

        Pdf.Numbered(section, n++, "Key figures", $"This period ({d.Period}) against the period of equal length before it ({d.ComparedWith}). " +
                                                  "Figures \"as of today\" have no earlier value.");
        KeyFigures(section, d.Kpis);

        foreach (var chart in d.Charts)
        {
            Pdf.Numbered(section, n++, chart.Title, chart.Subtitle);
            if (chart.IsEmpty)
            {
                section.AddParagraph(chart.EmptyText).Format.Font.Color = Pdf.Muted;
                continue;
            }
            var image = section.AddParagraph();
            image.Format.KeepWithNext = true;
            image.Format.SpaceAfter = 4;
            var picture = image.AddImage("base64:" + Convert.ToBase64String(ChartRenderer.Render(chart, 680, 230, 2f).Png));
            picture.Width = Unit.FromCentimeter(Width);
            picture.LockAspectRatio = true;
            ChartTable(section, chart);
        }

        Pdf.Numbered(section, n++, "Unpaid balances by age", "Every open charge, as of the day the report was prepared.");
        var aging = Pdf.NewTable(section, [("Age", 8, false), ("Charges", 4, true), ("Amount", 6, true)]);
        for (var i = 0; i < d.Aging.Count; i++)
        {
            var row = Pdf.AddRow(aging, d.Aging[i].Bucket, d.Aging[i].Charges.ToString("#,##0"), Money(d.Aging[i].Amount));
            if (i % 2 == 1) row.Shading.Color = Zebra;
        }
        var total = Pdf.AddRow(aging, "Total", d.Aging.Sum(a => a.Charges).ToString("#,##0"), Money(d.Aging.Sum(a => a.Amount)));
        total.Format.Font.Bold = true;
        total.Shading.Color = Band;

        Pdf.Numbered(section, n, "How each figure is counted");
        var terms = Pdf.NewTable(section, [("Figure", 5, false), ("How it is counted", Width - 5, false)]);
        for (var i = 0; i < d.Kpis.Count; i++)
        {
            var row = Pdf.AddRow(terms, d.Kpis[i].Name, d.Kpis[i].Definition);
            row.Cells[0].Format.Font.Bold = true;
            if (i % 2 == 1) row.Shading.Color = Zebra;
        }
        var end = section.AddParagraph($"End of report {reference}.");
        end.Format.SpaceBefore = 10;
        end.Format.Font.Size = 7.5;
        end.Format.Font.Color = Pdf.Muted;
        return Pdf.Save(doc, locked: true);
    }

    /// <summary>The first page's band: club and branch on the left; period, comparison and reference on the right.</summary>
    private static void HeaderBand(Section section, ReportData d, string reference)
    {
        var band = section.AddTable();
        band.AddColumn(Unit.FromCentimeter(11));
        band.AddColumn(Unit.FromCentimeter(Width - 11));
        band.LeftPadding = band.RightPadding = Unit.FromCentimeter(0.45);
        var row = band.AddRow();
        row.Shading.Color = Pdf.Brand;
        row.TopPadding = 9;
        row.BottomPadding = 9;
        Line(row.Cells[0], "CLUB REPORT", 7.5, bold: true);
        Line(row.Cells[0], d.Club, 17, bold: true);
        Line(row.Cells[0], d.Branch, 9);
        row.Cells[1].Format.Alignment = ParagraphAlignment.Right;
        Line(row.Cells[1], d.Period, 10.5, bold: true).Format.SpaceBefore = 9;
        Line(row.Cells[1], $"compared with {d.ComparedWith}", 8);
        Line(row.Cells[1], $"Ref {reference}", 8, bold: true);
        section.AddParagraph().Format.SpaceAfter = 6;

        static Paragraph Line(Cell cell, string text, double size, bool bold = false)
        {
            var p = cell.AddParagraph(text);
            p.Format.Font.Size = size;
            p.Format.Font.Bold = bold;
            p.Format.Font.Color = White;
            return p;
        }
    }

    /// <summary>One boxed entry per finding: area and how serious on the left; what, the numbers, the rule and the suggestion on the right.</summary>
    private static void Findings(Section section, List<ReportFinding> findings)
    {
        if (findings.Count == 0)
        {
            var none = section.AddParagraph($"Nothing crossed a warning line in this period. Checked: {FindingCodes.Checked}.");
            none.Format.Font.Size = 9;
            return;
        }
        foreach (var f in findings)
        {
            var table = section.AddTable();
            table.Borders.Color = Pdf.Line;
            table.Borders.Width = 0.5;
            table.TopPadding = 3;
            table.BottomPadding = 3;
            table.LeftPadding = table.RightPadding = Unit.FromCentimeter(0.25);
            table.AddColumn(Unit.FromCentimeter(3.6));
            table.AddColumn(Unit.FromCentimeter(Width - 3.6));
            var row = table.AddRow();
            row.Cells[0].Shading.Color = Pdf.Head;
            var area = row.Cells[0].AddParagraph(f.Area.ToUpperInvariant());
            area.Format.Font.Size = 7;
            area.Format.Font.Bold = true;
            area.Format.Font.Color = Pdf.Muted;
            var level = row.Cells[0].AddParagraph(f.Level);
            level.Format.Font.Size = 8.5;
            level.Format.Font.Bold = f.Level == FindingLevels.NeedsAttention;
            var cell = row.Cells[1];
            var what = cell.AddParagraph(f.Title);
            what.Format.Font.Size = 10;
            what.Format.Font.Bold = true;
            what.Format.SpaceAfter = 1;
            cell.AddParagraph(f.Evidence).Format.SpaceAfter = 2;
            Labelled(cell, "Why flagged: ", f.Rule, Pdf.Muted);
            Labelled(cell, "Suggested: ", f.Suggestion + (f.ReachText is { } reach ? " " + reach : "") +
                                          (f.PlannedAs is { } planned ? $" Already planned: {planned}." : ""), Pdf.Ink);
            section.AddParagraph().Format.SpaceAfter = 3;
        }

        static void Labelled(Cell cell, string label, string text, Color color)
        {
            var p = cell.AddParagraph();
            p.Format.Font.Size = 8;
            p.Format.Font.Color = color;
            p.AddFormattedText(label, TextFormat.Bold);
            p.AddText(text);
        }
    }

    /// <summary>The key figures under a shaded row per area, alternate rows lightly shaded.</summary>
    private static void KeyFigures(Section section, List<ReportKpi> kpis)
    {
        var table = Pdf.NewTable(section, [("Figure", 6.2, false), ("This period", 3.1, true), ("Before", 3.1, true), ("Change or note", Width - 12.4, false)]);
        foreach (var group in kpis.GroupBy(k => k.Group))
        {
            var head = table.AddRow();
            head.Shading.Color = Band;
            head.Cells[0].MergeRight = 3;
            var name = head.Cells[0].AddParagraph(group.Key.ToUpperInvariant());
            name.Format.Font.Bold = true;
            name.Format.Font.Size = 7.5;
            name.Format.Alignment = ParagraphAlignment.Left;
            head.KeepWith = 1;
            var i = 0;
            foreach (var k in group)
            {
                var row = Pdf.AddRow(table, k.Name, k.Value, k.Previous ?? "as of today", k.Note);
                row.Cells[1].Format.Font.Bold = true;
                if (k.Previous is null) row.Cells[2].Format.Font.Color = Pdf.Muted;
                if (i++ % 2 == 1) row.Shading.Color = Zebra;
            }
        }
    }

    private static void ChartTable(Section section, ReportChart chart)
    {
        var width = Width;
        var first = 4.0;
        // A heat map's day outside the period is NaN: an empty cell.
        string Value(double v) => double.IsNaN(v) ? "" : chart.IsMoney ? Money((decimal)v) : v.ToString("#,##0");
        // A long single series (e.g. 26 weeks) reads better in three side-by-side blocks.
        if (chart.Series.Count == 1 && chart.Labels.Length > 10)
        {
            const int blocks = 3;
            var perBlock = (chart.Labels.Length + blocks - 1) / blocks;
            var compact = Pdf.NewTable(section, Enumerable.Range(0, blocks).SelectMany(_ => new[] { (chart.LabelHeader, 3.6, false), (chart.Series[0].Name, 2.4, true) }).ToArray());
            for (var r = 0; r < perBlock; r++)
            {
                var row = Pdf.AddRow(compact, Enumerable.Range(0, blocks).SelectMany(b => b * perBlock + r < chart.Labels.Length
                    ? new[] { chart.Labels[b * perBlock + r].Replace('\n', ' '), Value(chart.Series[0].Values[b * perBlock + r]) } : ["", ""]).ToArray());
                if (r % 2 == 1) row.Shading.Color = Zebra;
            }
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
            var row = Pdf.AddRow(table, cells.ToArray());
            if (i % 2 == 1) row.Shading.Color = Zebra;
        }
    }

    private static string Money(decimal amount) => "₱" + amount.ToString("#,##0.00");
}
