using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Splitting the data into commands, dispatching them to the analyzers and collecting labels and errors.
    /// </summary>
    [TestClass]
    public sealed class ZplAnalyzerTest
    {
        [TestMethod]
        [DataRow(null)]
        [DataRow("")]
        [DataRow(" \r\n\t ")]
        public void NoDataGivesNoLabels(string zpl)
        {
            AnalyzeInfo analyzeInfo = Analyze(zpl);

            Assert.IsEmpty(analyzeInfo.LabelInfos);
            Assert.IsEmpty(analyzeInfo.UnknownCommands);
            Assert.IsEmpty(analyzeInfo.Errors);
        }

        [TestMethod]
        public void LabelWithoutEndIsDropped()
        {
            Assert.IsEmpty(Analyze("^XA^FO10,10^FDA^FS").LabelInfos);
        }

        [TestMethod]
        public void UnknownCommandsAreReportedAsWritten()
        {
            AnalyzeInfo analyzeInfo = Analyze("^XA^ZZ1, 2^FO10,10^FDA^FS~qq^Q^XZ");

            CollectionAssert.AreEqual(new[] { "^ZZ1, 2", "~qq", "^Q" }, analyzeInfo.UnknownCommands);
            CollectionAssert.AreEqual(new[] { "A" }, GetTexts(analyzeInfo));
        }

        [TestMethod]
        public void LineBreaksAreRemovedEverywhere()
        {
            AnalyzeInfo analyzeInfo = Analyze("\r\n^XA\r\n^F\nO10,\r\n20\v^FDa\r\nb\fc^FS\r\n^XZ\r\n");
            ZplTextField textField = (ZplTextField)analyzeInfo.LabelInfos.Single().ZplElements.Single();

            Assert.IsEmpty(analyzeInfo.UnknownCommands);
            Assert.AreEqual("abc", textField.Text);
            Assert.AreEqual(10, textField.PositionX);
            Assert.AreEqual(20, textField.PositionY);
        }

        [TestMethod]
        public void SpacesAreKeptInFieldData()
        {
            AnalyzeInfo analyzeInfo = Analyze("  ^XA  ^FO 10,10 ^FD  a\tb  ^FS ^XZ  ");

            CollectionAssert.AreEqual(new[] { "  a\tb  " }, GetTexts(analyzeInfo));
        }

        [TestMethod]
        public void EveryLabelHasItsOwnElements()
        {
            AnalyzeInfo analyzeInfo = Analyze("^XA^FDA^FS^XZ^XA^XZ^xa^FDB^FS^FDC^FS^xz^XA^FDlost^FS^XA^FDD^FS^XZ");

            string[] labels = [.. analyzeInfo.LabelInfos.Select(o => string.Join("|", o.ZplElements.Cast<ZplTextField>().Select(e => e.Text)))];
            CollectionAssert.AreEqual(new[] { "A", "", "B|C", "D" }, labels);
        }

        [TestMethod]
        [DataRow("^CT+^XA+QQ^FO10,10^FDa~b^FS^XZ", DisplayName = "^CT")]
        [DataRow("~CT+^XA+QQ^FO10,10^FDa~b^FS^XZ", DisplayName = "~CT")]
        [DataRow("^CC/~QQ/XA/FO10,10/FDa^b/FS/XZ", DisplayName = "^CC")]
        [DataRow("^XA^CC//FO10,10/FDa^b/FS~QQ/XZ", DisplayName = "^CC before a command with the new prefix")]
        [DataRow("~CC//XA/FO10,10/FDa^b/FS~QQ/XZ", DisplayName = "~CC before a command with the new prefix")]
        [DataRow("^cc/\r\n/XA/FO10,10/FDa^b/FS~QQ/XZ", DisplayName = "^cc in its own line")]
        [DataRow("^CT++QQ^XA^FO10,10^FDa~b^FS^XZ", DisplayName = "^CT before a command with the new prefix")]
        [DataRow("^CC//CT++QQ/XA/FO10,10/FDa~^b/FS/XZ", DisplayName = "^CC and ^CT")]
        public void ChangedPrefixesStartCommands(string zpl)
        {
            AnalyzeInfo analyzeInfo = Analyze(zpl);

            CollectionAssert.AreEqual(new[] { "~QQ" }, analyzeInfo.UnknownCommands, "normalized to the default prefix");
            Assert.HasCount(1, GetTexts(analyzeInfo));
            Assert.AreEqual("ab", GetTexts(analyzeInfo)[0].Replace("~", "").Replace("^", ""));
            Assert.AreNotEqual("ab", GetTexts(analyzeInfo)[0], "old prefixes are data");
        }

        [TestMethod]
        public void PrefixCanBeChangedBack()
        {
            AnalyzeInfo analyzeInfo = Analyze("^XA^CC//FO10,10/FDa^b/FS/CC^^FO10,20^FDc/d^FS^XZ");

            Assert.IsEmpty(analyzeInfo.UnknownCommands);
            CollectionAssert.AreEqual(new[] { "a^b", "c/d" }, GetTexts(analyzeInfo));
        }

        [TestMethod]
        public void ZebraDriverHeaderKeepsTheDefaultPrefixes()
        {
            AnalyzeInfo analyzeInfo = Analyze("CT~~CD,~CC^~CT~\r\n^XA^FO10,10^FDA^FS^XZ");

            Assert.IsEmpty(analyzeInfo.Errors);
            CollectionAssert.AreEqual(new[] { "A" }, GetTexts(analyzeInfo));
        }

        [TestMethod]
        public void TildeInDataMatrixParametersIsTheEscapeCharacter()
        {
            AnalyzeInfo analyzeInfo = Analyze("^XA^FO10,10^BXN,5,200,16,16,6,~,1^FDABC^FS~QQ^XZ");
            ZplDataMatrix dataMatrix = (ZplDataMatrix)analyzeInfo.LabelInfos.Single().ZplElements.Single();

            Assert.AreEqual('~', dataMatrix.EscapeSequence);
            Assert.AreEqual(1, dataMatrix.AspectRatio);
            CollectionAssert.AreEqual(new[] { "~QQ" }, analyzeInfo.UnknownCommands);
        }

        [TestMethod]
        public void FailingCommandIsReportedAndSkipped()
        {
            // 0 bytes per row
            const string command = "^GFA,2,2,0,FFFF";
            AnalyzeInfo analyzeInfo = Analyze($"^XA^FO10,10{command}^FS^FO10,20^FDA^FS^XZ");

            Assert.HasCount(1, analyzeInfo.Errors);
            Assert.Contains(command, analyzeInfo.Errors[0]);
            CollectionAssert.AreEqual(new[] { "A" }, GetTexts(analyzeInfo));
        }

        [TestMethod]
        public void PrinterStateCarriesOverToTheNextLabel()
        {
            AnalyzeInfo analyzeInfo = Analyze("^XA^CFB,22^LH5,6^LRY^BY4^XZ^XA^FO10,10^FDA^FS^FO0,0^BCN,50^FD1^FS^XZ");
            ZplTextField textField = (ZplTextField)analyzeInfo.LabelInfos[1].ZplElements[0];
            ZplBarcode128 barcode = (ZplBarcode128)analyzeInfo.LabelInfos[1].ZplElements[1];

            Assert.AreEqual("B", textField.Font.FontName);
            Assert.AreEqual(22, textField.Font.FontHeight);
            Assert.AreEqual(15, textField.PositionX);
            Assert.AreEqual(16, textField.PositionY);
            Assert.IsTrue(textField.ReversePrint);
            Assert.AreEqual(4, barcode.ModuleWidth);
        }

        [TestMethod]
        [DataRow("^A0N,20^FDX^FS", typeof(ZplTextField))]
        [DataRow("^A@N,20,20,E:X.TTF^FDX^FS", typeof(ZplTextField))]
        [DataRow("^FVX^FS", typeof(ZplTextField))]
        [DataRow("^FB100^FDX^FS", typeof(ZplFieldBlock))]
        [DataRow("^TBN,100,100^FDX^FS", typeof(ZplTextBlock))]
        [DataRow("^CI28", typeof(ZplChangeInternationalFont))]
        [DataRow("^B0N^FDX^FS", typeof(ZplAztecBarcode))]
        [DataRow("^B1N^FD1^FS", typeof(ZplBarcode11))]
        [DataRow("^B2N^FD1^FS", typeof(ZplBarcodeInterleaved2of5))]
        [DataRow("^B3N^FDX^FS", typeof(ZplBarcode39))]
        [DataRow("^B7N^FDX^FS", typeof(ZplPDF417))]
        [DataRow("^B8N^FD1^FS", typeof(ZplBarcodeEan8))]
        [DataRow("^B9N^FD1^FS", typeof(ZplBarcodeUpcE))]
        [DataRow("^BAN^FDX^FS", typeof(ZplBarcode93))]
        [DataRow("^BCN^FDX^FS", typeof(ZplBarcode128))]
        [DataRow("^BD4^FDX^FS", typeof(ZplMaxiCode))]
        [DataRow("^BEN^FD1^FS", typeof(ZplBarcodeEan13))]
        [DataRow("^BIN^FD1^FS", typeof(ZplBarcodeIndustrial2of5))]
        [DataRow("^BKN^FD1^FS", typeof(ZplBarcodeAnsiCodabar))]
        [DataRow("^BLN^FDX^FS", typeof(ZplBarcodeLogmars))]
        [DataRow("^BMN^FD1^FS", typeof(ZplBarcodeMsi))]
        [DataRow("^BJN^FD1^FS", typeof(ZplBarcodeStandard2of5))]
        [DataRow("^BPN^FD1^FS", typeof(ZplBarcodePlessey))]
        [DataRow("^BZN^FD1^FS", typeof(ZplBarcodePostal))]
        [DataRow("^B5N^FD1^FS", typeof(ZplBarcodePostal))]
        [DataRow("^BRN^FD1^FS", typeof(ZplBarcodeDataBar))]
        [DataRow("^BFN^FD1^FS", typeof(ZplBarcodeMicroPdf417))]
        [DataRow("^BBN^FD1^FS", typeof(ZplBarcodeCodablock))]
        [DataRow("^B4N^FD1^FS", typeof(ZplBarcode49))]
        [DataRow("^BTN^FD1^FS", typeof(ZplBarcodeTlc39))]
        [DataRow("^BON^FDX^FS", typeof(ZplAztecBarcode))]
        [DataRow("^BQN^FDX^FS", typeof(ZplQrCode))]
        [DataRow("^BSN^FD1^FS", typeof(ZplBarcodeUpcExtension))]
        [DataRow("^BUN^FD1^FS", typeof(ZplBarcodeUpcA))]
        [DataRow("^BXN^FDX^FS", typeof(ZplDataMatrix))]
        [DataRow("^GB9,9,9^FS", typeof(ZplGraphicBox))]
        [DataRow("^GC9^FS", typeof(ZplGraphicCircle))]
        [DataRow("^GD9,9^FS", typeof(ZplGraphicDiagonalLine))]
        [DataRow("^GE9,9^FS", typeof(ZplGraphicEllipse))]
        [DataRow("^GFA,1,1,1,FF^FS", typeof(ZplGraphicField))]
        [DataRow("^GSN^FDA^FS", typeof(ZplGraphicSymbol))]
        [DataRow("^IMR:X.GRF^FS", typeof(ZplImageMove))]
        [DataRow("^XGR:X.GRF^FS", typeof(ZplRecallGraphic))]
        public void CommandGivesItsElement(string zpl, Type expectedType)
        {
            AnalyzeInfo analyzeInfo = Analyze($"^XA^FO10,10{zpl}^XZ");

            Assert.IsEmpty(analyzeInfo.Errors, string.Join(Environment.NewLine, analyzeInfo.Errors));
            Assert.IsEmpty(analyzeInfo.UnknownCommands);
            Assert.AreEqual(expectedType, analyzeInfo.LabelInfos.Single().ZplElements.Single().GetType());
        }

        private static AnalyzeInfo Analyze(string zpl)
        {
            using PrinterStorage printerStorage = new();
            return new ZplAnalyzer(printerStorage).Analyze(zpl);
        }

        private static List<string> GetTexts(AnalyzeInfo analyzeInfo)
        {
            return [.. analyzeInfo.LabelInfos.SelectMany(o => o.ZplElements).OfType<ZplTextField>().Select(o => o.Text)];
        }
    }
}
