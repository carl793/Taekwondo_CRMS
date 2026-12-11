using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ZXing;
using ZXing.Common;

namespace NTA_CRMS.UI.Camera;

/// <summary>
/// Reads a QR code from a picture (ZXing). The camera hands it grey frames; tests hand it bitmaps. Tries hard
/// (a code held at an angle, small in the frame, or shown dark-on-light or light-on-dark by a phone).
/// </summary>
public static class QrReading
{
    [ThreadStatic] private static BarcodeReaderGeneric? _reader;

    private static BarcodeReaderGeneric Reader => _reader ??= new BarcodeReaderGeneric
    {
        AutoRotate = false,
        Options = new DecodingOptions { PossibleFormats = [BarcodeFormat.QR_CODE], TryHarder = true, TryInverted = true }
    };

    /// <summary>The text of the QR code in a grey picture (one byte per pixel), or null.</summary>
    public static string? Read(byte[] gray, int width, int height)
    {
        try
        {
            return Reader.Decode(new RGBLuminanceSource(gray, width, height, RGBLuminanceSource.BitmapFormat.Gray8))?.Text;
        }
        catch (Exception)
        {
            return null;   // a picture that can't be read is simply not a code
        }
    }

    /// <summary>The text of the QR code in a picture, or null.</summary>
    public static string? Read(Bitmap picture)
    {
        using var rgb = picture.PixelFormat == PixelFormat.Format24bppRgb ? null : new Bitmap(picture.Width, picture.Height, PixelFormat.Format24bppRgb);
        if (rgb is not null)
            using (var g = Graphics.FromImage(rgb)) g.DrawImage(picture, 0, 0, picture.Width, picture.Height);
        var source = rgb ?? picture;
        var data = source.LockBits(new Rectangle(0, 0, source.Width, source.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
        var gray = new byte[source.Width * source.Height];
        try
        {
            var row = new byte[data.Stride];
            for (var y = 0; y < source.Height; y++)
            {
                Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, row.Length);
                for (var x = 0; x < source.Width; x++)
                {
                    var i = x * 3;   // B, G, R
                    gray[y * source.Width + x] = (byte)((row[i] * 29 + row[i + 1] * 150 + row[i + 2] * 77) >> 8);
                }
            }
        }
        finally
        {
            source.UnlockBits(data);
        }
        return Read(gray, source.Width, source.Height);
    }
}
