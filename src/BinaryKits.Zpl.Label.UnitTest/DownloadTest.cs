using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Label.Helpers;
using BinaryKits.Zpl.Label.ImageConverters;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace BinaryKits.Zpl.Label.UnitTest
{
    [TestClass]
    public class DownloadTest
    {
        private const string GraphicsHeader = "~DGR:SAMPLE.GRF,1190,17,";

        [TestMethod]
        public void DownloadGraphicsACS()
        {
            Assert.AreEqual(ReadData("DownloadGraphicsACS.txt"), RenderGraphics(ZplCompressionScheme.ACS));
        }

        [TestMethod]
        public void DownloadGraphicsB64()
        {
            Assert.AreEqual(ReadData("DownloadGraphicsB64.txt"), RenderGraphics(ZplCompressionScheme.B64));
        }

        /// <summary>
        /// The compressed bytes depend on the zlib of the runtime, so only the decompressed graphic is compared.
        /// </summary>
        [TestMethod]
        public void DownloadGraphicsZ64()
        {
            string expected = ReadData("DownloadGraphicsB64.txt");
            string expectedPayload = GetGraphicsPayload(expected);

            string output = RenderGraphics(ZplCompressionScheme.Z64);
            string payload = GetGraphicsPayload(output);

            Assert.AreEqual(expected.Replace(expectedPayload, payload), output);
            CollectionAssert.AreEqual(
                ZebraB64CompressionHelper.Uncompress(expectedPayload, verifyCrc: true),
                ZebraZ64CompressionHelper.Uncompress(payload, verifyCrc: true));
        }

        [TestMethod]
        public void DownloadGraphicsUncompressed()
        {
            string expectedPayload = GetGraphicsPayload(ReadData("DownloadGraphicsB64.txt"));
            string payload = GetGraphicsPayload(RenderGraphics(ZplCompressionScheme.None));

            CollectionAssert.AreEqual(ZebraB64CompressionHelper.Uncompress(expectedPayload), payload.ToBytesFromHex());
        }

        /// <summary>
        /// Another converter gets the scaled image as PNG.
        /// </summary>
        [TestMethod]
        public void DownloadGraphicsUsesTheGivenConverter()
        {
            var converter = new RecordingImageConverter();
            var graphics = new ZplDownloadGraphics('R', "SAMPLE", ReadImage(), ZplCompressionScheme.None, converter);

            string output = graphics.ToZplString(new ZplRenderOptions { SourcePrintDpi = 200, TargetPrintDpi = 100 });

            Assert.AreEqual("~DGR:SAMPLE.GRF,2,1,\n0AF0", output);

            using SKBitmap image = SKBitmap.Decode(converter.ImageData);
            Assert.AreEqual(65, image.Width);
            Assert.AreEqual(35, image.Height);
        }

        /// <summary>
        /// The image has 130 × 70 dots.
        /// </summary>
        [TestMethod]
        [DataRow(300, "~DGR:SAMPLE.GRF,2625,25,", DisplayName = "195 x 105 dots")]
        [DataRow(100, "~DGR:SAMPLE.GRF,315,9,", DisplayName = "65 x 35 dots")]
        public void DownloadGraphicsScalesToTheTargetDpi(int targetPrintDpi, string expectedHeader)
        {
            var graphics = new ZplDownloadGraphics('R', "SAMPLE", ReadImage());

            string output = graphics.ToZplString(new ZplRenderOptions { SourcePrintDpi = 200, TargetPrintDpi = targetPrintDpi });

            Assert.AreEqual(expectedHeader, output.Split('\n')[0]);
        }

        [TestMethod]
        public void DownloadGraphicsScalesToAtLeastOneDot()
        {
            using var image = new SKBitmap(1, 1);
            image.Erase(SKColors.Black);
            using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
            var graphics = new ZplDownloadGraphics('R', "SAMPLE", png.ToArray(), ZplCompressionScheme.None);

            string output = graphics.ToZplString(new ZplRenderOptions { SourcePrintDpi = 200, TargetPrintDpi = 100 });

            Assert.AreEqual("~DGR:SAMPLE.GRF,1,1,\n80", output);
        }

        /// <summary>
        /// The PNG bytes depend on the encoder, so the downloaded image is decoded and inspected.
        /// </summary>
        [TestMethod]
        public void DownloadObjects()
        {
            var elements = new List<ZplElementBase>
            {
                new ZplGraphicBox(0, 0, 100, 100, 4),
                new ZplDownloadObjects('R', "SAMPLE.PNG", ReadImage()),
                new ZplImageMove(100, 100, 'R', "SAMPLE", "PNG")
            };

            var renderEngine = new ZplEngine(elements);
            var output = renderEngine.ToZplString(new ZplRenderOptions
            {
                AddEmptyLineBeforeElementStart = true,
                TargetPrintDpi = 300,
                SourcePrintDpi = 200
            });

            string download = output.Split('\n').Single(line => line.StartsWith("~DY"));
            Assert.AreEqual($"^XA\n^LH0,0\n\n^FO0,0\n^GB150,150,6,B,0^FS\n\n{download}\n\n^FO150,150\n^IMR:SAMPLE.PNG\n^XZ", output);

            string hex = download.Substring(download.LastIndexOf(',') + 1);
            Assert.AreEqual($"~DYR:SAMPLE.PNG,P,P,{hex.Length / 2},,{hex}", download);

            byte[] png = hex.ToBytesFromHex();
            CollectionAssert.AreEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.Take(8).ToArray(), "PNG signature");

            using SKBitmap image = SKBitmap.Decode(png);
            Assert.AreEqual(195, image.Width, "130 dots at 200 dpi");
            Assert.AreEqual(105, image.Height, "70 dots at 200 dpi");
            Assert.IsTrue(image.Pixels.Any(pixel => pixel.Red < 64), "black text");
            Assert.IsTrue(image.Pixels.Any(pixel => pixel.Red > 192), "white background");
        }

        private static string RenderGraphics(ZplCompressionScheme compressionScheme)
        {
            var elements = new List<ZplElementBase>
            {
                new ZplGraphicBox(0, 0, 100, 100, 4),
                new ZplDownloadGraphics('R', "SAMPLE", ReadImage(), compressionScheme),
                new ZplRecallGraphic(100, 100, 'R', "SAMPLE")
            };

            var renderEngine = new ZplEngine(elements);
            return renderEngine.ToZplString(new ZplRenderOptions
            {
                AddEmptyLineBeforeElementStart = true,
                TargetPrintDpi = 200,
                SourcePrintDpi = 200
            });
        }

        /// <summary>
        /// The data line after the ~DG parameters
        /// </summary>
        private static string GetGraphicsPayload(string zpl)
        {
            string[] lines = zpl.Split('\n');
            return lines[Array.IndexOf(lines, GraphicsHeader) + 1];
        }

        private static byte[] ReadImage()
        {
            return File.ReadAllBytes(GetDataPath("Zpl.png"));
        }

        private static string ReadData(string fileName)
        {
            return File.ReadAllText(GetDataPath(fileName));
        }

        private static string GetDataPath(string fileName)
        {
            return Path.Combine(AppContext.BaseDirectory, "ZplData", fileName);
        }

        private sealed class RecordingImageConverter : IImageConverter
        {
            public byte[] ImageData { get; private set; }

            public ImageResult ConvertImage(byte[] imageData)
            {
                ImageData = imageData;
                return new ImageResult { RawData = [0x0A, 0xF0], BinaryByteCount = 2, BytesPerRow = 1 };
            }
        }
    }
}
