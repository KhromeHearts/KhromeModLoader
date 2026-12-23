using NeoModLoader.constants;

namespace NeoModLoader.services;

/// <summary>
///     The picture a mod gets on its Steam Workshop page: icon_workshop.png when it fits the limits, otherwise the
///     in-game icon. Plain C#, so the upload window can describe it before anything is uploaded.
/// </summary>
internal sealed class WorkshopPreviewImage
{
    /// <summary>
    ///     Largest width and height allowed for icon_workshop.png, the same limit tModLoader uses.
    /// </summary>
    public const int MaxSize = 512;

    /// <summary>
    ///     Steam refuses preview pictures of 1 MB or more.
    /// </summary>
    public const long MaxBytes = 1024 * 1024;

    /// <summary>
    ///     The picture's path inside the mod folder, or null when the mod has no picture and NML's logo is used.
    /// </summary>
    public string RelativePath { get; private set; }

    public int Width { get; private set; }
    public int Height { get; private set; }

    /// <summary>
    ///     How many times the picture is enlarged before upload. Small pixel art is enlarged by a whole number so it
    ///     stays sharp on the Workshop page instead of being blurred by Steam (80x80 becomes 480x480).
    /// </summary>
    public int Scale { get; private set; } = 1;

    /// <summary>
    ///     icon_workshop.png exists but is too big, so it is skipped.
    /// </summary>
    public bool WorkshopIconTooBig { get; private set; }

    public int RejectedWidth { get; private set; }
    public int RejectedHeight { get; private set; }
    public long RejectedBytes { get; private set; }

    public static WorkshopPreviewImage Choose(string pModFolder, string pIconPath)
    {
        var image = new WorkshopPreviewImage();
        string workshop_icon = Path.Combine(pModFolder, Paths.ModWorkshopIconFileName);
        if (File.Exists(workshop_icon))
        {
            ReadPngSize(workshop_icon, out int width, out int height);
            long bytes = new FileInfo(workshop_icon).Length;
            if (width <= MaxSize && height <= MaxSize && bytes < MaxBytes)
            {
                image.Use(Paths.ModWorkshopIconFileName, width, height);
                return image;
            }

            image.WorkshopIconTooBig = true;
            image.RejectedWidth = width;
            image.RejectedHeight = height;
            image.RejectedBytes = bytes;
        }

        if (!string.IsNullOrEmpty(pIconPath) && File.Exists(Path.Combine(pModFolder, pIconPath)))
        {
            ReadPngSize(Path.Combine(pModFolder, pIconPath), out int width, out int height);
            image.Use(pIconPath, width, height);
        }

        return image;
    }

    private void Use(string pRelativePath, int pWidth, int pHeight)
    {
        RelativePath = pRelativePath;
        Width = pWidth;
        Height = pHeight;
        if (pWidth > 0 && pHeight > 0) Scale = Math.Max(1, MaxSize / Math.Max(pWidth, pHeight));
    }

    /// <summary>
    ///     Read the size from a PNG header. Other formats give 0x0, and are then uploaded as they are.
    /// </summary>
    private static void ReadPngSize(string pPath, out int pWidth, out int pHeight)
    {
        pWidth = pHeight = 0;
        var header = new byte[24];
        using (FileStream stream = File.OpenRead(pPath))
        {
            if (stream.Read(header, 0, header.Length) < header.Length) return;
        }

        // The PNG signature, then the IHDR chunk with big-endian width and height.
        if (header[0] != 0x89 || header[1] != 'P' || header[2] != 'N' || header[3] != 'G') return;
        pWidth = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
        pHeight = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
    }
}
