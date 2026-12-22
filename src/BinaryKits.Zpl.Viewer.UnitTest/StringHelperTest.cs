using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Viewer.ElementDrawers;
using BinaryKits.Zpl.Viewer.Helpers;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    [TestClass]
    public class StringHelperTest
    {
        /// <summary>
        /// Test for label containing extended ascii character
        /// </summary>
        [TestMethod]
        public void ExtendedASCIICharacter()
        {
            DrawerOptions options = Common.CreateFixedFontOptions();

            HashSet<(int X, int Y)> expected = Common.RenderInk("^XA^CI28^CF0,300^FO10,10^FDQté^FS^XZ", options);
            HashSet<(int X, int Y)> withoutAccent = Common.RenderInk("^XA^CI28^CF0,300^FO10,10^FDQte^FS^XZ", options);

            Assert.IsFalse(expected.SetEquals(withoutAccent), "é has its own glyph");
            CollectionAssert.AreEquivalent(expected.ToList(), Common.RenderInk(Common.LoadZPL("extended_ascii"), options).ToList());
        }

        [TestMethod]
        [DataRow("plain", "plain", DisplayName = "no escape")]
        [DataRow("", "", DisplayName = "empty")]
        [DataRow("a_41b", "aAb", DisplayName = "escape in the middle")]
        [DataRow("_41_42", "AB", DisplayName = "only escapes")]
        [DataRow("_6a_6A", "jj", DisplayName = "digits in any case")]
        [DataRow("_C3_A9_E8_A5_BF", "é西", DisplayName = "multi-byte characters")]
        [DataRow("é_41西", "éA西", DisplayName = "escape between unescaped non-ASCII")]
        [DataRow("_F0_9F_98_80", "\U0001F600", DisplayName = "supplementary character")]
        [DataRow("_41\U0001F600_42\U0001F601", "A\U0001F600B\U0001F601", DisplayName = "unescaped supplementary characters")]
        [DataRow("_4", "_4", DisplayName = "one digit at the end")]
        [DataRow("a_", "a_", DisplayName = "indicator at the end")]
        [DataRow("_4G_G4", "_4G_G4", DisplayName = "not hex")]
        [DataRow("_+1_ 1", "_+1_ 1", DisplayName = "sign and space are not hex digits")]
        [DataRow("__41", "_A", DisplayName = "escaped after a stray indicator")]
        [DataRow("_5F41", "_41", DisplayName = "escaped indicator starts no escape")]
        [DataRow("_FF", "\uFFFD", DisplayName = "invalid UTF-8")]
        public void ReplaceHexEscapesUtf8(string text, string expected)
        {
            Assert.AreEqual(expected, text.ReplaceHexEscapes('_', InternationalFont.UTF8));
        }

        [TestMethod]
        [DataRow(InternationalFont.ZCP850, "_82", "é")]
        [DataRow(InternationalFont.ZCP850_6, "_82", "é")]
        [DataRow(InternationalFont.ZCP850_13, "_82", "é")]
        [DataRow(InternationalFont.ZCP1250, "_A3", "Ł")]
        [DataRow(InternationalFont.ZCP1251, "_C6", "Ж")]
        [DataRow(InternationalFont.ZCP1252, "_80", "€")]
        [DataRow(InternationalFont.ZCP1253, "_D9", "Ω")]
        [DataRow(InternationalFont.ZCP1254, "_DD", "İ")]
        [DataRow(InternationalFont.ZCP1255, "_E0", "א")]
        [DataRow(InternationalFont.UTF16_BE, "x_89_7F", "x西")]
        [DataRow(InternationalFont.UTF16_LE, "x_7F_89", "x西")]
        [DataRow(InternationalFont.UTF16_BE, "\U0001F600_00_41", "\U0001F600A")]
        [DataRow(InternationalFont.UTF16_LE, "\U0001F600_41_00", "\U0001F600A")]
        public void ReplaceHexEscapesUsesTheCharacterSet(InternationalFont internationalFont, string text, string expected)
        {
            Assert.AreEqual(expected, text.ReplaceHexEscapes('_', internationalFont));
        }

        [TestMethod]
        public void ReplaceHexEscapesTakesAnyIndicator()
        {
            Assert.AreEqual("Qté_41", @"Qt\82_41".ReplaceHexEscapes('\\', InternationalFont.ZCP850));
        }

        /// <summary>
        /// Text goes through the character set even without an escape.
        /// </summary>
        [TestMethod]
        [DataRow("é西")]
        [DataRow("_82西")]
        public void ReplaceHexEscapesDropsCharactersOutsideTheCharacterSet(string text)
        {
            Assert.AreEqual("é?", text.ReplaceHexEscapes('_', InternationalFont.ZCP850));
        }

        // Zebra ZPL II Programming Guide, ^CI International Character Sets table
        [TestMethod]
        [DataRow(0, "#@[¢]^`{|}~")]
        [DataRow(1, "#@⅓¢⅔^`¼½¾~")]
        [DataRow(2, "£@[¢]^`{|}~")]
        [DataRow(3, "ƒ§[Ĳ]^`{ĳ}~")]
        [DataRow(4, "#@ÆØÅ^`æøå~")]
        [DataRow(5, "ÜÉÄÖÅÜéäöåü")]
        [DataRow(6, "#§ÄÖÜ^`äöüß")]
        [DataRow(7, "£à[ç]^`é|ùè")]
        [DataRow(8, "#àâçêîôéùèû")]
        [DataRow(9, "£§[çé^ùàòèì")]
        [DataRow(10, "#§¡Ñ¿^`{ñç~")]
        [DataRow(11, "£ÉÄÖÜ^äëïöü")]
        [DataRow(12, "#@[¥]^`{|}~")]
        [DataRow(13, @"#@[\]^`{|}~")]
        [DataRow(27, "#@[¢]^`{|}~")]
        [DataRow(28, "#@[¢]^`{|}~")]
        public void ApplyInternationalCharacterSetReplacesNationalPositions(int characterSet, string expected)
        {
            const string nationalPositions = @"#@[\]^`{|}~";

            Assert.AreEqual($"A{expected}é", $"A{nationalPositions}é".ApplyInternationalCharacterSet("0", (InternationalFont)characterSet));
        }

        [TestMethod]
        [DataRow("A", "¢")]
        [DataRow("H", "¢")]
        [DataRow("P", "¢")]
        [DataRow("V", "¢")]
        [DataRow("Z", @"\")]
        [DataRow("1", @"\")]
        [DataRow("GS", @"\")]
        public void ApplyInternationalCharacterSetOnlyChangesResidentFonts(string fontName, string expected)
        {
            Assert.AreEqual(expected, @"\".ApplyInternationalCharacterSet(fontName, InternationalFont.ZCP850));
        }
    }
}
