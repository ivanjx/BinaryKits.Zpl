using BinaryKits.Zpl.Viewer.ElementDrawers;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Layout of ^FB, ^TB and ^FP with resident fonts, as the plain fields it has to look like. <see cref="Bitmap"/>
    /// is the bitmap path (6 dots per character), <see cref="Outline"/> the scalable font path. ^CI13 keeps every
    /// character as it is.
    /// </summary>
    [TestClass]
    public sealed class TextLayoutTest
    {
        private const string Bitmap = "^AAN,9,5";
        private const int BitmapHeight = 9;

        // H advances 18.3 dots, the space 8.3 dots
        private const string Outline = "^A0N,40,30";
        private const int OutlineHeight = 40;

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 30, 0)]
        [DataRow(Bitmap, BitmapHeight, 30, 4)]
        [DataRow(Outline, OutlineHeight, 90, 0)]
        [DataRow(Outline, OutlineHeight, 90, -5)]
        public void FieldBlockWrapsAtSpaces(string font, int height, int width, int lineSpace)
        {
            int pitch = height + lineSpace;

            AssertSameInk(
                Field(20, 30, font, "HH HH") + Field(20, 30 + pitch, font, "HI HH") + Field(20, 30 + 2 * pitch, font, "H"),
                $"^FO20,30{font}^FB{width},3,{lineSpace},L^FDHH HH HI HH H^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 100)]
        [DataRow(Outline, OutlineHeight, 300)]
        public void FieldBlockBreaksAtLineBreakSequences(string font, int height, int width)
        {
            AssertSameInk(
                Field(20, 30, font, "AB") + Field(20, 30 + 2 * height, font, @"C\D &"),
                $@"^FO20,30{font}^FB{width},3^FDAB\&\&C\\D &^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 30, "ABCDEFGHIJ", "ABCD-", "EFGH-", "IJ")]
        [DataRow(Bitmap, BitmapHeight, 30, "X ABCDEFG Y", "X", "ABCD-", "EFG Y")]
        [DataRow(Bitmap, BitmapHeight, 6, "ABC", "A-", "B-", "C", DisplayName = "one character per line")]
        [DataRow(Bitmap, BitmapHeight, 30, "\U0001F600ABC\U0001F600D\U0001F601E", "\U0001F600ABC-", "\U0001F600D\U0001F601E", "", DisplayName = "surrogate pairs")]
        [DataRow(Bitmap, BitmapHeight, 6, "\U0001F600A", "\U0001F600-", "A", "", DisplayName = "one surrogate pair per line")]
        [DataRow(Bitmap, BitmapHeight, 120, "ABCDEFGHIJKLMNOPQRSTUVWXYZ", "ABCDEFGHIJKLMNOPQRS-", "TUVWXYZ", "", DisplayName = "long lines")]
        [DataRow(Outline, OutlineHeight, 100, "HHHHHHH", "HHHH-", "HHH", "")]
        public void FieldBlockHyphenatesLongWords(string font, int height, int width, string text, string line1, string line2, string line3)
        {
            AssertSameInk(
                Field(20, 30, font, line1) + Field(20, 30 + height, font, line2) + Field(20, 30 + 2 * height, font, line3),
                $"^FO20,30{font}^FB{width},3^FD{text}^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 100)]
        [DataRow(Outline, OutlineHeight, 300)]
        public void FieldBlockOverprintsTheLastLine(string font, int height, int width)
        {
            AssertSameInk(
                Field(20, 30, font, "A") + Field(20, 30 + height, font, "I") + Field(20, 30 + height, font, "H"),
                $@"^FO20,30{font}^FB{width},2^FDA\&I\&H^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 100)]
        [DataRow(Outline, OutlineHeight, 300)]
        public void FieldBlockIndentsTheLinesAfterTheFirst(string font, int height, int width)
        {
            AssertSameInk(
                Field(20, 30, font, "A") + Field(27, 30 + height, font, "B") + Field(27, 30 + 2 * height, font, "C"),
                $@"^FO20,30{font}^FB{width},3,0,L,7^FDA\&B\&C^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 100)]
        [DataRow(Outline, OutlineHeight, 300)]
        public void FieldBlockTypesetPutsTheLastPossibleLineOnTheBaseline(string font, int height, int width)
        {
            AssertSameInk(
                $"^FT20,{200 - 2 * height}{font}^FDA^FS^FT20,{200 - height}{font}^FDB^FS",
                $@"^FT20,200{font}^FB{width},3^FDA\&B^FS");
        }

        [TestMethod]
        [DataRow("L", 20, 20)]
        [DataRow("C", 20 + (50 - 18) / 2, 20 + (50 - 30) / 2)]
        [DataRow("R", 20 + 50 - 18, 20 + 50 - 30)]
        public void BitmapFieldBlockJustifiesByTheAdvance(string justification, int firstX, int secondX)
        {
            AssertSameInk(
                Field(firstX, 30, Bitmap, "ABC") + Field(secondX, 30 + BitmapHeight, Bitmap, "DEFGH"),
                $@"^FO20,30{Bitmap}^FB50,2,0,{justification}^FDABC\&DEFGH^FS");
        }

        [TestMethod]
        [DataRow("C")]
        [DataRow("R")]
        [DataRow("J")]
        public void LineWiderThanTheBlockStartsAtTheOrigin(string justification)
        {
            AssertSameInk(
                Field(20, 30, Bitmap, "ABCDE"),
                $@"^FO20,30{Bitmap}^FB12,2,0,{justification}^FDABCDE\&^FS");
        }

        [TestMethod]
        public void BitmapFieldBlockSpreadsTheWordsOfJustifiedLines()
        {
            // A, B and C take 18 of the 38 dots: 10 dots per gap; the last line and lines before \& stay as they are
            AssertSameInk(
                Field(20, 30, Bitmap, "A") + Field(36, 30, Bitmap, "B") + Field(52, 30, Bitmap, "C") +
                Field(20, 39, Bitmap, "DDDD E") + Field(20, 48, Bitmap, "F G"),
                $@"^FO20,30{Bitmap}^FB38,3,0,J^FDA B C DDDD E\&F G^FS");
        }

        [TestMethod]
        public void OutlineFieldBlockJustifiesToTheBlockEdges()
        {
            // The side bearing of H is below 3 dots
            HashSet<(int X, int Y)> centered = Render($"^FO20,30{Outline}^FB200,1,0,C^FDHH HH^FS");
            Assert.AreEqual(centered.Min(o => o.X) - 20, 20 + 200 - 1 - centered.Max(o => o.X), 1.5);

            HashSet<(int X, int Y)> right = Render($"^FO20,30{Outline}^FB200,1,0,R^FDHH HH^FS");
            Assert.AreEqual(20 + 200 - 1, right.Max(o => o.X), 3.0);

            HashSet<(int X, int Y)> firstLine = [.. Render($"^FO20,30{Outline}^FB115,2,0,J^FDHH HH HH^FS").Where(o => o.Y < 30 + OutlineHeight)];
            HashSet<(int X, int Y)> word = Render(Field(20, 30, Outline, "HH"));
            Assert.AreEqual(20 + 115 - 1, firstLine.Max(o => o.X), 3.0);
            Assert.HasCount(2 * word.Count, firstLine, "two words");
            Assert.IsTrue(word.IsSubsetOf(firstLine), "the first word starts at the origin");
        }

        [TestMethod]
        [DataRow(Bitmap, 30, 10, 19)]
        [DataRow(Outline, 90, 50, 101)]
        public void TextBlockWrapsAtSpaces(string font, int width, int secondLine, int thirdLine)
        {
            AssertSameInk(
                Field(20, 30, font, "HH HH") + Field(20, 30 + secondLine, font, "HI HH") + Field(20, 30 + thirdLine, font, "H"),
                $"^FO20,30{font}^TBN,{width},200^FDHH HH  HI HH H^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, 30, 10, "ABCDEFGHIJKL", "ABCDE", "FGHIJ", "KL")]
        [DataRow(Bitmap, 30, 10, "X ABCDEFG Y", "X", "ABCDE", "FG Y")]
        [DataRow(Bitmap, 30, 10, "ABCD\U0001F600E\U0001F601FG", "ABCD\U0001F600", "E\U0001F601FG", "", DisplayName = "surrogate pairs")]
        [DataRow(Bitmap, 6, 10, "\U0001F600AB", "\U0001F600", "A", "B", DisplayName = "one character per line")]
        [DataRow(Outline, 100, 50, "HHHHHHH", "HHHHH", "HH", "")]
        public void TextBlockSplitsLongWordsWithoutHyphen(string font, int width, int secondLine, string text, string line1, string line2, string line3)
        {
            AssertSameInk(
                Field(20, 30, font, line1) + Field(20, 30 + secondLine, font, line2) + Field(20, 30 + 2 * secondLine - 1, font, line3),
                $"^FO20,30{font}^TBN,{width},200^FD{text}^FS");
        }

        [TestMethod]
        [DataRow("A<hidden>B", "AB")]
        [DataRow("A<<>B", "A<B")]
        [DataRow("A<<B>C", "A<C")]
        [DataRow("A>B", "A>B")]
        [DataRow("A<open", "A")]
        [DataRow("A<<", "A<")]
        [DataRow(@"A\&B", @"A\&B")]
        [DataRow("A_C2_ADB", "AB", DisplayName = "soft hyphen")]
        public void TextBlockRemovesEscapeSequences(string text, string expected)
        {
            foreach (string font in new[] { Bitmap, Outline })
            {
                AssertSameInk(
                    Field(20, 30, font, expected),
                    $"^FO20,30{font}^TBN,300,100^FH^FD{text}^FS".Replace(@"\", "_5C"),
                    characterSet: text.Contains("_C2") ? 28 : 13);
            }
        }

        [TestMethod]
        [DataRow(Bitmap, 13)]
        [DataRow(Outline, 65)]
        public void TextBlockIsCutOffAtItsBottom(string font, int height)
        {
            HashSet<(int X, int Y)> complete = Render($"^FO20,30{font}^TBN,40,300^FDH H H H H H^FS");
            HashSet<(int X, int Y)> cut = Render($"^FO20,30{font}^TBN,40,{height}^FDH H H H H H^FS");
            List<(int X, int Y)> expected = [.. complete.Where(o => o.Y < 30 + height)];

            Assert.IsLessThan(complete.Count, expected.Count);
            Assert.AreEqual(30 + height - 1, expected.Max(o => o.Y), "inside a line");
            CollectionAssert.AreEquivalent(expected, cut.ToList());
        }

        [TestMethod]
        public void TextBlockJustifiesRightToItsOrigin()
        {
            AssertSameInk(
                Field(200 - 18, 30, Bitmap, "ABC") + Field(200 - 6, 40, Bitmap, "D"),
                $"^FO200,30,1{Bitmap}^TBN,20,100^FDABC D^FS");
        }

        [TestMethod]
        [DataRow(Bitmap, BitmapHeight, 0)]
        [DataRow(Bitmap, BitmapHeight, 4)]
        [DataRow(Outline, OutlineHeight, 0)]
        [DataRow(Outline, OutlineHeight, 4)]
        public void VerticalFieldStacksTheCharacters(string font, int height, int gap)
        {
            AssertSameInk(
                Field(20, 30, font, "A") + Field(20, 30 + height + gap, font, "B") + Field(20, 30 + 2 * (height + gap), font, "C"),
                $"^FO20,30{font}^FPV,{gap}^FDABC^FS");
        }

        [TestMethod]
        public void ReversedFieldEndsOneCellRightOfTheOrigin()
        {
            AssertSameInk(
                Field(100 + 6 - 18, 30, Bitmap, "CBA"),
                $"^FO100,30{Bitmap}^FPR^FDABC^FS");
        }

        [TestMethod]
        public void ReversedOutlineFieldIsTheReversedText()
        {
            HashSet<(int X, int Y)> reversed = Render($"^FO100,30{Outline}^FPR^FDAB1^FS");
            HashSet<(int X, int Y)> plain = Render(Field(100, 30, Outline, "1BA"));

            // Ends one W right of the origin, which is a fraction of a dot
            Assert.AreEqual(plain.Max(o => o.X) - plain.Min(o => o.X), reversed.Max(o => o.X) - reversed.Min(o => o.X), 1.0);
            Assert.IsLessThan(plain.Min(o => o.X), reversed.Min(o => o.X));
            Assert.IsLessThan(plain.Count * 0.05, Math.Abs(plain.Count - reversed.Count));
        }

        [TestMethod]
        public void CharacterGapFollowsEveryCharacter()
        {
            AssertSameInk(
                Field(20, 30, Bitmap, "A") + Field(20 + 11, 30, Bitmap, "B") + Field(20 + 22, 30, Bitmap, "C"),
                $"^FO20,30{Bitmap}^FPH,5^FDABC^FS");

            // Whole dots of gap move the outline glyphs by whole dots
            HashSet<(int X, int Y)> second = [.. Render(Field(20, 30, Outline, "HH")).Except(Render(Field(20, 30, Outline, "H")))];
            HashSet<(int X, int Y)> expected = [.. Render(Field(20, 30, Outline, "H")), .. second.Select(o => (o.X + 5, o.Y))];
            CollectionAssert.AreEquivalent(expected.ToList(), Render($"^FO20,30{Outline}^FPH,5^FDHH^FS").ToList());
        }

        [TestMethod]
        [DataRow("אב", true, DisplayName = "Hebrew")]
        [DataRow("123 אב", true, DisplayName = "digits before Hebrew")]
        [DataRow("AB", false, DisplayName = "Latin")]
        [DataRow("123", false, DisplayName = "digits")]
        [DataRow("ABאב", false, DisplayName = "Latin before Hebrew")]
        public void AutoJustificationFollowsTheTextDirection(string text, bool rightToLeft)
        {
            string font = Bitmap + "^FD" + text + "^FS";

            AssertSameInk($"^FO200,30,{(rightToLeft ? 1 : 0)}{font}", $"^FO200,30,2{font}");
            AssertSameInk($"^FT200,30,{(rightToLeft ? 1 : 0)}{font}", $"^FT200,30,2{font}");
        }

        [TestMethod]
        public void RightJustifiedFieldEndsAtTheOrigin()
        {
            AssertSameInk(Field(200 - 18, 30, Bitmap, "ABC"), $"^FO200,30,1{Bitmap}^FDABC^FS");
            AssertSameInk($"^FT{200 - 18},30{Bitmap}^FDABC^FS", $"^FT200,30,1{Bitmap}^FDABC^FS");
        }

        [TestMethod]
        public void FieldWithoutPositionContinuesAfterTheText()
        {
            AssertSameInk($"^FT20,30{Bitmap}^FDABCDE^FS", $"^FT20,30{Bitmap}^FDABC^FS^FT{Bitmap}^FDDE^FS");
        }

        /// <summary>
        /// Exact dots of every orientation, justification and font path
        /// </summary>
        [TestMethod]
        [DataRow("text-bitmap", "^AA{0},18,10")]
        [DataRow("text-outline", "^A0{0},30,26")]
        [DataRow("text-resident-scalable", "^AP{0},20,18")]
        public void LayoutMatchesGoldenImage(string name, string fontFormat)
        {
            string zpl = "";

            for (int i = 0; i < 4; i++)
            {
                string orientation = "NRIB"[i].ToString();
                string font = string.Format(fontFormat, orientation);
                int x = 20 + i * 260;

                zpl +=
                    $"^FO{x},20{font}^FDAg fi-1^FS" +
                    $"^FT{x + 180},150{font}^FDAV To^FS" +
                    $"^FO{x + 60},180{font}^FPR,2^FDAbc^FS" +
                    $"^FO{x + 180},180{font}^FPV,3^FDAbc^FS" +
                    $"^FO{x},330{font}^FB170,4,2,J,10^FDThe quick brown fox jumps^FS" +
                    $"^FT{x + 130},680{font}^FB120,3,0,C^FDOver the lazy dog^FS" +
                    $"^FO{x},830{font}^TB{orientation},150,70^FDExtraordinarily long words <!>wrap^FS";
            }

            GoldenImage.AssertMatches(name, Common.Render($"^XA{zpl}^XZ", CreateOptions(), width: 135, height: 130));
        }

        private static string Field(int x, int y, string font, string text)
        {
            return $"^FO{x},{y}{font}^FD{text}^FS";
        }

        private static DrawerOptions CreateOptions()
        {
            return Common.CreateFixedFontOptions();
        }

        private static HashSet<(int X, int Y)> Render(string fields, int characterSet = 13)
        {
            HashSet<(int X, int Y)> ink = Common.RenderInk($"^XA^CI{characterSet}{fields}^XZ", CreateOptions(), height: 40);

            Assert.IsNotEmpty(ink, fields);

            return ink;
        }

        private static void AssertSameInk(string expectedFields, string actualFields, int characterSet = 13)
        {
            HashSet<(int X, int Y)> expected = Render(expectedFields, characterSet);
            HashSet<(int X, int Y)> actual = Render(actualFields, characterSet);

            if (!expected.SetEquals(actual))
            {
                Assert.Fail(
                    $"{actual.Except(expected).Count()} dots too many, {expected.Except(actual).Count()} missing{Environment.NewLine}" +
                    $"expected: {expectedFields}{Environment.NewLine}actual:   {actualFields}");
            }
        }
    }
}
