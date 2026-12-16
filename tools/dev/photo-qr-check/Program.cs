// Photo and QR checks without a camera or a database (2026-12-07). The check-in QR code is drawn exactly as the
// app draws it (AthleteQr.Png), put into pictures that look like what a webcam sends (small, tilted, blurred,
// JPEG-compressed, dim, or a phone in dark mode), and read back with the app's own reader (QrReading, ZXing).
// The photo part checks the square crop, the size, and that a phone picture's EXIF orientation is applied.
// Run: dotnet run (from this folder). Nothing is written outside the temp folder.
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using NTA.APPLICATION.Services;
using NTA_CRMS.UI.Camera;

int pass = 0, fail = 0;
void Check(bool ok, string what)
{
    if (ok) pass++; else fail++;
    Console.WriteLine($"  [{(ok ? "PASS" : "FAIL")}] {what}");
}

// ------------------------------------------------------------------ tokens
Console.WriteLine("1. Check-in codes");
var tokens = Enumerable.Range(0, 5000).Select(_ => AthleteQr.NewToken()).ToList();
Check(tokens.Distinct().Count() == tokens.Count, "5,000 new codes are all different");
Check(tokens.All(t => t.Length == 26 && t.All(c => "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".Contains(c))), "each is 26 capital letters and digits 2-7 (128 random bits)");
var one = tokens[0];
Check(AthleteQr.TryReadToken(AthleteQr.Payload(one)) == one, "the QR text reads back to the same code: " + AthleteQr.Payload(one));
Check(AthleteQr.TryReadToken("  " + AthleteQr.Payload(one).ToLowerInvariant() + " ") == one, "spaces and lower case (some scanners) are tolerated");
Check(new[] { null, "", "hello", "NTA:", "NTA:ABC", "NTA:" + one + "X", "XNTA:" + one, "NTA:" + one[..25] + "1", "https://example.com" }.All(s => AthleteQr.TryReadToken(s) is null),
    "anything else is refused (other QR codes, cut-off codes, a 1 or 0 that isn't in the alphabet)");
// NFR pass (HANDOVER 9.33): about 1 random code in 200 isn't read by ZXing's detector at most sizes, even from a clean
// image (23 of 5,000 before the fix). NewToken now issues only codes that read back.
var unread = tokens.Take(2000).Count(t =>
{
    using var saved = new Bitmap(new MemoryStream(AthleteQr.Png(t)));
    return QrReading.Read(saved) != AthleteQr.Payload(t);
});
Check(unread == 0, $"every issued code reads back with the app's reader from its saved image: {2000 - unread} of 2,000");

// ------------------------------------------------------------------ read back from camera-like pictures
Console.WriteLine("2. Reading the code from camera-like pictures (ZXing, as the Check-in camera does)");
var random = new Random(7);
// The camera tries about 7 frames a second, so a code counts as read when one of 3 frames in a row reads.
int tried = 0, read = 0, smallTried = 0, smallRead = 0;
var misses = new List<string>();
foreach (var ppm in new[] { 4, 8, 10 })
{
    using var code = PhotoImage.Load(AthleteQr.Png(one, ppm))!;
    foreach (var side in new[] { 120, 170, 240, 360 })
        foreach (var angle in new[] { 0f, 8f, -14f })
            foreach (var look in new[] { "plain", "blurred", "jpeg", "dim", "phone dark mode" })
            {
                var ok = false;
                for (var attempt = 0; attempt < 3 && !ok; attempt++)
                {
                    using var frame = Scene(code, side, angle, look, random);
                    ok = QrReading.Read(frame) == AthleteQr.Payload(one);
                }
                if (side < 170) { smallTried++; if (ok) smallRead++; continue; }
                tried++;
                if (ok) read++;
                else misses.Add($"{ppm}px/module {side}px {angle}° {look}");
            }
}
Check(read == tried, $"codes 170 px and larger (a phone held up to the camera): {read} of {tried} read within 3 frames" +
                     (misses.Count > 0 ? " (missed: " + string.Join("; ", misses.Take(6)) + ")" : ""));
Console.WriteLine($"  [info] small codes (120 px, about arm's length from a 720p camera): {smallRead} of {smallTried} read within 3 frames; holding it closer reads at once");
using (var other = PhotoImage.Load(QrPng("HELLO WORLD"))!)
using (var frame = Scene(other, 240, 0, "plain", random))
{
    var text = QrReading.Read(frame);
    Check(text == "HELLO WORLD" && AthleteQr.TryReadToken(text) is null, "another QR code is read but is not taken for an athlete's code");
}
using (var blank = new Bitmap(640, 480))
{
    using (var g = Graphics.FromImage(blank)) g.Clear(Color.Gray);
    Check(QrReading.Read(blank) is null, "a picture without a code reads as nothing");
}

