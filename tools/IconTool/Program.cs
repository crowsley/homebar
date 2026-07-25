using System.Drawing;
using System.Drawing.Imaging;
using System;
using System.IO;

var source = args[0];
var pngPath = args[1];
var icoPath = args[2];
using var input = new Bitmap(source);
using var output = new Bitmap(input.Width, input.Height, PixelFormat.Format32bppArgb);
for (var y = 0; y < input.Height; y++)
for (var x = 0; x < input.Width; x++)
{
    var pixel = input.GetPixel(x, y);
    var greenDominance = pixel.G - Math.Max(pixel.R, pixel.B);
    var alpha = pixel.G > 130 && greenDominance > 35
        ? Math.Clamp(255 - (greenDominance - 35) * 5, 0, 255)
        : 255;
    output.SetPixel(x, y, Color.FromArgb(alpha, pixel.R, pixel.G, pixel.B));
}
output.Save(pngPath, ImageFormat.Png);

using var iconBitmap = new Bitmap(output, new Size(256, 256));
using var pngStream = new MemoryStream();
iconBitmap.Save(pngStream, ImageFormat.Png);
var png = pngStream.ToArray();
using var file = File.Create(icoPath);
using var writer = new BinaryWriter(file);
writer.Write((ushort)0);
writer.Write((ushort)1);
writer.Write((ushort)1);
writer.Write((byte)0);
writer.Write((byte)0);
writer.Write((byte)0);
writer.Write((byte)0);
writer.Write((ushort)1);
writer.Write((ushort)32);
writer.Write(png.Length);
writer.Write(22);
writer.Write(png);
