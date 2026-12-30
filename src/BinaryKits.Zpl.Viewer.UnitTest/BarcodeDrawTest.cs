using BinaryKits.Zpl.Viewer.ElementDrawers;

using CodeGlyphX;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Exact dots of all barcodes. The reference images pin them; the decoding, rotation and guard bar tests check
    /// independently that they are right.
    /// </summary>
    [TestClass]
    public sealed class BarcodeDrawTest
    {
        /// <summary>
        /// Barcode command ({0} is the orientation) and field data by reference image name
        /// </summary>
        private static readonly Dictionary<string, string> symbologies = new()
        {
            ["ansi-codabar"] = "^BY2,3^BK{0},N,60,Y,N,A,B^FD123^FS",
            ["aztec"] = "^BO{0},4^FDHELLO AZTEC^FS",
            ["codablock-a"] = "^BY1,3^BB{0},12,Y,5,2,A^FDABCD4^FS",
            ["codablock-f"] = "^BY2^BB{0},8,Y,4,3,F^FDABCD1234^FS",
            ["code11"] = "^BY2,3^B1{0},N,60,Y,N^FD123-45^FS",
            ["code39"] = "^BY2,3^B3{0},N,60,Y,N^FDAB1^FS",
            ["code49"] = "^BY2^B4{0},10,B,A^FDCODE 49^FS",
            ["code93"] = "^BY2^BA{0},60,Y,N^FDAB1^FS",
            ["code128"] = "^BY2^BC{0},60,Y,N,N^FDABC123^FS",
            ["databar"] = "^BR{0},1,2^FD0950110153001^FS",
            ["databar-expanded-stacked"] = "^BR{0},6,2,1,,4^FD0109501101530010392^FS",
            ["datamatrix"] = "^BX{0},5,200^FDHELLO DATA^FS",
            ["ean8"] = "^BY2^B8{0},60,Y,N^FD1234567^FS",
            ["ean13"] = "^BY2^BE{0},60,Y,N^FD123456789012^FS",
            ["gs1-composite"] = "^BR{0},11,1,1,40^FD0109501101530010|10ABC123^FS",
            ["industrial-2of5"] = "^BY2,3^BI{0},60,Y,N^FD123^FS",
            ["intelligent-mail"] = "^BY1^BZ{0},40,Y,N,3^FD01234567094987654321^FS",
            ["interleaved-2of5"] = "^BY2,3^B2{0},60,Y,N,N^FD123456^FS",
            ["logmars"] = "^BY2,3^BL{0},60,N^FDAB1^FS",
            ["micropdf417"] = "^BY2^BF{0},6,8^FDHELLO MICRO^FS",
            ["msi"] = "^BY2,3^BM{0},B,60,Y,N^FD1234^FS",
            ["pdf417"] = "^BY2^B7{0},6,2,2^FDHELLO PDF^FS",
            ["planet"] = "^BY1^B5{0},40,Y,N^FD12345678901^FS",
            ["plessey"] = "^BY2,3^BP{0},Y,60,Y,N^FD1A^FS",
            ["postnet"] = "^BY2^BZ{0},40,Y,N^FD12345^FS",
            ["qrcode"] = "^BQ{0},2,4^FDQA,HELLO QR^FS",
            ["standard-2of5"] = "^BY2,3^BJ{0},60,Y,N^FD1234^FS",
            ["tlc39"] = "^BT{0},1,2,40,1,4^FD123456,ABC123^FS",
            ["upc-a"] = "^BY2^BU{0},60,Y,N,Y^FD12345678901^FS",
            ["upc-e"] = "^BY2^B9{0},60,Y,N,Y^FD1230000045^FS",
            ["upc-extension"] = "^BY2^BS{0},60,Y,Y^FD12345^FS"
        };

        public static IEnumerable<string> SymbologyNames => symbologies.Keys;

        /// <summary>
        /// ^FO in the first row and ^FT in the second row, for the orientations N, R, I and B
        /// </summary>
        [TestMethod]
        [DynamicData(nameof(SymbologyNames))]
        public void PlacementMatchesGoldenImage(string symbology)
        {
            (int X, int Y)[] typesetOrigins = [(20, 220), (60, 30), (240, 60), (220, 240)];
            string zpl = "";

            for (int i = 0; i < 4; i++)
            {
                string barcode = string.Format(symbologies[symbology], "NRIB"[i]);
                (int x, int y) = typesetOrigins[i];

                zpl += $"^FO{40 + i * 260},40{barcode}^FT{x + i * 260},{y + 260}{barcode}";
            }

            GoldenImage.AssertMatches($"barcode-{symbology}", Render(zpl, width: 130, height: 68));
        }

        [TestMethod]
        [DataRow("barcode-code128-modes",
            "^BCN,40,Y,N,N,N^FD>:ABC>5123456>6d^FS",
            "^BCN,40,Y,N,N,A^FDAbc123456x^FS",
            "^BCN,40,Y,N,N,D^FD(01)12345678901231^FS",
            "^BCN,40,Y,N,N,U^FD0012345678901234567^FS",
            "^BCN,40,Y,N,Y,N^FD>;>80012345678901234567^FS",
            "^BCN,40,Y,Y,N,N^FD>9AB12^FS")]
        [DataRow("barcode-check-digits",
            "^B1N,Y,40,Y,N^FD123-45^FS",
            "^B2N,40,Y,N,Y^FD12345^FS",
            "^B3N,Y,40,Y,N^FDAB1^FS",
            "^BMN,A,40,Y,N,N^FD1234^FS",
            "^BMN,C,40,Y,N,Y^FD1234^FS",
            "^BMN,D,40,Y,N,Y^FD1234^FS")]
        [DataRow("barcode-line-above",
            "^BEN,40,Y,Y^FD123456789012^FS",
            "^B8N,40,Y,Y^FD1234567^FS",
            "^BUN,40,Y,Y,Y^FD12345678901^FS",
            "^B9N,40,Y,Y,Y^FD1230000045^FS",
            "^BSN,40,Y,N^FD12^FS",
            "^BLN,40,Y^FDAB1^FS",
            "^B3N,N,40,Y,Y^FDAB1^FS")]
        [DataRow("barcode-no-line",
            "^BEN,40,N^FD123456789012^FS",
            "^B8N,40,N^FD1234567^FS",
            "^BUN,40,N,N,N^FD12345678901^FS",
            "^B9N,40,N,N,N^FD1230000045^FS",
            "^BSN,40,N^FD12345^FS",
            "^BCN,40,N^FDABC^FS")]
        public void ModesMatchGoldenImage(string name, params string[] barcodes)
        {
            string zpl = string.Concat(barcodes.Select((barcode, i) => $"^FO40,{30 + i * 80}^BY2,3{barcode}"));
            byte[] png = Render(zpl, width: 80, height: 75);
            HashSet<(int X, int Y)> ink = Common.DecodeInk(png);

            // Data that cannot be encoded draws nothing
            for (int i = 0; i < barcodes.Length; i++)
            {
                Assert.Contains((40, 30 + i * 80), ink, barcodes[i]);
            }

            GoldenImage.AssertMatches(name, png);
        }

        /// <summary>
        /// Every type and mode of the commands with stacked symbols, in two columns
        /// </summary>
        [TestMethod]
        [DataRow("barcode-databar-types",
            "^BRN,1,2^FD0950110153001^FS",
            "^BRN,2,2^FD0950110153001^FS",
            "^BRN,3,2^FD0950110153001^FS",
            "^BRN,4,2,2^FD0950110153001^FS",
            "^BRN,5,2^FD0950110153001^FS",
            "^BRN,6,2^FH^FD010950110153001010ABC_1D21XYZ^FS",
            "^BRN,7,2^FD12345678901^FS",
            "^BRN,8,2^FD1230000045^FS",
            "^BRN,9,2^FD123456789012^FS",
            "^BRN,10,2^FD1234567^FS",
            "^BRN,11,2,1,40^FD0109501101530010|10ABC123^FS",
            "^BRN,12,1,1,40^FD0109501101530010|10ABC123^FS",
            "^BRN,1,2^FD0950110153001|10ABC123^FS",
            "^BRN,9,2^FD123456789012|10ABC123^FS")]
        [DataRow("barcode-postal-types",
            "^BZN,40,Y,N,0^FD123456789^FS",
            "^BZN,40,Y,Y,0^FD12345678901^FS",
            "^BZN,40,N,N,1^FD12345678901^FS",
            "^BZN,40,Y,N,3^FD0123456709498765432101234567891^FS")]
        [DataRow("barcode-codablock-modes",
            "^BBN,10,Y,,,A^FDABCD^FS",
            "^BBN,10,N,5,,A^FDABCD4567^FS",
            "^BBN,10,Y,5,3,A^FDABCD4^FS",
            "^BBN,10,Y,6,4,F^FDCODABLOCK F 1234567890^FS",
            "^BBN,10^FDCODABLOCK^FS",
            "^BBN,10,Y,8,2,E^FD0109501101530010^FS",
            "^BBN,10,Y,8,2,F^FH^FD_8010ABC_8021X^FS")]
        [DataRow("barcode-code49-modes",
            "^B4N,10,N,A^FDCODE 49^FS",
            "^B4N,10,A,A^FD123456789^FS",
            "^B4N,10,B,0^FDCODE 49^FS",
            "^B4N,10,B,2^FD12345^FS")]
        public void StackedModesMatchGoldenImage(string name, params string[] barcodes)
        {
            string zpl = string.Concat(barcodes.Select((barcode, i) => $"^FO{40 + i % 2 * 640},{40 + i / 2 * 220}^BY2,3{barcode}"));
            byte[] png = Render(zpl, width: 160, height: (barcodes.Length + 1) / 2 * 27.5);
            HashSet<(int X, int Y)> ink = Common.DecodeInk(png);

            // Data that cannot be encoded draws nothing
            for (int i = 0; i < barcodes.Length; i++)
            {
                Assert.IsTrue(ink.Any(o => o.X / 640 == i % 2 && o.Y / 220 == i / 2), barcodes[i]);
            }

            GoldenImage.AssertMatches(name, png);
        }

        /// <summary>
        /// Sizes that the command does not have
        /// </summary>
        [TestMethod]
        [DataRow(6, "2", "2,2,40,2,4")]
        [DataRow(8, "2", "2,2,40,2,4")]
        [DataRow(12, "3", "2,2,60,2,4")]
        [DataRow(24, "6", "4,2,120,4,8")]
        public void DefaultSizesDependOnThePrintDensity(int dpmm, string dataBarMagnification, string tlc39Sizes)
        {
            CollectionAssert.AreEqual(
                Render($"^FO40,40^BRN,1,{dataBarMagnification}^FD0950110153001^FS", dpmm: dpmm),
                Render("^FO40,40^BRN^FD0950110153001^FS", dpmm: dpmm));
            CollectionAssert.AreEqual(
                Render($"^FO40,40^BTN,{tlc39Sizes}^FD123456,ABC123^FS", dpmm: dpmm),
                Render("^FO40,40^BTN^FD123456,ABC123^FS", dpmm: dpmm));
        }

        [TestMethod]
        public void PlanetCommandMatchesPostalCommand()
        {
            CollectionAssert.AreEqual(
                Render("^FO40,40^BZN,40,Y,N,1^FD12345678901^FS"),
                Render("^FO40,40^B5N,40,Y,N^FD12345678901^FS"));
        }

        [TestMethod]
        [DataRow("^BJN,40^FD12A^FS")]
        [DataRow("^BJN,40^FD^FS")]
        [DataRow("^BPN,N,40^FD12G^FS")]
        [DataRow("^BPN,N,40^FD^FS")]
        [DataRow("^BZN,40,Y^FD1234^FS", DisplayName = "POSTNET with 4 digits")]
        [DataRow("^BZN,40,Y,N,1^FD123^FS", DisplayName = "PLANET with 3 digits")]
        [DataRow("^BZN,40,Y,N,3^FD1234567890^FS", DisplayName = "Intelligent Mail with 10 digits")]
        [DataRow("^B5N,40,Y^FD1234567890A^FS")]
        [DataRow("^B5N,40,Y^FD^FS")]
        [DataRow("^BRN,1^FD12345678901234567^FS")]
        [DataRow("^BRN,1^FDABC^FS")]
        [DataRow("^BRN,6^FD(01)09501101530010^FS", DisplayName = "^BR with parentheses")]
        [DataRow("^BRN,11^FD0109501101530010^FS", DisplayName = "^BR without its two-dimensional part")]
        [DataRow("^BRN,1^FD^FS")]
        [DataRow("^BFN,5,0^FDA TEXT THAT IS TOO LONG FOR THE SMALLEST SYMBOL^FS")]
        [DataRow("^BFN,5,0^FD^FS")]
        [DataRow("^BBN,8,Y,5,,A^FDabc^FS")]
        [DataRow("^BBN,8,Y,2,2,F^FDABC^FS", DisplayName = "^BB with two columns")]
        [DataRow("^BBN,8^FD^FS")]
        [DataRow("^B4N,8,B^FH^FDA_82^FS")]
        [DataRow("^B4N,8,B^FD^FS")]
        [DataRow("^BTN^FD12345^FS")]
        [DataRow("^BTN^FDABCDEF^FS")]
        [DataRow("^BTN^FD^FS")]
        public void InvalidDataDrawsNothing(string barcode)
        {
            // The label goes on after the field, from the same default position
            const string before = "^FT20,300^BY2^BCN,60,N^FDABC^FS";
            const string after = "^FT^BCN,60,N^FDABC^FS";

            CollectionAssert.AreEqual(Render(before + after), Render($"{before}^FO40,40{barcode}{after}"));
        }

        [TestMethod]
        [DataRow("^BJN,60^FD1234^FS")]
        [DataRow("^BPN,N,60^FD1A^FS")]
        [DataRow("^BZN,40^FD12345^FS")]
        [DataRow("^B5N,40^FD12345678901^FS")]
        [DataRow("^BRN,1^FD0950110153001^FS")]
        [DataRow("^BFN,6,8^FDHELLO MICRO^FS")]
        [DataRow("^BBN,8,Y,6,3,F^FDABCD1234^FS")]
        [DataRow("^B4N,10,B^FDCODE 49^FS")]
        [DataRow("^BTN^FD123456,ABC123^FS")]
        public void DefaultPositionFollowsTheFieldBefore(string barcode)
        {
            // The last module of a Code 128 is a bar
            const string before = "^FT20,300^BY2^BCN,60,N^FDABC^FS";
            int x = Common.DecodeInk(Render(before)).Max(o => o.X) + 1;

            CollectionAssert.AreEqual(Render($"{before}^FT{x},300{barcode}"), Render($"{before}^FT{barcode}"));
            CollectionAssert.AreNotEqual(Render(before), Render($"{before}^FT{barcode}"));
        }

        [TestMethod]
        [DataRow("^BJN,60^FD1234^FS", "^BJN,60^FH^FD_31234^FS")]
        [DataRow("^BPN,N,60^FD1A^FS", "^BPN,N,60^FH^FD1_41^FS")]
        [DataRow("^BZN,40,Y^FD12345^FS", "^BZN,40,Y^FH^FD_312345^FS")]
        [DataRow("^B5N,40,Y^FD12345678901^FS", "^B5N,40,Y^FH^FD_312345678901^FS")]
        [DataRow("^BRN,1^FD0950110153001^FS", "^BRN,1^FH^FD_30950110153001^FS")]
        [DataRow("^BFN,6,8^FDHELLO^FS", "^BFN,6,8^FH^FD_48ELLO^FS")]
        [DataRow("^BBN,8,Y,6,3,F^FDABCD1234^FS", "^BBN,8,Y,6,3,F^FH^FD_41BCD1234^FS")]
        [DataRow("^B4N,10,B^FDCODE 49^FS", "^B4N,10,B^FH^FD_43ODE 49^FS")]
        [DataRow("^BTN^FD123456,ABC123^FS", "^BTN^FH^FD_3123456_2CABC123^FS")]
        public void HexEscapesAreDecoded(string plain, string escaped)
        {
            CollectionAssert.AreEqual(Render("^FO40,60" + plain), Render("^FO40,60" + escaped));
        }

        /// <summary>
        /// The first row alone is 320000 dots high, an image of the symbol would need gigabytes.
        /// </summary>
        [TestMethod]
        public void RowsCanBeHigherThanTheLabel()
        {
            HashSet<(int X, int Y)> ink = Common.DecodeInk(Render("^FO0,0^BY10^BBN,32000,Y,4,4,F^FDABCD1234^FS", width: 20, height: 20));

            Assert.Contains((0, 159), ink);
        }

        /// <summary>
        /// FNC1 is the byte 80 in every character set.
        /// </summary>
        [TestMethod]
        public void CodablockFunctionCharactersDoNotDependOnTheCharacterSet()
        {
            const string barcode = "^FO40,40^BBN,8,Y,8,2,F^FH^FD_8010ABC_8021X^FS";
            byte[] expected = Render(barcode);

            Assert.IsNotEmpty(Common.DecodeInk(expected));
            CollectionAssert.AreEqual(expected, Render("^CI28" + barcode));
        }

        /// <summary>
        /// Odd sizes round the center of rotation; the ratio 2.5 gives 7 dots for the wide bars of a 3 dot module.
        /// </summary>
        [TestMethod]
        public void OddSizesMatchGoldenImage()
        {
            string zpl = "";

            for (int i = 0; i < 4; i++)
            {
                char orientation = "NRIB"[i];
                zpl += $"^FO{40 + i * 330},40^BY3,2.5^B3{orientation},N,41,Y,N^FDA^FS";
                zpl += $"^FO{40 + i * 330},380^BY3^BC{orientation},41,Y,N,N^FDA1^FS";
            }

            GoldenImage.AssertMatches("barcode-odd-sizes", Render(zpl, width: 165, height: 88));
        }

        /// <summary>
        /// ^FT positions above the label are clamped to its top edge.
        /// </summary>
        [TestMethod]
        public void TypesetAboveTheLabelStartsAtItsTop()
        {
            string barcode = "^BY2^BCN,60,N^FDABC^FS";

            CollectionAssert.AreEqual(Render("^FO30,0" + barcode), Render("^FT30,10" + barcode));
        }

        /// <summary>
        /// After outline text the next position is a fraction of a dot, which must not change the bar widths.
        /// </summary>
        [TestMethod]
        public void BarcodeAfterTextKeepsItsBarWidths()
        {
            const string text = "^FT20,100^A0N,40,30^FDHI^FS";
            const string barcode = "^BY2^BCN,60,N^FDABC^FS";

            HashSet<(int X, int Y)> actual = Common.DecodeInk(Render($"{text}^FT{barcode}"));
            actual.ExceptWith(Common.DecodeInk(Render(text)));
            int x = actual.Min(o => o.X);

            CollectionAssert.AreEquivalent(
                Common.DecodeInk(Render($"^FT{x},100{barcode}")).ToList(),
                actual.ToList());
        }

        [TestMethod]
        [DataRow(6)]
        [DataRow(8)]
        [DataRow(12)]
        public void MaxiCodeMatchesGoldenImage(int dpmm)
        {
            const string zpl =
                "^FO10,10^BD4^FDHELLO MAXI^FS" +
                "^FT400,380^BD2^FH^FD001840152382802[)>_1E01_1D961Z00004951_1DUPSN_1D06X610_1D159_1D1234567_1D1/1_1D_1DY_1D634 ALPHA DR_1DPITTSBURGH_1DPA_1E_04^FS";

            GoldenImage.AssertMatches($"barcode-maxicode-{dpmm}dpmm", Render(zpl, width: 800.0 / dpmm, height: 400.0 / dpmm, dpmm: dpmm));
        }

        [TestMethod]
        [DataRow("^BY2,3^BKN,N,60,N,N^FD123^FS", SymbolFormat.Codabar, "123")]
        [DataRow("^BY2,3^BKN,N,60,N,N,B,C^FD123^FS", SymbolFormat.Codabar, "123")]
        [DataRow("^BY2,3^BKN,N,60,N,N,d,a^FD123^FS", SymbolFormat.Codabar, "123", DisplayName = "Codabar with lowercase start and stop")]
        [DataRow("^BY2,3^BKN,N,60,N,N^FDC123D^FS", SymbolFormat.Codabar, "123", DisplayName = "Codabar with start and stop in the data")]
        [DataRow("^BON,4^FDHELLO AZTEC^FS", SymbolFormat.Aztec, "HELLO AZTEC")]
        [DataRow("^BY2,3^B3N,N,60,N^FDAB1^FS", SymbolFormat.Code39, "AB1")]
        [DataRow("^BY3,2.5^B3N,N,41,N^FH^FD_41B1^FS", SymbolFormat.Code39, "AB1")]
        [DataRow("^BY2,3^BLN,60,N^FDAB1^FS", SymbolFormat.Code39, "AB1M", DisplayName = "LOGMARS with check digit")]
        [DataRow("^BY2^BAN,60,N^FDAB1^FS", SymbolFormat.Code93, "AB1")]
        [DataRow("^BY2^BCN,60,N^FDABC123^FS", SymbolFormat.Code128, "ABC123")]
        [DataRow("^BY2^BCN,60,N^FD>:ABC>5123456>6d^FS", SymbolFormat.Code128, "ABC123456d", DisplayName = "Code 128 subsets")]
        [DataRow("^BY2^BCN,60,N,N,N,A^FDAbc123456x^FS", SymbolFormat.Code128, "Abc123456x", DisplayName = "Code 128 automatic")]
        [DataRow("^BXN,5,200^FDHELLO DATA^FS", SymbolFormat.DataMatrix, "HELLO DATA")]
        [DataRow("^BXN,5,200,26,12,,,2^FDHELLO DATA^FS", SymbolFormat.DataMatrix, "HELLO DATA", DisplayName = "Data Matrix rectangle")]
        [DataRow("^BXN,5,200^FD_10109506000134352^FS", SymbolFormat.DataMatrix, "\u001d0109506000134352", DisplayName = "GS1 Data Matrix")]
        [DataRow("^BXN,5,200^FH\\^FD_1010950600013435210ABC\\1D21XYZ9^FS", SymbolFormat.DataMatrix, "\u001d010950600013435210ABC\u001d21XYZ9", DisplayName = "GS1 Data Matrix with a separator")]
        [DataRow("^BY2^B8N,60,N^FD1234567^FS", SymbolFormat.Ean, "12345670")]
        [DataRow("^BY2^BEN,60,N^FD123456789012^FS", SymbolFormat.Ean, "1234567890128")]
        [DataRow("^BY2,3^B2N,60,N^FD123456^FS", SymbolFormat.Itf, "123456")]
        [DataRow("^BY2,3^B2N,60,N^FD12345^FS", SymbolFormat.Itf, "012345", DisplayName = "Interleaved 2 of 5 padded to an even length")]
        [DataRow("^BY2,3^B2N,60,N,N,Y^FD1540014128876^FS", SymbolFormat.Itf14, "15400141288763", DisplayName = "Interleaved 2 of 5 with check digit")]
        [DataRow("^BY2,3^B2N,60,N,N,Y^FD87654321^FS", SymbolFormat.Itf, "0876543212", DisplayName = "Interleaved 2 of 5 padded for the check digit")]
        [DataRow("^BY2^B7N,6,2,2^FDHELLO PDF^FS", SymbolFormat.Pdf417, "HELLO PDF")]
        [DataRow("^BY2^B7N,9,5,4^FDHELLO PDF^FS", SymbolFormat.Pdf417, "HELLO PDF")]
        [DataRow("^BY1^B7N,6,3,1^FDA SYMBOL THAT IS HIGHER THAN WIDE AND HAS A SINGLE COLUMN^FS", SymbolFormat.Pdf417, "A SYMBOL THAT IS HIGHER THAN WIDE AND HAS A SINGLE COLUMN", DisplayName = "PDF417 higher than wide")]
        [DataRow("^BQN,2,4^FDQA,HELLO QR^FS", SymbolFormat.QrCode, "HELLO QR")]
        [DataRow("^CI28^BQN,2,4^FH^FDQA,_41BC _C3_A9^FS", SymbolFormat.QrCode, "ABC é")]
        [DataRow("^CI28^BQN,2,4^FH^FD_E3_81_93_E3_82_93world!^FS", SymbolFormat.QrCode, "こんworld!", DisplayName = "QR code without error correction and input mode")]
        [DataRow("^BQN,2,4^FH^FDQA,_5F41^FS", SymbolFormat.QrCode, "_41", DisplayName = "QR code with escaped indicator")]
        [DataRow("^BY2^BUN,60,N^FD12345678901^FS", SymbolFormat.UpcA, "123456789012")]
        [DataRow("^BY2^B9N,60,N^FD1230000045^FS", SymbolFormat.UpcE, "01234531")]
        [DataRow("^BY2^B9N,60,N^FD0123456^FS", SymbolFormat.UpcE, "01234565", DisplayName = "UPC-E with short data")]
        [DataRow("^BY2,3^BJN,60,N^FD123456^FS", SymbolFormat.Iata2Of5, "123456")]
        [DataRow("^BY2,3^BPN,N,60,N^FD12AB^FS", SymbolFormat.Plessey, "12AB")]
        [DataRow("^BY4^BZN,50^FD12345^FS", SymbolFormat.Postnet, "123455", DisplayName = "POSTNET with check digit")]
        [DataRow("^BY2^B5N,50^FD12345678901^FS", SymbolFormat.Planet, "123456789014", DisplayName = "PLANET with check digit")]
        [DataRow("^BY2^BZN,48,N,N,3^FD01234567094987654321^FS", SymbolFormat.UspsIntelligentMail, "01234567094987654321")]
        [DataRow("^BRN,1,2^FD0950110153001^FS", SymbolFormat.Gs1DataBarOmnidirectional, "\u001d0950110153001")]
        [DataRow("^BRN,3,2^FD0950110153001^FS", SymbolFormat.Gs1DataBarStacked, "\u001d0950110153001")]
        [DataRow("^BRN,4,2^FD0950110153001^FS", SymbolFormat.Gs1DataBarStackedOmnidirectional, "\u001d0950110153001")]
        [DataRow("^BRN,5,4^FD0950110153001^FS", SymbolFormat.Gs1DataBarLimited, "\u001d0950110153001")]
        [DataRow("^BRN,6,1^FH^FD010950110153001010ABC_1D21XYZ^FS", SymbolFormat.Gs1DataBarExpanded, "\u001d010950110153001010ABC\u001d21XYZ")]
        [DataRow("^BRN,6,2,1,,4^FD0109501101530010392^FS", SymbolFormat.Gs1DataBarExpandedStacked, "\u001d0109501101530010392")]
        [DataRow("^BRN,9,2^FD123456789012^FS", SymbolFormat.Ean, "1234567890128", DisplayName = "EAN-13 of a ^BR")]
        [DataRow("^BY2^BFN,6,8^FDHELLO MICRO^FS", SymbolFormat.MicroPdf417, "HELLO MICRO")]
        [DataRow("^BY2^BBN,10,Y,6,3,F^FDABCD1234^FS", SymbolFormat.CodablockF, "ABCD1234")]
        [DataRow("^BY2^B4N,10,N^FDCODE 49^FS", SymbolFormat.Code49, "CODE 49")]
        public void BarcodeIsReadable(string barcode, SymbolFormat format, string expected)
        {
            DrawerOptions options = Common.CreateFixedFontOptions();
            options.OpaqueBackground = true;

            // The scanner can miss bars that are low for the size of the label
            int height = format is SymbolFormat.Pdf417 or SymbolFormat.QrCode ? 50 : 20;
            ScanOptions scanOptions = ScanOptions.Robust(10000);
            scanOptions.Formats = [format];
            ScanResult result = SymbolScanner.Scan(Render("^FO60,60" + barcode, 60, height, options: options), scanOptions);

            Assert.HasCount(1, result.Symbols);

            // The decoder reports the leading FNC1 of GS1 data apart from the text
            string prefix = result.Symbols[0].PayloadProfile == SymbolPayloadProfile.Gs1 ? "\u001d" : "";
            Assert.AreEqual(expected, prefix + result.Symbols[0].Text);
        }

        [TestMethod]
        [DataRow("^BY2,3^BK{0},N,60,N,N,A,B^FD123^FS")]
        [DataRow("^BO{0},4^FDHELLO AZTEC^FS")]
        [DataRow("^BY2,3^B1{0},N,60,N^FD123-45^FS")]
        [DataRow("^BY3,2.5^B3{0},N,41,N^FDAB1^FS")]
        [DataRow("^BY2^BA{0},60,N^FDAB1^FS")]
        [DataRow("^BY3^BC{0},41,N^FDA1^FS")]
        [DataRow("^BX{0},5,200^FDHELLO DATA^FS")]
        [DataRow("^BY2^BE{0},60,N^FD123456789012^FS")]
        [DataRow("^BY2,3^BI{0},60,N^FD123^FS")]
        [DataRow("^BY2,3^B2{0},60,N^FD123456^FS")]
        [DataRow("^BY2,3^BM{0},B,60,N^FD1234^FS")]
        [DataRow("^BY2^B7{0},6,2,2^FDHELLO PDF^FS")]
        [DataRow("^BY2^BS{0},60,N^FD12345^FS")]
        [DataRow("^BY3,2.5^BJ{0},41,N^FD123^FS")]
        [DataRow("^BY3,2.5^BP{0},N,41,N^FD1A^FS")]
        [DataRow("^BY1^BZ{0},41^FD12345^FS")]
        [DataRow("^BY1^BZ{0},41,N,N,3^FD01234567094987654321^FS")]
        [DataRow("^BY1^B5{0},41^FD12345678901^FS")]
        [DataRow("^BR{0},1,1^FD0950110153001^FS")]
        [DataRow("^BR{0},4,3^FD0950110153001^FS")]
        [DataRow("^BR{0},6,2,1,,4^FD0109501101530010392^FS")]
        [DataRow("^BR{0},11,1,1,41^FD0109501101530010|10ABC123^FS")]
        [DataRow("^BY1^BF{0},5,8^FDHELLO MICRO^FS")]
        [DataRow("^BY1,3^BB{0},11,Y,5,2,A^FDABCD4^FS")]
        [DataRow("^BY1^BB{0},9,Y,6,3,F^FDABCD1234^FS")]
        [DataRow("^BY1^B4{0},9^FDCODE 49^FS")]
        [DataRow("^BT{0},1,2,41,1,3^FD123456,ABC123^FS")]
        public void OrientationRotatesTheSymbol(string barcode)
        {
            HashSet<(int X, int Y)> normal = GetSymbol('N');
            int width = normal.Max(o => o.X) + 1;
            int height = normal.Max(o => o.Y) + 1;

            CollectionAssert.AreEquivalent(normal.Select(o => (height - 1 - o.Y, o.X)).ToList(), GetSymbol('R').ToList(), "90°");
            CollectionAssert.AreEquivalent(normal.Select(o => (width - 1 - o.X, height - 1 - o.Y)).ToList(), GetSymbol('I').ToList(), "180°");
            CollectionAssert.AreEquivalent(normal.Select(o => (o.Y, width - 1 - o.X)).ToList(), GetSymbol('B').ToList(), "270°");

            // Dots relative to the top-left of the symbol
            HashSet<(int X, int Y)> GetSymbol(char orientation)
            {
                HashSet<(int X, int Y)> ink = Common.DecodeInk(Render("^FO40,40" + string.Format(barcode, orientation)));
                int x = ink.Min(o => o.X);
                int y = ink.Min(o => o.Y);

                return [.. ink.Select(o => (o.X - x, o.Y - y))];
            }
        }

        /// <summary>
        /// Sizes in modules of the smallest symbols, the same as those of bwip-js
        /// </summary>
        [TestMethod]
        [DataRow("^BXN,1,200^FDABC123^FS", 12, 12)]
        [DataRow("^BXN,1,200,,,,,2^FDABC123^FS", 18, 8)]
        [DataRow("^BXN,1,200,32,8^FDABC123^FS", 32, 8)]
        [DataRow("^BXN,1,200^FD_10109506000134352^FS", 16, 16)]
        [DataRow("^BXN,1,200^FH\\^FD_1010950600013435210ABC\\1D21XYZ9^FS", 20, 20)]
        public void DataMatrixIsSquareUnlessARectangleIsRequested(string barcode, int columns, int rows)
        {
            HashSet<(int X, int Y)> ink = Common.DecodeInk(Render("^FO40,40" + barcode));

            Assert.AreEqual(columns, ink.Max(o => o.X) - ink.Min(o => o.X) + 1);
            Assert.AreEqual(rows, ink.Max(o => o.Y) - ink.Min(o => o.Y) + 1);
        }

        [TestMethod]
        public void CodabarInterpretationLineShowsTheUnescapedData()
        {
            CollectionAssert.AreEqual(
                Render("^FO60,60^BY2,3^BKN,N,60,Y,N^FD123^FS"),
                Render("^FO60,60^BY2,3^BKN,N,60,Y,N^FH^FD_3123^FS"));
        }

        /// <summary>
        /// Below the bars only the guard patterns go on, whichever font draws the interpretation line.
        /// </summary>
        [TestMethod]
        [DataRow("^BEN,60,Y^FD123456789012^FS", new[] { 0, 2, 46, 48, 92, 94 })]
        [DataRow("^B8N,60,Y^FD1234567^FS", new[] { 0, 2, 32, 34, 64, 66 })]
        [DataRow("^B9N,60,Y^FD1230000045^FS", new[] { 0, 2, 46, 48, 50 })]
        public void GuardBarsGoOnBelowTheBars(string barcode, int[] expectedModules)
        {
            const int moduleWidth = 3;

            foreach (ZplTextRenderingMode mode in new[] { ZplTextRenderingMode.BitmapStrict, ZplTextRenderingMode.Outline })
            {
                HashSet<(int X, int Y)> ink = Common.DecodeInk(Render(
                    $"^FO60,40^BY{moduleWidth}{barcode}",
                    options: Common.CreateFixedFontOptions(mode)));

                int[] columns = [.. expectedModules.SelectMany(o => Enumerable.Range(60 + o * moduleWidth, moduleWidth))];
                CollectionAssert.AreEquivalent(columns, ink.Where(o => o.Y == 100).Select(o => o.X).ToArray(), mode.ToString());
            }
        }

        [TestMethod]
        public void InterpretationLineIsPrintedOnTheRequestedSide()
        {
            HashSet<(int X, int Y)> none = GetInk("N,N");
            HashSet<(int X, int Y)> below = GetInk("Y,N");
            HashSet<(int X, int Y)> above = GetInk("Y,Y");

            Assert.IsTrue(none.IsProperSubsetOf(below));
            Assert.IsTrue(none.IsProperSubsetOf(above));
            Assert.IsTrue(below.Except(none).All(o => o.Y >= 160), "below");
            Assert.IsTrue(above.Except(none).All(o => o.Y < 100), "above");

            static HashSet<(int X, int Y)> GetInk(string line)
            {
                return Common.DecodeInk(Render($"^FO60,100^BY2^BCN,60,{line}^FDABC^FS"));
            }
        }

        private static byte[] Render(string fields, double width = 100, double height = 50, int dpmm = 8, DrawerOptions options = null)
        {
            return Common.Render($"^XA{fields}^XZ", options ?? Common.CreateFixedFontOptions(), width, height, dpmm);
        }
    }
}
