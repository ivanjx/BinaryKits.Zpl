using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.ElementDrawers;
using BinaryKits.Zpl.Viewer.Models;
using BinaryKits.Zpl.Viewer.Symologies;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Barcode commands changed in this fork: ^BX parameters, ^B0, ^BQ defaults, ^BI, ^BK start and stop characters,
    /// the ^BA check digit line, ^BJ, ^BP, ^BZ, ^B5, ^BR, ^BF, ^BB, ^B4 and ^BT.
    /// </summary>
    [TestClass]
    public sealed class BarcodeCommandTest
    {
        [TestMethod]
        public void DataMatrixReadsAllParameters()
        {
            ZplDataMatrix dataMatrix = SingleElement<ZplDataMatrix>("^XA^FO10,10^BXR,10,200,16,18,6,_,1^FDABC^FS^XZ");

            Assert.AreEqual(FieldOrientation.Rotated90, dataMatrix.FieldOrientation);
            Assert.AreEqual(10, dataMatrix.Height);
            Assert.AreEqual(QualityLevel.ECC200, dataMatrix.QualityLevel);
            Assert.AreEqual(16, dataMatrix.Columns);
            Assert.AreEqual(18, dataMatrix.Rows);
            Assert.AreEqual(6, dataMatrix.Format);
            Assert.AreEqual('_', dataMatrix.EscapeSequence);
            Assert.AreEqual(1, dataMatrix.AspectRatio);
        }

        [TestMethod]
        public void DataMatrixDefaultsOmittedParameters()
        {
            ZplDataMatrix dataMatrix = SingleElement<ZplDataMatrix>("^XA^FO10,10^BXN,10,200^FDABC^FS^XZ");

            Assert.IsNull(dataMatrix.Columns);
            Assert.IsNull(dataMatrix.Rows);
            Assert.AreEqual(6, dataMatrix.Format);
            Assert.AreEqual('~', dataMatrix.EscapeSequence);
            Assert.IsNull(dataMatrix.AspectRatio);
        }

        [TestMethod]
        public void AztecAlternateCommandMatchesAztecCommand()
        {
            ZplAztecBarcode alternate = SingleElement<ZplAztecBarcode>("^XA^FO10,10^B0R,5,N,10,N,1^FDHELLO^FS^XZ");
            ZplAztecBarcode aztec = SingleElement<ZplAztecBarcode>("^XA^FO10,10^BOR,5,N,10,N,1^FDHELLO^FS^XZ");

            Assert.AreEqual(FieldOrientation.Rotated90, alternate.FieldOrientation);
            Assert.AreEqual(5, alternate.MagnificationFactor);
            Assert.AreEqual(10, alternate.ErrorControl);

            byte[] alternateImage = Render(alternate);
            Assert.IsNotEmpty(Common.DecodeInk(alternateImage), "aztec has ink");
            CollectionAssert.AreEqual(Render(aztec), alternateImage);
        }

        [TestMethod]
        public void QrCodeMagnificationDefaultsToTwo()
        {
            ZplQrCode qrCode = SingleElement<ZplQrCode>("^XA^FO10,10^BQN,2^FDQA,HELLO^FS^XZ");

            Assert.AreEqual(2, qrCode.MagnificationFactor);
        }

        [TestMethod]
        public void Industrial2of5ReadsParameters()
        {
            ZplBarcodeIndustrial2of5 barcode = SingleElement<ZplBarcodeIndustrial2of5>("^XA^BY3,2,40^FO10,10^BIR,,N,Y^FD123^FS^XZ");

            Assert.AreEqual(FieldOrientation.Rotated90, barcode.FieldOrientation);
            Assert.AreEqual(40, barcode.Height, "^BY height");
            Assert.AreEqual(3, barcode.ModuleWidth);
            Assert.AreEqual(2, barcode.WideBarToNarrowBarWidthRatio);
            Assert.IsFalse(barcode.PrintInterpretationLine);
            Assert.IsTrue(barcode.PrintInterpretationLineAboveCode);

            Assert.IsTrue(SingleElement<ZplBarcodeIndustrial2of5>("^XA^FO10,10^BIN,50^FD123^FS^XZ").PrintInterpretationLine, "interpretation line by default");
        }

        [TestMethod]
        public void Industrial2of5DrawsBarsAtTheFieldOrigin()
        {
            ZplBarcodeIndustrial2of5 barcode = SingleElement<ZplBarcodeIndustrial2of5>("^XA^BY2,3^FO10,20^BIN,50,N^FD123^FS^XZ");

            HashSet<(int X, int Y)> ink = Common.DecodeInk(Render(barcode));

            Assert.AreEqual(10, ink.Min(o => o.X), "first bar");
            Assert.AreEqual(20, ink.Min(o => o.Y), "bar top");
            Assert.AreEqual(20 + 50 - 1, ink.Max(o => o.Y), "bar bottom");
        }

        [TestMethod]
        [DataRow("^BKN,N,60,Y,N", 'A', 'A', DisplayName = "defaults")]
        [DataRow("^BKN,N,60,Y,N,B", 'B', 'A', DisplayName = "start character only")]
        [DataRow("^BKN,N,60,Y,N,C,D", 'C', 'D', DisplayName = "start and stop character")]
        [DataRow("^BKN,N,60,Y,N,,D", 'A', 'D', DisplayName = "stop character only")]
        public void CodabarReadsTheStartAndStopCharacters(string command, char expectedStart, char expectedStop)
        {
            ZplBarcodeAnsiCodabar barcode = SingleElement<ZplBarcodeAnsiCodabar>($"^XA^FO10,10{command}^FD123^FS^XZ");

            Assert.AreEqual(expectedStart, barcode.StartCharacter);
            Assert.AreEqual(expectedStop, barcode.StopCharacter);
        }

        [TestMethod]
        public void Code93ReadsTheCheckDigitFlag()
        {
            Assert.IsTrue(SingleElement<ZplBarcode93>("^XA^FO10,10^BAN,50,Y,N,Y^FDABC^FS^XZ").CheckDigit);
            Assert.IsFalse(SingleElement<ZplBarcode93>("^XA^FO10,10^BAN,50,Y,N,N^FDABC^FS^XZ").CheckDigit);
        }

        [TestMethod]
        [DataRow("TEST93", false, "▯TEST93▯", DisplayName = "without check digits")]
        [DataRow("TEST93", true, "▯TEST93+6▯", DisplayName = "check digits C and K")]
        [DataRow("A", true, "▯AAU▯", DisplayName = "single character")]
        [DataRow("a", true, "▯a8P▯", DisplayName = "extended character (shift d)")]
        public void Code93InterpretationShowsTheCheckDigits(string content, bool includeCheckDigits, string expected)
        {
            Assert.AreEqual(expected, Code93Symbology.BuildInterpretation(content, includeCheckDigits));
        }

        /// <summary>
        /// The element gives its command back with all parameters. ^FW is B and the height of ^BY is 40.
        /// </summary>
        [TestMethod]
        [DataRow("^BJ", "^BJB,40,Y,N", DisplayName = "^BJ omitted")]
        [DataRow("^BJ,,,", "^BJB,40,Y,N", DisplayName = "^BJ empty")]
        [DataRow("^BJI,50,N,Y", "^BJI,50,N,Y", DisplayName = "^BJ set")]
        [DataRow("^BJX,0", "^BJB,1,Y,N", DisplayName = "^BJ below the range")]
        [DataRow("^BJN,32001", "^BJN,32000,Y,N", DisplayName = "^BJ above the range")]
        [DataRow("^BP", "^BPB,N,40,Y,N", DisplayName = "^BP omitted")]
        [DataRow("^BP,,,,", "^BPB,N,40,Y,N", DisplayName = "^BP empty")]
        [DataRow("^BPI,Y,50,N,Y", "^BPI,Y,50,N,Y", DisplayName = "^BP set")]
        [DataRow("^BPX,X,0", "^BPB,N,1,Y,N", DisplayName = "^BP below the range")]
        [DataRow("^BPN,N,32001", "^BPN,N,32000,Y,N", DisplayName = "^BP above the range")]
        [DataRow("^BZ", "^BZB,40,N,N,0", DisplayName = "^BZ omitted")]
        [DataRow("^BZ,,,,", "^BZB,40,N,N,0", DisplayName = "^BZ empty")]
        [DataRow("^BZR,50,Y,Y,1", "^BZR,50,Y,Y,1", DisplayName = "^BZ PLANET")]
        [DataRow("^BZN,50,Y,N,3", "^BZN,50,Y,N,3", DisplayName = "^BZ Intelligent Mail")]
        [DataRow("^BZX,0,X,X,2", "^BZB,1,N,N,0", DisplayName = "^BZ below the range")]
        [DataRow("^BZN,32001,N,N,4", "^BZN,32000,N,N,0", DisplayName = "^BZ above the range")]
        [DataRow("^B5", "^BZB,40,N,N,1", DisplayName = "^B5 omitted")]
        [DataRow("^B5,,,", "^BZB,40,N,N,1", DisplayName = "^B5 empty")]
        [DataRow("^B5R,50,Y,Y", "^BZR,50,Y,Y,1", DisplayName = "^B5 set")]
        [DataRow("^B5X,0,X,X", "^BZB,1,N,N,1", DisplayName = "^B5 below the range")]
        [DataRow("^B5N,10000", "^BZN,9999,N,N,1", DisplayName = "^B5 above the range")]
        [DataRow("^BR", "^BRR,1,,1,25,22", DisplayName = "^BR omitted")]
        [DataRow("^BR,,,,,", "^BRR,1,,1,25,22", DisplayName = "^BR empty")]
        [DataRow("^BRB,6,4,2,50,8", "^BRB,6,4,2,50,8", DisplayName = "^BR set")]
        [DataRow("^BRN,12,10,1,32000,2", "^BRN,12,10,1,32000,2", DisplayName = "^BR at the limits")]
        [DataRow("^BRX,0,0,0,0,0", "^BRR,1,1,1,1,2", DisplayName = "^BR below the range")]
        [DataRow("^BRN,13,11,3,32001,23", "^BRN,1,10,2,32000,22", DisplayName = "^BR above the range")]
        [DataRow("^BRN,6,,,,5", "^BRN,6,,1,25,6", DisplayName = "^BR odd segments")]
        [DataRow("^BF", "^BFB,40,0", DisplayName = "^BF omitted")]
        [DataRow("^BF,,", "^BFB,40,0", DisplayName = "^BF empty")]
        [DataRow("^BFI,6,33", "^BFI,6,33", DisplayName = "^BF set")]
        [DataRow("^BFX,0,-1", "^BFB,1,0", DisplayName = "^BF below the range")]
        [DataRow("^BFN,10000,34", "^BFN,9999,0", DisplayName = "^BF above the range")]
        [DataRow("^BB", "^BBB,8,Y,,,F", DisplayName = "^BB omitted")]
        [DataRow("^BB,,,,,", "^BBB,8,Y,,,F", DisplayName = "^BB empty")]
        [DataRow("^BBR,5,N,61,22,A", "^BBR,5,N,61,22,A", DisplayName = "^BB mode A")]
        [DataRow("^BBI,5,Y,10,3,E", "^BBI,5,Y,10,3,E", DisplayName = "^BB mode E")]
        [DataRow("^BBX,1,X,1,1,X", "^BBB,2,N,2,2,F", DisplayName = "^BB below the range")]
        [DataRow("^BBN,32001,Y,63,5,F", "^BBN,32000,Y,62,4,F", DisplayName = "^BB above the range")]
        [DataRow("^BBN,8,Y,63,23,A", "^BBN,8,Y,62,22,A", DisplayName = "^BB above the range of mode A")]
        [DataRow("^BBN,8,Y,5,0,A", "^BBN,8,Y,5,1,A", DisplayName = "^BB rows below the range of mode A")]
        [DataRow("^B4", "^B4B,40,N,A", DisplayName = "^B4 omitted")]
        [DataRow("^B4,,,", "^B4B,40,N,A", DisplayName = "^B4 empty")]
        [DataRow("^B4I,20,A,5", "^B4I,20,A,5", DisplayName = "^B4 line above")]
        [DataRow("^B4N,20,B,0", "^B4N,20,B,0", DisplayName = "^B4 line below")]
        [DataRow("^B4X,0,X,-1", "^B4B,1,N,A", DisplayName = "^B4 below the range")]
        [DataRow("^B4N,32001,N,6", "^B4N,32000,N,A", DisplayName = "^B4 above the range")]
        [DataRow("^BT", "^BTB,,2,,,", DisplayName = "^BT omitted")]
        [DataRow("^BT,,,,,", "^BTB,,2,,,", DisplayName = "^BT empty")]
        [DataRow("^BTI,3,2.5,70,4,6", "^BTI,3,2.5,70,4,6", DisplayName = "^BT set")]
        [DataRow("^BTX,0,1.9,0,0,0", "^BTB,1,2,1,1,1", DisplayName = "^BT below the range")]
        [DataRow("^BTN,11,3.1,10000,11,256", "^BTN,10,3,9999,10,255", DisplayName = "^BT above the range")]
        public void CommandReadsItsParameters(string command, string expected)
        {
            ZplFieldDataElementBase element = SingleElement<ZplFieldDataElementBase>($"^XA^FWB^BY3,2.5,40^FO10,20{command}^FH^FD1_32^FS^XZ");
            string[] rendered = [.. element.Render()];

            Assert.AreEqual("^FO10,20", rendered[0]);
            Assert.AreEqual(expected, rendered[^2]);
            Assert.AreEqual("^FH^FD1_32^FS", rendered[^1]);

            // The two commands without ^BY have their own widths
            if (element is not ZplBarcodeDataBar and not ZplBarcodeTlc39)
            {
                Assert.AreEqual(element is ZplBarcodeMicroPdf417 ? "^BY3" : "^BY3,2.5", rendered[1]);
            }
        }

        /// <summary>
        /// Without a ^BY the height of a row is 10 dots.
        /// </summary>
        [TestMethod]
        public void MicroPdf417WithoutHeightHasRowsOfTenDots()
        {
            Assert.AreEqual(10, SingleElement<ZplBarcodeMicroPdf417>("^XA^FO10,10^BFN^FD123^FS^XZ").Height);
        }

        private static T SingleElement<T>(string zpl) where T : ZplElementBase
        {
            AnalyzeInfo analyzeInfo = new ZplAnalyzer(new PrinterStorage()).Analyze(zpl);

            Assert.IsEmpty(analyzeInfo.Errors, string.Join(Environment.NewLine, analyzeInfo.Errors));
            Assert.IsEmpty(analyzeInfo.UnknownCommands, string.Join(" ", analyzeInfo.UnknownCommands));

            return analyzeInfo.LabelInfos.SelectMany(o => o.ZplElements).OfType<T>().Single();
        }

        private static byte[] Render(ZplElementBase element)
        {
            using PrinterStorage storage = new();
            return Common.Render(storage, [element]);
        }
    }
}