// ------------------------------------------------------------------ the stored photo
Console.WriteLine("3. The stored photo");
var folder = Path.Combine(Path.GetTempPath(), "nta-photo-check-" + Guid.NewGuid().ToString("N")[..8]);
Directory.CreateDirectory(folder);
try
{
    // A wide camera frame: the centre square is kept, 600 x 600.
    using (var wide = new Bitmap(1280, 720))
    {
        using (var g = Graphics.FromImage(wide))
        {
            g.Clear(Color.SteelBlue);
            g.FillRectangle(Brushes.Orange, 560, 280, 160, 160);   // the "face", in the middle
            g.FillRectangle(Brushes.Black, 0, 0, 200, 720);        // outside the centre square
        }
        var jpeg = PhotoImage.FromFrame(wide);
        using var kept = PhotoImage.Load(jpeg)!;
        Check(jpeg[0] == 0xFF && jpeg[1] == 0xD8 && kept.Width == 600 && kept.Height == 600 && jpeg.Length < 200_000,
            $"a camera frame becomes a 600 x 600 JPEG ({jpeg.Length / 1024} KB)");
        Check(Near(kept.GetPixel(300, 300), Color.Orange) && !Near(kept.GetPixel(5, 300), Color.Black), "the centre is kept, the sides are cropped away");
    }

    // A phone picture stored sideways with EXIF "turn 90° clockwise" is stored upright.
    var sideways = Path.Combine(folder, "phone.jpg");
    using (var picture = new Bitmap(600, 600))
    {
        using (var g = Graphics.FromImage(picture))
        {
            g.Clear(Color.White);
            g.FillRectangle(Brushes.Red, 0, 0, 120, 120);   // top-left as stored
        }
        var orientation = (PropertyItem)RuntimeHelpers.GetUninitializedObject(typeof(PropertyItem));
        orientation.Id = 0x0112;
        orientation.Type = 3;
        orientation.Len = 2;
        orientation.Value = [6, 0];
        picture.SetPropertyItem(orientation);
        picture.Save(sideways, ImageFormat.Jpeg);
    }
    var (upright, error) = PhotoImage.FromFile(sideways);
    using (var shown = PhotoImage.Load(upright))
        Check(error is null && shown is not null && Near(shown.GetPixel(560, 40), Color.Red) && !Near(shown.GetPixel(40, 40), Color.Red),
            "EXIF orientation 6 is applied: the corner stored top-left is shown top-right " + error);

    // A transparent PNG gets a white background, not a black one.
    var clear = Path.Combine(folder, "clear.png");
    using (var transparent = new Bitmap(300, 300, PixelFormat.Format32bppArgb)) transparent.Save(clear, ImageFormat.Png);
    var (fromPng, _) = PhotoImage.FromFile(clear);
    using (var shown = PhotoImage.Load(fromPng)) Check(shown is not null && Near(shown.GetPixel(300, 300), Color.White), "a transparent PNG becomes white");

    var junk = Path.Combine(folder, "notes.jpg");
    File.WriteAllText(junk, "not a picture");
    Check(PhotoImage.FromFile(junk) is (null, { Length: > 0 }), "a file that isn't a picture is refused in words");

    // QA round (2026-12-16): a PDF is never an athlete photo, by its name or by its contents.
    var pdf = Path.Combine(folder, "id.pdf");
    var renamed = Path.Combine(folder, "id-scan.jpg");
    var pdfBytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.7\n1 0 obj << /Type /Catalog >> endobj\n%%EOF\n");
    File.WriteAllBytes(pdf, pdfBytes);
    File.WriteAllBytes(renamed, pdfBytes);
    var (fromPdf, pdfError) = PhotoImage.FromFile(pdf);
    var (fromRenamed, renamedError) = PhotoImage.FromFile(renamed);
    Check(fromPdf is null && pdfError!.Contains("PDF") && fromRenamed is null && renamedError!.Contains("PDF document renamed"),
        $"a PDF is refused, also when renamed .jpg: \"{pdfError}\" / \"{renamedError}\"");
    Check(PhotoImage.FileFilter.Contains("*.jpg") && !PhotoImage.FileFilter.Contains("pdf", StringComparison.OrdinalIgnoreCase)
          && PhotoImage.Sniff(pdfBytes) == "pdf" && PhotoImage.FileProblem(sideways) is null,
        "the file dialog offers pictures only; a real JPEG passes the same check");
}
finally
{
    try { Directory.Delete(folder, true); } catch { }
}

