using SkiaSharp;

using System;
using System.Text;

namespace BinaryKits.Zpl.Viewer.BitmapFonts
{
    public sealed class ZplBitmapFontRenderer
    {
        private readonly SKCanvas canvas;

        public ZplBitmapFontRenderer(SKCanvas canvas)
        {
            this.canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
        }

        /// <summary>
        /// Width of the text: every character advances by the font advance plus <paramref name="characterGap"/> (^FP).
        /// </summary>
        public static int MeasureTextWidth(string text, ZplBitmapFontMetrics metrics, int characterGap = 0)
        {
            ArgumentNullException.ThrowIfNull(metrics);

            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            int width = 0;
            foreach (Rune _ in text.EnumerateRunes())
            {
                width += metrics.Advance + characterGap;
            }

            return width;
        }

        public static SKPaint CreatePaint(bool reversePrint)
        {
            return new SKPaint
            {
                IsAntialias = false,
                Style = SKPaintStyle.Fill,
                BlendMode = reversePrint ?
                    SKBlendMode.Xor :
                    SKBlendMode.SrcOver
            };
        }

        /// <summary>
        /// Draws the text with its top-left at (<paramref name="x"/>, <paramref name="y"/>); every character advances
        /// by the font advance plus <paramref name="characterGap"/> (^FP). Returns the advanced width.
        /// </summary>
        public int DrawText(
            string text,
            ZplBitmapFontData fontData,
            ZplBitmapFontMetrics metrics,
            float x,
            float y,
            SKPaint paint,
            int characterGap = 0)
        {
            ArgumentNullException.ThrowIfNull(fontData);
            ArgumentNullException.ThrowIfNull(metrics);
            ArgumentNullException.ThrowIfNull(paint);

            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            float currentX = Snap(x);
            float top = Snap(y);
            int renderedWidth = 0;

            foreach (Rune rune in text.EnumerateRunes())
            {
                if (fontData.TryGetGlyph(rune.Value, out ZplBitmapGlyph glyph))
                {
                    this.DrawGlyph(glyph, metrics, currentX, top, paint);
                }

                currentX += metrics.Advance + characterGap;
                renderedWidth += metrics.Advance + characterGap;
            }

            return renderedWidth;
        }

        public void DrawGlyph(
            ZplBitmapGlyph glyph,
            ZplBitmapFontMetrics metrics,
            float x,
            float y,
            SKPaint paint)
        {
            ArgumentNullException.ThrowIfNull(glyph);
            ArgumentNullException.ThrowIfNull(metrics);
            ArgumentNullException.ThrowIfNull(paint);

            SKPath path = glyph.Path;
            if (path.IsEmpty)
            {
                return;
            }

            using (new SKAutoCanvasRestore(this.canvas))
            {
                this.canvas.Translate(Snap(x), Snap(y));
                this.canvas.Scale(metrics.ExpansionX, metrics.ExpansionY);

                if (glyph.Width > metrics.MatrixWidth || glyph.Height > metrics.MatrixHeight)
                {
                    this.canvas.ClipRect(new SKRect(0, 0, metrics.MatrixWidth, metrics.MatrixHeight));
                }

                this.canvas.DrawPath(path, paint);
            }
        }

        private static float Snap(float value)
        {
            return MathF.Round(value);
        }
    }
}
