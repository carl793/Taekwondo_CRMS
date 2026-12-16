using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace NTA_CRMS.UI.Camera;

/// <summary>
/// Turns a camera frame or a picked file into the athlete photo that is stored: a centred square, 600 × 600,
/// JPEG. A phone picture's EXIF orientation is applied first, so a portrait shot isn't stored on its side.
/// </summary>
public static class PhotoImage
{
    public const int Size = 600;
    private const int ExifOrientation = 0x0112;

    /// <summary>Picture files the photo dialog offers.</summary>
    public const string FileFilter = "Pictures (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";

    /// <summary>The only kinds of file a photo may come from (the dialog's filter can be bypassed by typing a name).</summary>
    public static readonly string[] Extensions = [".jpg", ".jpeg", ".png", ".bmp"];

    /// <summary>The shortest side a usable photo needs, in pixels (an icon or thumbnail would print as a blur).</summary>
    public const int MinSide = 150;

    /// <summary>What the first bytes of a file say it is: "jpeg", "png", "bmp", "pdf", or null for anything else.</summary>
    public static string? Sniff(ReadOnlySpan<byte> head) => head switch
    {
        [0xFF, 0xD8, 0xFF, ..] => "jpeg",
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => "png",
        [0x42, 0x4D, ..] => "bmp",
        [0x25, 0x50, 0x44, 0x46, ..] => "pdf",   // %PDF
        _ => null
    };

    /// <summary>
    /// Why a file can't be an athlete photo, or null when it can (QA round, 2026-12-16: "disable the ability to attach
    /// pdfs as athlete images"). The name must end in .jpg, .jpeg, .png or .bmp AND the contents must really be one of
    /// those: a PDF (or any document) is refused even when renamed to .jpg.
    /// </summary>
    public static string? FileProblem(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        const string onlyPictures = "Choose a photo saved as JPG, PNG or BMP.";
        if (extension == ".pdf") return "A PDF document can't be used as an athlete photo. " + onlyPictures;
        if (!Extensions.Contains(extension)) return $"\"{Path.GetFileName(path)}\" is not a picture file. " + onlyPictures;
        var info = new FileInfo(path);
        if (!info.Exists) return "That file no longer exists.";
        if (info.Length == 0) return "That file is empty.";
        if (info.Length > 40L * 1024 * 1024) return "That file is larger than 40 MB.";
        Span<byte> head = stackalloc byte[8];
        using (var stream = File.OpenRead(path)) head = head[..stream.Read(head)];
        return Sniff(head) switch
        {
            "pdf" => "That file is a PDF document renamed as a picture, so it can't be used as an athlete photo. " + onlyPictures,
            null => "That file is not really a JPG, PNG or BMP picture (its contents don't match its name). " + onlyPictures,
            _ => null
        };
    }

    /// <summary>A picked file as the stored photo, or an error message.</summary>
    public static (byte[]? Jpeg, string? Error) FromFile(string path)
    {
        try
        {
            if (FileProblem(path) is { } problem) return (null, problem);
            using var stream = File.OpenRead(path);
            using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);
            if (Math.Min(image.Width, image.Height) < MinSide)
                return (null, $"That picture is too small ({image.Width} × {image.Height} pixels). Use one at least {MinSide} pixels on each side.");
            using var upright = Upright(image);
            using var square = Square(upright, Size);
            return (Jpeg(square), null);
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or IOException or ExternalException or UnauthorizedAccessException)
        {
            return (null, "That file could not be read as a picture (JPEG, PNG or BMP).");
        }
    }

    /// <summary>A camera frame as the stored photo.</summary>
    public static byte[] FromFrame(Bitmap frame)
    {
        using var square = Square(frame, Size);
        return Jpeg(square);
    }

    /// <summary>A stored photo (or any PNG/JPEG bytes) as a bitmap the caller owns, or null.</summary>
    public static Bitmap? Load(byte[]? bytes)
    {
        if (bytes is not { Length: > 0 }) return null;
        try
        {
            using var stream = new MemoryStream(bytes);
            using var image = Image.FromStream(stream);
            return new Bitmap(image);   // detached from the stream
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or ExternalException)
        {
            return null;
        }
    }

    /// <summary>The centre square of the picture, scaled to <paramref name="size"/> with high quality.</summary>
    public static Bitmap Square(Image source, int size)
    {
        var side = Math.Min(source.Width, source.Height);
        var crop = new Rectangle((source.Width - side) / 2, (source.Height - side) / 2, side, side);
        var result = new Bitmap(size, size, PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(result);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.Clear(Color.White);   // a transparent PNG becomes white, not black
        using var attributes = new ImageAttributes();
        attributes.SetWrapMode(WrapMode.TileFlipXY);   // no dark fringe at the edges
        g.DrawImage(source, new Rectangle(0, 0, size, size), crop.X, crop.Y, crop.Width, crop.Height, GraphicsUnit.Pixel, attributes);
        return result;
    }

    public static byte[] Jpeg(Image image, long quality = 88)
    {
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var parameters = new EncoderParameters(1);
        parameters.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        using var stream = new MemoryStream();
        image.Save(stream, codec, parameters);
        return stream.ToArray();
    }

    /// <summary>A copy turned the way the camera that took it was held (EXIF orientation).</summary>
    private static Bitmap Upright(Image image)
    {
        var copy = new Bitmap(image);
        if (!image.PropertyIdList.Contains(ExifOrientation)) return copy;
        var value = image.GetPropertyItem(ExifOrientation)?.Value;
        var flip = value is { Length: > 0 } ? value[0] switch
        {
            2 => RotateFlipType.RotateNoneFlipX,
            3 => RotateFlipType.Rotate180FlipNone,
            4 => RotateFlipType.Rotate180FlipX,
            5 => RotateFlipType.Rotate90FlipX,
            6 => RotateFlipType.Rotate90FlipNone,
            7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone,
            _ => RotateFlipType.RotateNoneFlipNone
        } : RotateFlipType.RotateNoneFlipNone;
        copy.RotateFlip(flip);
        return copy;
    }
}
