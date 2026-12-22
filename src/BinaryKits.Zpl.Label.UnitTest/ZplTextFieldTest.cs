using BinaryKits.Zpl.Label.Elements;

using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace BinaryKits.Zpl.Label.UnitTest
{
    [TestClass]
    public sealed class ZplTextFieldTest
    {
        private const string Header = "^A0N,30,30\n^FO10,20\n";

        [TestMethod]
        [DataRow("plain text", null, "^FDplain text^FS", DisplayName = "plain")]
        [DataRow("a_b^c~d\\e", null, "^FDa_b c d e^FS", DisplayName = "command characters without ^FH")]
        [DataRow("a_b^c~d\\e", '_', "^FH^FDa_5Fb_5Ec_7Ed e^FS", DisplayName = "command characters with ^FH")]
        [DataRow("a_b^c~d\\e", '#', "^FH#^FDa#5Fb#5Ec#7Ed e^FS", DisplayName = "command characters with another indicator")]
        [DataRow("^^", '_', "^FH^FD_5E_5E^FS", DisplayName = "only command characters")]
        [DataRow("Straße 西瓜", '_', "^FH^FDStraße 西瓜^FS", DisplayName = "non-ASCII")]
        [DataRow("", null, "^FD^FS", DisplayName = "empty")]
        [DataRow(null, null, "^FD^FS", DisplayName = "null")]
        public void FieldDataIsSanitized(string text, char? hexadecimalIndicator, string expected)
        {
            ZplTextField textField = new(text, 10, 20, ZplConstants.Font.Default, hexadecimalIndicator: hexadecimalIndicator);

            Assert.AreEqual(Header + expected, textField.ToZplString());
        }

        [TestMethod]
        [DataRow(NewLineConversionMethod.ToSpace, "^FDa b  c^FS")]
        [DataRow(NewLineConversionMethod.ToEmpty, "^FDabc^FS")]
        [DataRow(NewLineConversionMethod.ToZplNewLine, "^FDa\\&b\\&\\&c^FS")]
        public void NewLinesAreConverted(NewLineConversionMethod newLineConversion, string expected)
        {
            ZplTextField plain = new("a\nb\n\nc", 10, 20, ZplConstants.Font.Default, newLineConversion);
            ZplTextField hexadecimal = new("a\nb\n\nc", 10, 20, ZplConstants.Font.Default, newLineConversion, '_');

            Assert.AreEqual(Header + expected, plain.ToZplString());
            Assert.AreEqual(Header + "^FH" + expected, hexadecimal.ToZplString());
        }

        [TestMethod]
        public void ReversePrintFollowsTheHexadecimalIndicator()
        {
            ZplTextField textField = new("A", 10, 20, ZplConstants.Font.Default, hexadecimalIndicator: '_', reversePrint: true);

            Assert.AreEqual(Header + "^FH^FR^FDA^FS", textField.ToZplString());
        }

        [TestMethod]
        [DataRow(FieldDirection.Horizontal, 0, "")]
        [DataRow(FieldDirection.Horizontal, 3, "^FPH,3\n")]
        [DataRow(FieldDirection.Vertical, 0, "^FPV,0\n")]
        [DataRow(FieldDirection.Reverse, 5, "^FPR,5\n")]
        public void FieldParameterIsRenderedWhenItIsNotTheDefault(FieldDirection fieldDirection, int characterGap, string expected)
        {
            ZplTextField textField = new("A", 10, 20, ZplConstants.Font.Default, fieldDirection: fieldDirection, characterGap: characterGap);

            Assert.AreEqual(Header + expected + "^FDA^FS", textField.ToZplString());
        }

        [TestMethod]
        [DataRow(FieldJustification.None, "^FO10,20")]
        [DataRow(FieldJustification.Left, "^FO10,20,0")]
        [DataRow(FieldJustification.Right, "^FO10,20,1")]
        [DataRow(FieldJustification.Auto, "^FO10,20,2")]
        public void FieldJustificationIsRenderedWhenItIsSet(FieldJustification fieldJustification, string expected)
        {
            ZplTextField textField = new("A", 10, 20, ZplConstants.Font.Default, fieldJustification: fieldJustification);

            Assert.AreEqual($"^A0N,30,30\n{expected}\n^FDA^FS", textField.ToZplString());
        }
    }
}
