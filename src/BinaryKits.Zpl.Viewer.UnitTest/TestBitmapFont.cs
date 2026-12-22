using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Viewer.BitmapFonts;

using System.Collections.Generic;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Bitmap font for every resident font name. The matrix is the one of font A (5×9 dots, gap 1, baseline 7). A
    /// glyph is a corner (top row and left column) plus the bits of its code point, so characters and orientations
    /// cannot be confused.
    /// </summary>
    internal static class TestBitmapFont
    {
        public const int Width = 5;
        public const int Height = 9;
        public const int Baseline = 7;
        public const int Advance = 6;

        public static ZplBitmapFontData Data { get; } = CreateData();

        public static IZplBitmapFontProvider Provider { get; } = new FontProvider();

        /// <summary>
        /// Expected dots of a text with its cell top-left at (x, y).
        /// </summary>
        public static IEnumerable<(int X, int Y)> GetInk(string text, int x, int y, int scaleX = 1, int scaleY = 1, int characterGap = 0)
        {
            foreach (char c in text)
            {
                for (int row = 0; row < Height && c != ' '; row++)
                {
                    for (int column = 0; column < Width; column++)
                    {
                        if (!IsSet(c, column, row))
                        {
                            continue;
                        }

                        for (int i = 0; i < scaleX * scaleY; i++)
                        {
                            yield return (x + column * scaleX + i % scaleX, y + row * scaleY + i / scaleX);
                        }
                    }
                }

                x += Advance * scaleX + characterGap;
            }
        }

        private static bool IsSet(int codePoint, int column, int row)
        {
            if (row == 0 || column == 0)
            {
                return row < Baseline;
            }

            return row is >= 2 and < 6 && (codePoint >> ((row - 2) * 4 + column - 1) & 1) != 0;
        }

        private static ZplBitmapFontData CreateData()
        {
            Dictionary<int, ZplBitmapGlyph> glyphs = [];

            // ASCII without the space, Latin-1, two Hebrew letters and the Code 93 start/stop symbol
            for (int codePoint = 0x21; codePoint <= 0xFF; codePoint++)
            {
                glyphs[codePoint] = CreateGlyph(codePoint);
            }

            foreach (char c in "אב▯")
            {
                glyphs[c] = CreateGlyph(c);
            }

            return new ZplBitmapFontData(new ZplBitmapFontMetrics("A", Width, Height, Advance - Width, Baseline), glyphs);
        }

        private static ZplBitmapGlyph CreateGlyph(int codePoint)
        {
            bool[] pixels = new bool[Width * Height];

            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = IsSet(codePoint, i % Width, i / Width);
            }

            return new ZplBitmapGlyph(codePoint, Width, Height, pixels);
        }

        private sealed class FontProvider : IZplBitmapFontProvider
        {
            public bool TryGet(string fontName, int printDensityDpmm, InternationalFont internationalFont, out ZplBitmapFontData font)
            {
                font = fontName == "GS" ? null : Data;
                return font != null;
            }
        }
    }
}
