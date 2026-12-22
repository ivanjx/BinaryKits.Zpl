using BinaryKits.Zpl.Label.ImageConverters;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;

namespace BinaryKits.Zpl.Label.UnitTest
{
    [TestClass]
    public sealed class ImageSharpImageConverterTest
    {
        [TestMethod]
        [DataRow(1, 1)]
        [DataRow(7, 3)]
        [DataRow(8, 3)]
        [DataRow(9, 5)]
        [DataRow(17, 11)]
        [DataRow(64, 2)]
        public void PatternRoundTrips(int width, int height)
        {
            AssertRoundTrip(width, height, (x, y) => (x * 3 + y * 5) % 7 < 3);
        }

        [TestMethod]
        public void SolidImagesRoundTrip()
        {
            AssertRoundTrip(13, 4, (_, _) => true);
            AssertRoundTrip(13, 4, (_, _) => false);
        }

        [TestMethod]
        public void CheckerboardRoundTrips()
        {
            AssertRoundTrip(16, 16, (x, y) => (x + y) % 2 == 0);
        }

        [TestMethod]
        [DataRow(0, 0, 0, true, DisplayName = "black")]
        [DataRow(127, 127, 127, true, DisplayName = "gray below the threshold")]
        [DataRow(128, 128, 128, false, DisplayName = "gray on the threshold")]
        [DataRow(127, 128, 128, true, DisplayName = "average rounds down")]
        [DataRow(255, 0, 0, true, DisplayName = "red")]
        [DataRow(255, 255, 0, false, DisplayName = "yellow")]
        [DataRow(0, 130, 255, false, DisplayName = "channels weigh the same")]
        [DataRow(255, 255, 255, false, DisplayName = "white")]
        public void PixelIsBlackBelowTheAverageThreshold(int red, int green, int blue, bool expectedBlack)
        {
            Assert.AreEqual(expectedBlack, IsBlack(new SKColor((byte)red, (byte)green, (byte)blue)));
        }

        [TestMethod]
        [DataRow(255, 64, false, DisplayName = "translucent white")]
        [DataRow(200, 64, false, DisplayName = "translucent light gray")]
        [DataRow(60, 64, true, DisplayName = "translucent dark gray")]
        [DataRow(127, 22, true, DisplayName = "translucent gray below the threshold")]
        [DataRow(255, 0, true, DisplayName = "transparent")]
        public void TranslucentPixelIsComparedByItsOwnColor(int gray, int alpha, bool expectedBlack)
        {
            Assert.AreEqual(expectedBlack, IsBlack(new SKColor((byte)gray, (byte)gray, (byte)gray, (byte)alpha)));
        }

        [TestMethod]
        [DataRow(SKColorType.Gray8)]
        [DataRow(SKColorType.Rgb565)]
        [DataRow(SKColorType.Rgba8888)]
        public void SourceColorTypeDoesNotChangeTheBits(SKColorType colorType)
        {
            using SKBitmap image = new(new SKImageInfo(10, 2, colorType, SKAlphaType.Opaque));
            image.Erase(SKColors.White);
            image.SetPixel(0, 0, SKColors.Black);
            image.SetPixel(9, 0, SKColors.Black);
            image.SetPixel(4, 1, SKColors.Black);

            ImageResult result = new ImageSharpImageConverter().ConvertImage(EncodePng(image));

            CollectionAssert.AreEqual(new byte[] { 0x80, 0x40, 0x08, 0x00 }, result.RawData);
        }

        [TestMethod]
        public void InvalidImageThrows()
        {
            // Skia rejects unknown data itself, before the InvalidDataException of the converter
            Assert.Throws<Exception>(() => new ImageSharpImageConverter().ConvertImage([1, 2, 3, 4, 5, 6, 7, 8]));
        }

        [TestMethod]
        public void IncompleteLastRowIsDropped()
        {
            byte[] png = new ImageSharpImageConverter().ConvertImage([0xFF, 0x00, 0x00, 0x01, 0xFF], 2);

            using SKBitmap image = SKBitmap.Decode(png);

            Assert.AreEqual(16, image.Width);
            Assert.AreEqual(2, image.Height);
            Assert.AreEqual(SKColors.Black, image.GetPixel(0, 0));
            Assert.AreEqual(SKColors.Black, image.GetPixel(15, 1));
        }

        /// <summary>
        /// PNG → GRF gives the packed bits of the image, GRF → PNG gives them back as black dots on transparent.
        /// </summary>
        private static void AssertRoundTrip(int width, int height, Func<int, int, bool> isBlack)
        {
            int bytesPerRow = (width + 7) / 8;
            byte[] expected = new byte[height * bytesPerRow];
            using SKBitmap source = new(width, height);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool black = isBlack(x, y);
                    source.SetPixel(x, y, black ? SKColors.Black : SKColors.White);

                    if (black)
                    {
                        expected[y * bytesPerRow + x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }
            }

            ImageSharpImageConverter converter = new();
            ImageResult result = converter.ConvertImage(EncodePng(source));

            CollectionAssert.AreEqual(expected, result.RawData);
            Assert.AreEqual(expected.Length, result.BinaryByteCount);
            Assert.AreEqual(bytesPerRow, result.BytesPerRow);

            using SKBitmap decoded = SKBitmap.Decode(converter.ConvertImage(result.RawData, bytesPerRow));

            // The row padding becomes part of the image
            Assert.AreEqual(bytesPerRow * 8, decoded.Width);
            Assert.AreEqual(height, decoded.Height);

            for (int y = 0; y < decoded.Height; y++)
            {
                for (int x = 0; x < decoded.Width; x++)
                {
                    SKColor expectedColor = x < width && isBlack(x, y) ? SKColors.Black : SKColor.Empty;
                    Assert.AreEqual(expectedColor, decoded.GetPixel(x, y), $"pixel {x},{y}");
                }
            }
        }

        private static bool IsBlack(SKColor color)
        {
            using SKBitmap image = new(new SKImageInfo(1, 1, SKColorType.Rgba8888, SKAlphaType.Unpremul));
            image.SetPixel(0, 0, color);

            return new ImageSharpImageConverter().ConvertImage(EncodePng(image)).RawData[0] == 0x80;
        }

        private static byte[] EncodePng(SKBitmap image)
        {
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
    }
}
