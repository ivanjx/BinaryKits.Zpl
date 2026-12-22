using SkiaSharp;
using SkiaSharp.HarfBuzz;

using System;
using System.Runtime.CompilerServices;

namespace BinaryKits.Zpl.Viewer.Helpers
{
    /// <summary>
    /// Draws and measures text shaped by HarfBuzz with plain glyph advances: Labelary applies neither kerning nor
    /// ligatures to font 0 (Triumvirate's <c>AV</c>, <c>Ag</c>, <c>To</c> kern pairs and <c>fi</c>/<c>fl</c> ligatures
    /// do not appear). Measuring and drawing use the same glyph positions, so wrapping, justification and alignment
    /// agree with the drawn text. Typefaces without font data fall back to unshaped Skia text.
    /// </summary>
    public static class SafeTextDrawing
    {
        private static readonly HarfBuzzSharp.Feature[] shapingFeatures =
        [
            HarfBuzzSharp.Feature.Parse("kern=0"),
            HarfBuzzSharp.Feature.Parse("liga=0")
        ];

        private static readonly ConditionalWeakTable<SKTypeface, ShapingFont> shapingFonts = new();

        [ThreadStatic]
        private static HarfBuzzSharp.Buffer shapingBuffer;

        /// <summary>
        /// Draws shaped text; <paramref name="characterGap"/> dots are added after every character (^FP).
        /// </summary>
        public static void DrawShapedTextSafe(
            this SKCanvas canvas,
            string text,
            float x,
            float y,
            SKTextAlign textAlign,
            SKFont font,
            SKPaint paint,
            float characterGap = 0)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            font.ShapeText(text, characterGap).Draw(canvas, x, y, textAlign, paint);
        }

        /// <summary>
        /// Shapes a text that is measured and drawn; <paramref name="characterGap"/> dots are added after every
        /// character (^FP).
        /// </summary>
        internal static ShapedText ShapeText(this SKFont font, string text, float characterGap = 0)
        {
            if (string.IsNullOrEmpty(text))
            {
                return new ShapedText(font, "", [], [], 0);
            }

            if (TryShapeText(text, font, characterGap, out ushort[] glyphs, out SKPoint[] positions, out float width))
            {
                return new ShapedText(font, text, glyphs, positions, width);
            }

            if (characterGap == 0)
            {
                return new ShapedText(font, text, null, null, font.MeasureText(text));
            }

            GetUnshapedGlyphs(text, font, characterGap, out glyphs, out positions, out width);

            return new ShapedText(font, text, glyphs, positions, width);
        }

        /// <summary>
        /// Advance width of the shaped text, as drawn by <see cref="DrawShapedTextSafe"/>.
        /// </summary>
        public static float MeasureShapedText(this SKFont font, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            if (!TryShape(text, font, out HarfBuzzSharp.Buffer buffer, out float scaleX, out _))
            {
                return font.MeasureText(text);
            }

            float width = 0;
            foreach (HarfBuzzSharp.GlyphPosition glyphPosition in buffer.GetGlyphPositionSpan())
            {
                width += glyphPosition.XAdvance * scaleX;
            }

            return width;
        }

        /// <summary>
        /// Advance width and ink bounds (relative to the origin and baseline) of the shaped text, as drawn by
        /// <see cref="DrawShapedTextSafe"/>.
        /// </summary>
        public static float MeasureShapedText(this SKFont font, string text, out SKRect bounds)
        {
            return font.MeasureShapedText(text, 0, out bounds);
        }

        /// <summary>
        /// Advance width, including the gap after the last character, and ink bounds (relative to the origin and
        /// baseline) of the shaped text drawn with <paramref name="characterGap"/> dots after every character.
        /// </summary>
        public static float MeasureShapedText(this SKFont font, string text, float characterGap, out SKRect bounds)
        {
            ShapedText shapedText = font.ShapeText(text, characterGap);
            bounds = shapedText.MeasureBounds();

            return shapedText.Width;
        }

