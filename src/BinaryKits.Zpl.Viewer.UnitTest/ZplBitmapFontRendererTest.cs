using BinaryKits.Zpl.Viewer.BitmapFonts;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    [TestClass]
    public sealed class ZplBitmapFontRendererTest
    {
        private const int CanvasWidth = 80;
        private const int CanvasHeight = 60;

        [TestMethod]
        [DataRow(1, 1, 0)]
        [DataRow(2, 2, 0)]
        [DataRow(3, 1, 0, DisplayName = "wide")]
        [DataRow(1, 4, 0, DisplayName = "tall")]
        [DataRow(2, 3, 5, DisplayName = "gap")]
        public void TextDrawsTheExpandedGlyphDots(int expansionX, int expansionY, int characterGap)
        {
            ZplBitmapFontMetrics metrics = TestBitmapFont.Data.Metrics.WithExpansion(expansionX, expansionY);
            int width = 0;

            HashSet<(int X, int Y)> ink = Draw((renderer, paint) =>
                width = renderer.DrawText("A z", TestBitmapFont.Data, metrics, 4, 6, paint, characterGap));

            int expectedWidth = 3 * (TestBitmapFont.Advance * expansionX + characterGap);
            Assert.AreEqual(expectedWidth, width);
            Assert.AreEqual(expectedWidth, ZplBitmapFontRenderer.MeasureTextWidth("A z", metrics, characterGap));
            AssertInk(TestBitmapFont.GetInk("A z", 4, 6, expansionX, expansionY, characterGap), ink);
        }

        [TestMethod]
        [DataRow(null, 0)]
        [DataRow("", 0)]
        [DataRow("AB", 2)]
        [DataRow("\U0001F600", 1, DisplayName = "surrogate pair")]
        [DataRow("e\u0301", 2, DisplayName = "combining mark")]
        public void EveryCodePointAdvances(string text, int expectedCharacters)
        {
            ZplBitmapFontMetrics metrics = TestBitmapFont.Data.Metrics;
            int expected = expectedCharacters * (TestBitmapFont.Advance + 2);

            Assert.AreEqual(expected, ZplBitmapFontRenderer.MeasureTextWidth(text, metrics, 2));
            Draw((renderer, paint) => Assert.AreEqual(expected, renderer.DrawText(text, TestBitmapFont.Data, metrics, 0, 0, paint, 2)));
        }

        [TestMethod]
        public void MissingGlyphLeavesItsCellEmpty()
        {
            HashSet<(int X, int Y)> ink = Draw((renderer, paint) =>
                renderer.DrawText("A西\U0001F600B", TestBitmapFont.Data, TestBitmapFont.Data.Metrics, 4, 6, paint));

            AssertInk(TestBitmapFont.GetInk("A  B", 4, 6), ink);
        }

        [TestMethod]
        public void PositionIsRoundedToWholeDots()
        {
            HashSet<(int X, int Y)> ink = Draw((renderer, paint) =>
                renderer.DrawText("AB", TestBitmapFont.Data, TestBitmapFont.Data.Metrics, 3.6f, 6.4f, paint));

            AssertInk(TestBitmapFont.GetInk("AB", 4, 6), ink);
        }

        [TestMethod]
        public void GlyphLargerThanTheMatrixIsCutOff()
        {
            ZplBitmapGlyph glyph = new('A', 7, 11, [.. Enumerable.Repeat(true, 7 * 11)]);
            ZplBitmapFontMetrics metrics = TestBitmapFont.Data.Metrics.WithExpansion(2, 1);

            HashSet<(int X, int Y)> ink = Draw((renderer, paint) => renderer.DrawGlyph(glyph, metrics, 4, 6, paint));

            AssertInk(Rectangle(4, 6, TestBitmapFont.Width * 2, TestBitmapFont.Height), ink);
        }

        [TestMethod]
        public void GlyphSmallerThanTheMatrixStartsAtTheCellTopLeft()
        {
            ZplBitmapGlyph glyph = new('A', 2, 3, [true, true, true, true, true, true]);

            HashSet<(int X, int Y)> ink = Draw((renderer, paint) => renderer.DrawGlyph(glyph, TestBitmapFont.Data.Metrics, 4, 6, paint));

            AssertInk(Rectangle(4, 6, 2, 3), ink);
        }

        [TestMethod]
        public void ReversePrintInvertsTheBackground()
        {
            HashSet<(int X, int Y)> glyphs = [.. TestBitmapFont.GetInk("AB", 4, 6, 2, 2)];

            // The box ends inside the text
            HashSet<(int X, int Y)> expected = [.. Rectangle(0, 0, 15, CanvasHeight)];
            expected.SymmetricExceptWith(glyphs);

            HashSet<(int X, int Y)> ink = Draw(
                (renderer, paint) => renderer.DrawText("AB", TestBitmapFont.Data, TestBitmapFont.Data.Metrics.WithExpansion(2, 2), 4, 6, paint),
                reversePrint: true,
                prepare: canvas =>
                {
                    using SKPaint black = new();
                    canvas.DrawRect(0, 0, 15, CanvasHeight, black);
                });

            AssertInk(expected, ink);
        }

        [TestMethod]
        [DataRow(90)]
        [DataRow(180)]
        [DataRow(270)]
        public void RotatedCanvasRotatesTheDots(int degrees)
        {
            const int center = 30;

            HashSet<(int X, int Y)> ink = Draw(
                (renderer, paint) => renderer.DrawText("Az", TestBitmapFont.Data, TestBitmapFont.Data.Metrics.WithExpansion(2, 1), 22, 28, paint),
                prepare: canvas => canvas.RotateDegrees(degrees, center, center));

            IEnumerable<(int X, int Y)> expected = TestBitmapFont.GetInk("Az", 22 - center, 28 - center, 2, 1).Select(o => degrees switch
            {
                90 => (center - 1 - o.Y, center + o.X),
                180 => (center - 1 - o.X, center - 1 - o.Y),
                _ => (center + o.Y, center - 1 - o.X)
            });
            AssertInk(expected, ink);
        }

        private static HashSet<(int X, int Y)> Draw(
            Action<ZplBitmapFontRenderer, SKPaint> draw,
            bool reversePrint = false,
            Action<SKCanvas> prepare = null)
        {
            using SKBitmap bitmap = new(CanvasWidth, CanvasHeight);
            using SKCanvas canvas = new(bitmap);
            using SKPaint paint = ZplBitmapFontRenderer.CreatePaint(reversePrint);

            canvas.Clear(SKColors.Transparent);
            prepare?.Invoke(canvas);
            draw(new ZplBitmapFontRenderer(canvas), paint);
            canvas.Flush();

            using SKData png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            return Common.DecodeInk(png.ToArray());
        }

        private static IEnumerable<(int X, int Y)> Rectangle(int x, int y, int width, int height)
        {
            return Enumerable.Range(0, width * height).Select(i => (x + i % width, y + i / width));
        }

        private static void AssertInk(IEnumerable<(int X, int Y)> expected, HashSet<(int X, int Y)> actual)
        {
            CollectionAssert.AreEquivalent(expected.ToList(), actual.ToList());
        }
    }
}