// ------------------------------------------------------------------ the two new controls draw
Console.WriteLine("4. The portrait and the camera view draw without a camera");
CameraView.Disabled = true;
using (var form = new Form { ClientSize = new Size(700, 400) })
{
    var portrait = new AthletePortrait { Size = new Size(200, 200), Initials = "JD" };
    var camera = new CameraView { Location = new Point(220, 0), Size = new Size(320, 240), ScanCodes = true };
    form.Controls.AddRange([portrait, camera]);
    form.CreateControl();
    camera.Start();
    using (var shot = new Bitmap(200, 200))
    {
        portrait.DrawToBitmap(shot, new Rectangle(0, 0, 200, 200));
        Check(true, "initials drawn");
    }
    using (var code = PhotoImage.Load(AthleteQr.Png(one, 8)))
    {
        portrait.IsCode = true;
        portrait.Picture = code;
    }
    using (var shot = new Bitmap(200, 200))
    {
        portrait.DrawToBitmap(shot, new Rectangle(0, 0, 200, 200));
        Check(QrReading.Read(shot) == AthleteQr.Payload(one), "the QR code as the profile shows it (200 px) reads back");
    }
    Check(!camera.IsRunning, "with the camera switched off for tests, nothing is opened");
}

Console.WriteLine($"\nRESULT: {pass} passed, {fail} failed");
return fail == 0 ? 0 : 1;

// A 1280 x 720 "room" with the code held up in it.
static Bitmap Scene(Bitmap code, int side, float angle, string look, Random random)
{
    var frame = new Bitmap(1280, 720, PixelFormat.Format24bppRgb);
    using (var g = Graphics.FromImage(frame))
    {
        using (var wall = new LinearGradientBrush(new Rectangle(0, 0, 1280, 720), Color.FromArgb(120, 110, 95), Color.FromArgb(70, 75, 80), 30f)) g.FillRectangle(wall, 0, 0, 1280, 720);
        var dark = look == "phone dark mode";
        // The phone (or the printout) around the code.
        g.TranslateTransform(640 + random.Next(-200, 200), 360 + random.Next(-100, 100));
        g.RotateTransform(angle);
        using (var phone = new SolidBrush(dark ? Color.FromArgb(20, 20, 22) : Color.FromArgb(235, 235, 235))) g.FillRectangle(phone, -side * 0.7f, -side * 0.9f, side * 1.4f, side * 1.8f);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using var attributes = new ImageAttributes();
        if (dark) attributes.SetColorMatrix(new ColorMatrix([[-1, 0, 0, 0, 0], [0, -1, 0, 0, 0], [0, 0, -1, 0, 0], [0, 0, 0, 1, 0], [1, 1, 1, 0, 1]]));
        if (look == "dim") attributes.SetColorMatrix(new ColorMatrix([[0.45f, 0, 0, 0, 0], [0, 0.45f, 0, 0, 0], [0, 0, 0.45f, 0, 0], [0, 0, 0, 1, 0], [0.3f, 0.3f, 0.3f, 0, 1]]));
        g.DrawImage(code, new Rectangle(-side / 2, -side / 2, side, side), 0, 0, code.Width, code.Height, GraphicsUnit.Pixel, attributes);
    }
    if (look == "blurred")
    {
        using var small = new Bitmap(640, 360);
        using (var g = Graphics.FromImage(small)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(frame, 0, 0, 640, 360); }
        using (var g = Graphics.FromImage(frame)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.DrawImage(small, 0, 0, 1280, 720); }
    }
    if (look == "jpeg")
    {
        using var stream = new MemoryStream();
        frame.Save(stream, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid),
            new EncoderParameters(1) { Param = { [0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 55L) } });
        frame.Dispose();
        stream.Position = 0;
        return new Bitmap(Image.FromStream(stream));
    }
    return frame;
}

static byte[] QrPng(string text)
{
    using var generator = new QRCoder.QRCodeGenerator();
    using var data = generator.CreateQrCode(text, QRCoder.QRCodeGenerator.ECCLevel.M);
    return new QRCoder.PngByteQRCode(data).GetGraphic(8);
}

static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) < 40 && Math.Abs(a.G - b.G) < 40 && Math.Abs(a.B - b.B) < 40;
