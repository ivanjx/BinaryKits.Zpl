using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Label.Helpers;
using BinaryKits.Zpl.Viewer.ElementDrawers;
using BinaryKits.Zpl.Viewer.Models;
using BinaryKits.Zpl.Viewer.Symologies;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Labels that would use too much memory or time stay within the limits of <see cref="ZplAnalyzerOptions"/>.
    /// </summary>
    [TestClass]
    public sealed class AnalyzerLimitsTest
    {
        private const string Box = "^FO30,30^GB5,5,5^FS";

        private static readonly string z64Bomb = ZebraZ64CompressionHelper.Compress(new byte[1_000_000]);

        // z is 400 zeros; every colon repeats a row
        private static readonly string acsBomb = "zzF" + new string(':', 100_000);

        public static IEnumerable<object[]> OversizedGraphics =>
        [
            ["9", new string('F', 18)],
            ["1", ZebraZ64CompressionHelper.Compress(new byte[9])],
            ["1", ZebraB64CompressionHelper.Compress(new byte[9])],
            ["1", z64Bomb],
            ["1", acsBomb],
        ];

        [TestMethod]
        [DynamicData(nameof(OversizedGraphics))]
        public void GraphicOverTheLimitIsLeftOut(string bytesPerRow, string data)
        {
            ZplAnalyzerOptions options = new() { MaxGraphicBytes = 8 };

            LabelInfo field = AnalyzeLabel($"^XA^FO0,0^GFA,1,1,{bytesPerRow},{data}^FS{Box}^XZ", options);
            Assert.IsInstanceOfType<ZplGraphicBox>(field.ZplElements.Single());

            using PrinterStorage storage = new();
            AnalyzeInfo download = new ZplAnalyzer(storage, options: options).Analyze($"~DGR:A.GRF,1,{bytesPerRow},{data}^XA{Box}^XZ");
            Assert.IsEmpty(download.Errors);
            Assert.IsFalse(storage.TryGetGraphic('R', "A.GRF", out _));
        }

        [TestMethod]
        public void GraphicAtTheLimitIsKept()
        {
            ZplAnalyzerOptions options = new() { MaxGraphicBytes = 8 };
            byte[] rawData = [1, 2, 3, 4, 5, 6, 7, 8];

            foreach (string data in new[] { "0102030405060708", ZebraZ64CompressionHelper.Compress(rawData), ZebraB64CompressionHelper.Compress(rawData) })
            {
                ZplGraphicField field = (ZplGraphicField)AnalyzeLabel($"^XA^GFA,8,8,2,{data}^FS^XZ", options).ZplElements.Single();

                CollectionAssert.AreEqual(rawData, field.RawData);
                Assert.AreEqual(data, field.Data);
            }
        }

        [TestMethod]
        public void AllGraphicsShareOneLimitThatStartsAgainForEveryAnalysis()
        {
            using PrinterStorage storage = new();
            ZplAnalyzer analyzer = new(storage, options: new ZplAnalyzerOptions { MaxDecodedBytes = 8 });

            for (int i = 0; i < 2; i++)
            {
                AnalyzeInfo analyzeInfo = analyzer.Analyze("~DGR:A.GRF,3,1,FFFFFF^XA^GFA,3,3,1,FFFFFF^FS^GFA,3,3,1,FFFFFF^FS^GFA,2,2,1,FFFF^FS^XZ");

                CollectionAssert.AreEqual(
                    new[] { 3, 2 },
                    analyzeInfo.LabelInfos.Single().ZplElements.Cast<ZplGraphicField>().Select(o => o.RawData.Length).ToArray());
            }
        }

        [TestMethod]
        public void DownloadOverTheLimitIsAnError()
        {
            string command = $"~DYR:A,A,G,1000000,1,{z64Bomb}";
            AnalyzeInfo analyzeInfo = Analyze($"{command}^XA{Box}^XZ", new ZplAnalyzerOptions { MaxDecodedBytes = 999_999 });

            Assert.HasCount(1, analyzeInfo.Errors);
            Assert.HasCount(1, analyzeInfo.LabelInfos.Single().ZplElements);
        }

        [TestMethod]
        [DataRow("0,", DisplayName = "no row length")]
        [DataRow("-1,", DisplayName = "negative row length")]
        [DataRow("3,", DisplayName = "less than one row")]
        [DataRow("2147483647,", DisplayName = "largest row length")]
        public void GraphicWithoutARowIsAnError(string bytesPerRow)
        {
            AnalyzeInfo analyzeInfo = Analyze($"^XA^GFA,2,2,{bytesPerRow}FFFF^FS{Box}^XZ");

            Assert.HasCount(1, analyzeInfo.Errors);
            Assert.HasCount(1, analyzeInfo.LabelInfos.Single().ZplElements);
        }

        [TestMethod]
        [DataRow("~DGR:A.GRF,2,1,FF80", 'R', "A.GRF", true)]
        [DataRow("~DGA.GRF,2,1,FF80", 'R', "A.GRF", true)]
        [DataRow("~DGe:a.grf,2,1,FF80", 'E', "A.GRF", true)]
        [DataRow("~DGR:A.GRF,,1,FF80", 'R', "A.GRF", false)]
        [DataRow("~DGR:A.GRF,2,-1,FF80", 'R', "A.GRF", false)]
        [DataRow("~DGR:A.GRF,2,1,", 'R', "A.GRF", false)]
        [DataRow("~DGR:A.GRF,2,1", 'R', "A.GRF", false)]
        [DataRow("~DGR:A.GRF", 'R', "A.GRF", false)]
        [DataRow("~DGR:A,2,1,FF80", 'R', "A", false)]
        public void DownloadGraphicParameters(string command, char device, string name, bool isStored)
        {
            using PrinterStorage storage = new();
            AnalyzeInfo analyzeInfo = new ZplAnalyzer(storage).Analyze(command);

            Assert.IsEmpty(analyzeInfo.Errors);
            Assert.AreEqual(isStored, storage.TryGetGraphic(device, name, out ZplGraphic graphic));

            if (isStored)
            {
                Assert.AreEqual(8, graphic.Width);
                Assert.AreEqual(2, graphic.Height);
            }
        }

        [TestMethod]
        public void FieldDataIsCutOff()
        {
            ZplAnalyzerOptions options = new() { MaxFieldDataLength = 5 };
            LabelInfo label = AnalyzeLabel("^XA^FO0,0^FD12345^FS^FO0,0^FD123456^FS^XZ", options);

            foreach (ZplTextField field in label.ZplElements.Cast<ZplTextField>())
            {
                Assert.AreEqual("12345", field.Text);
            }
        }

        [TestMethod]
        public void SizesAreClamped()
        {
            ZplElementBase[] elements = AnalyzeLabel("^XA^FO10,5^GB2147483647,-2147483648,40000^FS^FO1,2^GB32000,3,3^FS^XZ").ZplElements;
            ZplGraphicBox clamped = (ZplGraphicBox)elements[0];

            Assert.AreEqual(32000, clamped.Width);
            Assert.AreEqual(32000, clamped.BorderThickness);
            Assert.AreEqual(32000, ((ZplGraphicBox)elements[1]).Width);
        }

        [TestMethod]
        public void TooManyCommandsThrow()
        {
            ZplAnalyzerOptions options = new() { MaxCommands = 100 };

            Assert.IsNotNull(Analyze("^XA" + new string('^', 90), options));
            Assert.ThrowsExactly<InvalidOperationException>(() => Analyze("^XA" + new string('^', 110), options));
        }

        [TestMethod]
        public void TooManyElementsThrow()
        {
            ZplAnalyzerOptions options = new() { MaxElements = 3 };

            Assert.HasCount(3, AnalyzeLabel("^XA^FDA^FS^FDB^FS^FDC^FS^XZ", options).ZplElements);
            Assert.ThrowsExactly<InvalidOperationException>(() => Analyze("^XA^FDA^FS^FDB^FS^XZ^XA^FDC^FS^FDD^FS^XZ", options));
        }

        [TestMethod]
        [Timeout(30_000, CooperativeCancellation = false)]
        public void FormatsThatDoubleThrow()
        {
            string zpl = "^XA^DFR:F0^FS^FDA^FS^XZ";
            for (int i = 1; i <= 40; i++)
            {
                zpl += $"^XA^DFR:F{i}^FS^XFR:F{i - 1}^FS^XFR:F{i - 1}^FS^XZ";
            }

            Assert.ThrowsExactly<InvalidOperationException>(() => Analyze(zpl + "^XA^XFR:F40^FS^XZ"));
        }

        [TestMethod]
        public void CanceledTokenStopsTheAnalysis()
        {
            ZplAnalyzerOptions options = new() { CancellationToken = new CancellationToken(true) };

            Assert.ThrowsExactly<OperationCanceledException>(() => Analyze("^XA^XZ", options));
        }

        [TestMethod]
        public void CanceledTokenStopsDrawing()
        {
            using PrinterStorage storage = new();
            ZplElementBase[] elements = Common.Analyze("^XA^FDA^FS^XZ", storage);
            DrawerOptions options = new(Common.SystemFontManager) { CancellationToken = new CancellationToken(true) };

            Assert.ThrowsExactly<OperationCanceledException>(() => Common.Render(storage, elements, options));
        }

        [TestMethod]
        public void AnalyzedGraphicFieldRendersItsOriginalData()
        {
            string data = ZebraZ64CompressionHelper.Compress([0xFF, 0x80]);
            ZplElementBase element = AnalyzeLabel($"^XA^FO10,20^GFA,2,2,1,{data}^FS^XZ").ZplElements.Single();

            string zpl = string.Concat(element.Render(new ZplRenderOptions()));

            Assert.Contains(data, zpl);
            CollectionAssert.AreEquivalent(
                Common.RenderInk($"^XA^FO10,20^GFA,2,2,1,{data}^FS^XZ").ToArray(),
                Common.RenderInk($"^XA{zpl}^XZ").ToArray());
        }

        [TestMethod]
        [Timeout(30_000, CooperativeCancellation = false)]
        public void LongCode128IsLinear()
        {
            string content = string.Concat(Enumerable.Repeat("AB123456", 50_000));

            (bool[] modules, string interpretation) = ZplCode128Symbology.Encode(content, Code128CodeSet.Code128, false);

            // AB, CODE C, 12 34 56, CODE B for every repetition; the first CODE B is the start and the last one is missing
            Assert.HasCount((50_000 * 7 + 1) * 11 + 13, modules);
            Assert.AreEqual(content, interpretation);
        }

        private static LabelInfo AnalyzeLabel(string zpl, ZplAnalyzerOptions options = null)
        {
            AnalyzeInfo analyzeInfo = Analyze(zpl, options);

            Assert.IsEmpty(analyzeInfo.Errors, string.Join(Environment.NewLine, analyzeInfo.Errors));
            return analyzeInfo.LabelInfos.Single();
        }

        private static AnalyzeInfo Analyze(string zpl, ZplAnalyzerOptions options = null)
        {
            using PrinterStorage storage = new();
            return new ZplAnalyzer(storage, options: options).Analyze(zpl);
        }
    }
}
