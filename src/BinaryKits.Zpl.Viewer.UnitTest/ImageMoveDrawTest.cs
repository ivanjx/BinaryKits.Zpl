using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    [TestClass]
    public sealed class ImageMoveDrawTest
    {
        // 8×2 dots: a full top row and the first dot of the second row
        private const string Graphic = "~DGR:DOT.GRF,2,1,FF80";

        [TestMethod]
        [DataRow("^IMR:DOT.GRF", 'R', "DOT.GRF", DisplayName = "with drive")]
        [DataRow("^IME:DOT.GRF", 'E', "DOT.GRF", DisplayName = "with another drive")]
        [DataRow("^IMDOT.GRF", 'R', "DOT.GRF", DisplayName = "without drive")]
        [DataRow("^IMR:DOT.PNG", 'R', "DOT.PNG", DisplayName = "png")]
        [DataRow("^IMR:DOT", 'R', "DOT", DisplayName = "without extension")]
        [DataRow("^IMR:DOT.GRF,2,2", 'R', "DOT.GRF", DisplayName = "extra parameters")]
        public void PathIsReadAsDriveAndName(string command, char expectedDrive, string expectedName)
        {
            using PrinterStorage storage = new();
            AnalyzeInfo analyzeInfo = Analyze($"^XA^FO10,20{command}^FS^XZ", storage);
            ZplImageMove imageMove = analyzeInfo.LabelInfos[0].ZplElements.OfType<ZplImageMove>().Single();

            Assert.AreEqual(expectedDrive, imageMove.StorageDevice);
            Assert.AreEqual(expectedName, imageMove.ObjectName);
        }

        [TestMethod]
        [DataRow("^IM", DisplayName = "empty")]
        [DataRow("^IM ", DisplayName = "blank")]
        [DataRow("^IMR:", DisplayName = "drive only")]
        [DataRow("^IMR:.GRF", DisplayName = "extension only")]
        public void PathWithoutNameGivesNoElement(string command)
        {
            using PrinterStorage storage = new();
            AnalyzeInfo analyzeInfo = Analyze($"{Graphic}^XA^FO10,20{command}^FS^XZ", storage);

            Assert.IsEmpty(analyzeInfo.LabelInfos[0].ZplElements.OfType<ZplImageMove>());
        }

        [TestMethod]
        [DataRow("^FO10,20", "R:DOT.GRF")]
        [DataRow("^FO10,20", "DOT.GRF")]
        [DataRow("^FO10,20", "r:dot.grf")]
        [DataRow("^FT10,20", "R:DOT.GRF")]
        public void ImageMoveDrawsLikeRecallGraphic(string position, string path)
        {
            HashSet<(int X, int Y)> expected = RenderInk($"{Graphic}^XA{position}^XG{path},1,1^FS^XZ");

            Assert.HasCount(9, expected);
            CollectionAssert.AreEquivalent(expected.ToList(), RenderInk($"{Graphic}^XA{position}^IM{path}^FS^XZ").ToList());
        }

        [TestMethod]
        public void DownloadedPngIsDrawn()
        {
            using SKBitmap image = new(3, 2);
            image.Erase(SKColors.Black);
            using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
            string download = $"~DYR:DOT.PNG,P,P,{png.Size},,{Convert.ToHexString(png.ToArray())}";

            List<(int X, int Y)> expected = [(10, 20), (11, 20), (12, 20), (10, 21), (11, 21), (12, 21)];

            CollectionAssert.AreEquivalent(expected, RenderInk($"{download}^XA^FO10,20^IMR:DOT.PNG^FS^XZ").ToList());
        }

        [TestMethod]
        [DataRow("R:MISSING.GRF", DisplayName = "missing name")]
        [DataRow("E:DOT.GRF", DisplayName = "other drive")]
        [DataRow("R:DOT.PNG", DisplayName = "other extension")]
        public void MissingImageDrawsNothing(string path)
        {
            Assert.IsEmpty(RenderInk($"{Graphic}^XA^FO10,20^IM{path}^FS^XZ"));
        }

        private static AnalyzeInfo Analyze(string zpl, PrinterStorage storage)
        {
            AnalyzeInfo analyzeInfo = new ZplAnalyzer(storage).Analyze(zpl);

            Assert.IsEmpty(analyzeInfo.Errors, string.Join(Environment.NewLine, analyzeInfo.Errors));

            return analyzeInfo;
        }

        private static HashSet<(int X, int Y)> RenderInk(string zpl)
        {
            using PrinterStorage storage = new();
            AnalyzeInfo analyzeInfo = Analyze(zpl, storage);

            ZplElementDrawer drawer = new(storage);
            using SKBitmap bitmap = SKBitmap.Decode(drawer.Draw(analyzeInfo.LabelInfos[0].ZplElements, 100, 50, 8));
            HashSet<(int X, int Y)> ink = [];

            for (int y = 0; y < bitmap.Height; y++)
            {
                for (int x = 0; x < bitmap.Width; x++)
                {
                    if (bitmap.GetPixel(x, y).Alpha > 0)
                    {
                        ink.Add((x, y));
                    }
                }
            }

            return ink;
        }
    }
}
