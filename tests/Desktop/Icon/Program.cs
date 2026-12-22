using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Rebuild with dotnet run --project tests/Desktop/Icon -- src/Desktop/App.ico
internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length is not (1 or 2))
            throw new ArgumentException("Aufruf mit Ziel.ico und optionalem PNG-Verzeichnis.");
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];
        var images = sizes.Select(Render).ToArray();
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[0]))!);
        using (var file = new BinaryWriter(File.Create(args[0])))
        {
            file.Write((ushort)0);
            file.Write((ushort)1); // ICO
            file.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++)
            {
                file.Write((byte)sizes[i]); // 0 encodes 256
                file.Write((byte)sizes[i]);
                file.Write((ushort)0);
                file.Write((ushort)1);
                file.Write((ushort)32);
                file.Write(images[i].Length);
                file.Write(offset);
                offset += images[i].Length;
            }
            foreach (var image in images)
                file.Write(image);
        }
        using var icon = File.OpenRead(args[0]);
        var decoder = new IconBitmapDecoder(icon, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (!decoder.Frames.Select(f => f.PixelWidth).Order().SequenceEqual(sizes))
            throw new InvalidDataException("Größenprüfung fehlgeschlagen.");
        if (args.Length == 2)
        {
            Directory.CreateDirectory(args[1]);
            for (int i = 0; i < sizes.Length; i++)
                File.WriteAllBytes(Path.Combine(args[1], $"App-{sizes[i]}.png"), images[i]);
        }
    }

    private static byte[] Render(int size)
    {
        var visual = new DrawingVisual();
        var compact = size <= 24;
        using (var dc = visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(size / 32d, size / 32d));
            void Shape(uint rgb, string path)
            {
                var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
                dc.DrawGeometry(brush, null, Geometry.Parse(path));
            }

            // Closed envelope. Keep the two-pixel diagonal visible at 16 px.
            Shape(0x165B9F, "M3 4H24 Q27 4 27 7V21Q27 24 24 24H3Q0 24 0 21V7Q0 4 3 4Z");
            Shape(0x237BCA, "M0 7Q0 4 3 4H24Q27 4 27 7L13.5 16Z");
            Shape(0xFFFFFF, compact
                ? "M0 6L13 14L27 6V9L13 18L0 9Z"
                : "M0 6.2L13.5 15.2L27 6.2V8.6L13.5 18L0 8.6Z");

            // Archive with a white edge to separate it from the envelope.
            Shape(0xFFFFFF, "M14 16C14 9.5 32 9.5 32 16V26C32 32.5 14 32.5 14 26Z");
            Shape(0x008271, "M16 16C16 11.6 32 11.6 32 16V27C32 31.4 16 31.4 16 27Z");
            Shape(0x20AD99, "M16 16C16 11.6 32 11.6 32 16C32 20.4 16 20.4 16 16Z");
            Shape(0xFFFFFF, compact
                ? "M16 16C16 20 32 20 32 16V18C32 22 16 22 16 18Z"
                : "M16 16C16 19.8 32 19.8 32 16V17.6C32 21.4 16 21.4 16 17.6Z");
            Shape(0xFFFFFF, compact
                ? "M16 22C16 26 32 26 32 22V24C32 28 16 28 16 24Z"
                : "M16 21.5C16 25.3 32 25.3 32 21.5V23.1C32 26.9 16 26.9 16 23.1Z");
            dc.Pop();
        }
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var buffer = new MemoryStream();
        encoder.Save(buffer);
        return buffer.ToArray();
    }
}