        /// <summary>
        /// Glyphs of a typeface without font data at their plain advances plus <paramref name="characterGap"/>.
        /// </summary>
        private static void GetUnshapedGlyphs(
            string text,
            SKFont font,
            float characterGap,
            out ushort[] glyphs,
            out SKPoint[] positions,
            out float width)
        {
            glyphs = font.GetGlyphs(text);
            float[] advances = font.GetGlyphWidths(glyphs);
            positions = new SKPoint[glyphs.Length];
            width = 0;

            for (int i = 0; i < glyphs.Length; i++)
            {
                positions[i] = new SKPoint(width, 0);
                width += advances[i] + characterGap;
            }
        }

        private static bool TryShapeText(
            string text,
            SKFont font,
            float characterGap,
            out ushort[] glyphs,
            out SKPoint[] positions,
            out float width)
        {
            glyphs = null;
            positions = null;
            width = 0;

            if (!TryShape(text, font, out HarfBuzzSharp.Buffer buffer, out float scaleX, out float scaleY))
            {
                return false;
            }

            ReadOnlySpan<HarfBuzzSharp.GlyphInfo> glyphInfos = buffer.GetGlyphInfoSpan();
            ReadOnlySpan<HarfBuzzSharp.GlyphPosition> glyphPositions = buffer.GetGlyphPositionSpan();

            glyphs = new ushort[glyphInfos.Length];
            positions = new SKPoint[glyphInfos.Length];
            float penX = 0;
            float penY = 0;

            for (int i = 0; i < glyphInfos.Length; i++)
            {
                glyphs[i] = (ushort)glyphInfos[i].Codepoint;
                positions[i] = new SKPoint(
                    penX + glyphPositions[i].XOffset * scaleX,
                    penY - glyphPositions[i].YOffset * scaleY);

                penX += glyphPositions[i].XAdvance * scaleX;
                penY += glyphPositions[i].YAdvance * scaleY;

                // The gap follows the last glyph of every character (cluster)
                if (characterGap != 0 &&
                    (i == glyphInfos.Length - 1 || glyphInfos[i + 1].Cluster != glyphInfos[i].Cluster))
                {
                    penX += characterGap;
                }
            }

            width = penX;

            return true;
        }

        /// <summary>
        /// Shapes the text into the buffer of the thread, which is valid until the next call. The scales convert its
        /// font units to dots.
        /// </summary>
        private static bool TryShape(string text, SKFont font, out HarfBuzzSharp.Buffer buffer, out float scaleX, out float scaleY)
        {
            buffer = null;
            scaleX = 0;
            scaleY = 0;

            if (font.Typeface == null)
            {
                return false;
            }

            ShapingFont shapingFont = shapingFonts.GetValue(font.Typeface, CreateShapingFont);
            if (shapingFont.Font == null)
            {
                return false;
            }

            buffer = shapingBuffer ??= new HarfBuzzSharp.Buffer();
            buffer.ClearContents();
            buffer.AddUtf16(text);
            buffer.GuessSegmentProperties();
            shapingFont.Font.Shape(buffer, shapingFeatures);

            // The HarfBuzz font is scaled to one unit per font unit
            scaleY = font.Size / shapingFont.UnitsPerEm;
            scaleX = scaleY * font.ScaleX;

            return true;
        }

        private static ShapingFont CreateShapingFont(SKTypeface typeface)
        {
            SKStreamAsset stream = typeface.OpenStream(out int index);
            if (stream == null)
            {
                return new ShapingFont(null, 0);
            }

            int unitsPerEm = typeface.UnitsPerEm;

            using HarfBuzzSharp.Blob blob = stream.ToHarfBuzzBlob();
            using HarfBuzzSharp.Face face = new(blob, index)
            {
                UnitsPerEm = unitsPerEm
            };

            HarfBuzzSharp.Font font = new(face);
            font.SetScale(unitsPerEm, unitsPerEm);
            font.SetFunctionsOpenType();

            return new ShapingFont(font, unitsPerEm);
        }

        /// <summary>
        /// HarfBuzz font of a typeface, cached for the typeface's lifetime; <see cref="Font"/> is null for typefaces
        /// without font data. HarfBuzz fonts are safe to shape with from several threads.
        /// </summary>
        private sealed class ShapingFont
        {
            public HarfBuzzSharp.Font Font { get; }

            public int UnitsPerEm { get; }

            public ShapingFont(HarfBuzzSharp.Font font, int unitsPerEm)
            {
                this.Font = font;
                this.UnitsPerEm = unitsPerEm;
            }
        }
    }
}
