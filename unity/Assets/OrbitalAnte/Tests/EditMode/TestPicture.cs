using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;

namespace OrbitalAnte.Tests.EditMode
{
    /// <summary>
    /// An 8-bit RGB or RGBA picture read from a PNG with no interlacing, as the game's pictures are written (enough to
    /// measure them; not a general reader). Rows are kept top to bottom, as the file holds them.
    /// </summary>
    internal sealed class TestPicture
    {
        public int Width, Height, Channels;
        public byte[] Pixels;

        public static TestPicture Read(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            Assert.AreEqual(0x89, file[0], path + " is a PNG");
            int at = 8, depth = 0, kind = 0, interlace = 0;
            var picture = new TestPicture();
            var data = new MemoryStream();
            while (at + 8 <= file.Length)
            {
                int length = BigEndian(file, at);
                string type = Encoding.ASCII.GetString(file, at + 4, 4);
                int body = at + 8;
                if (type == "IHDR")
                {
                    picture.Width = BigEndian(file, body);
                    picture.Height = BigEndian(file, body + 4);
                    depth = file[body + 8];
                    kind = file[body + 9];
                    interlace = file[body + 12];
                }
                else if (type == "IDAT") data.Write(file, body, length);
                else if (type == "IEND") break;
                at = body + length + 4;
            }
            Assert.AreEqual(8, depth, path + ": 8 bits a channel");
            Assert.AreEqual(0, interlace, path + ": not interlaced");
            Assert.IsTrue(kind == 2 || kind == 6, path + ": RGB or RGBA");
            int channels = kind == 2 ? 3 : 4;
            picture.Channels = channels;
            int stride = picture.Width * channels;
            var raw = new byte[(stride + 1) * picture.Height];
            // Past the two bytes of the zlib header the rest is a plain deflate stream (its check sum is not read).
            data.Position = 2;
            using (var inflate = new DeflateStream(data, CompressionMode.Decompress))
            {
                int read = 0;
                while (read < raw.Length)
                {
                    int got = inflate.Read(raw, read, raw.Length - read);
                    if (got <= 0) break;
                    read += got;
                }
                Assert.AreEqual(raw.Length, read, path + ": every row");
            }
            var pixels = new byte[stride * picture.Height];
            for (int y = 0; y < picture.Height; y++)
            {
                int filter = raw[y * (stride + 1)];
                int from = y * (stride + 1) + 1, to = y * stride, above = to - stride;
                for (int x = 0; x < stride; x++)
                {
                    int left = x >= channels ? pixels[to + x - channels] : 0;
                    int up = y > 0 ? pixels[above + x] : 0;
                    int corner = x >= channels && y > 0 ? pixels[above + x - channels] : 0;
                    int value = raw[from + x];
                    switch (filter)
                    {
                        case 0: break;
                        case 1: value += left; break;
                        case 2: value += up; break;
                        case 3: value += (left + up) >> 1; break;
                        case 4: value += Paeth(left, up, corner); break;
                        default: Assert.Fail(path + ": row filter " + filter); break;
                    }
                    pixels[to + x] = (byte)value;
                }
            }
            picture.Pixels = pixels;
            return picture;
        }

        static int BigEndian(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];

        static int Paeth(int a, int b, int c)
        {
            int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }

        /// <summary>
        /// The picture at (u, v), v up from the bottom, between the four nearest texels as a GPU samples it (wrapping
        /// round), each texel decoded from sRGB first when <paramref name="srgb"/> is set, as the GPU decodes an sRGB
        /// picture before filtering.
        /// </summary>
        public void Sample(double u, double v, bool srgb, double[] into)
        {
            double x = u * Width - 0.5, y = (1.0 - v) * Height - 0.5;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            double fx = x - x0, fy = y - y0;
            for (int c = 0; c < 3; c++)
            {
                double t00 = Texel(x0, y0, c, srgb), t10 = Texel(x0 + 1, y0, c, srgb);
                double t01 = Texel(x0, y0 + 1, c, srgb), t11 = Texel(x0 + 1, y0 + 1, c, srgb);
                into[c] = (t00 * (1 - fx) + t10 * fx) * (1 - fy) + (t01 * (1 - fx) + t11 * fx) * fy;
            }
        }

        double Texel(int x, int y, int c, bool srgb)
        {
            x = ((x % Width) + Width) % Width;
            y = ((y % Height) + Height) % Height;
            double value = Pixels[(y * Width + x) * Channels + c] / 255.0;
            return srgb ? ToLinear(value) : value;
        }

        /// <summary>sRGB to linear, exactly (the GPU's decode of an sRGB picture, and <c>LightBake.ToLinear</c>).</summary>
        public static double ToLinear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }
}
