using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.Helpers
{
    /// <summary>
    /// Glyphs of a text shaped by <see cref="SafeTextDrawing"/>, so measuring and drawing shape it only once
    /// </summary>
    internal sealed class ShapedText
    {
        private readonly SKFont font;
        private readonly string text;
        private readonly ushort[] glyphs;
        private readonly SKPoint[] positions;

        /// <param name="font"></param>
        /// <param name="text"></param>
        /// <param name="glyphs">null to draw the text unshaped with Skia</param>
        /// <param name="positions"></param>
        /// <param name="width"></param>
        public ShapedText(SKFont font, string text, ushort[] glyphs, SKPoint[] positions, float width)
        {
            this.font = font;
            this.text = text;
            this.glyphs = glyphs;
            this.positions = positions;
            this.Width = width;
        }

        /// <summary>
        /// Advance width, including the gap after the last character
        /// </summary>
        public float Width { get; }

        /// <summary>
        /// Ink bounds relative to the origin and baseline
        /// </summary>
        public SKRect MeasureBounds()
        {
            SKRect bounds = SKRect.Empty;

            if (this.glyphs == null)
            {
                this.font.MeasureText(this.text, out bounds);
                return bounds;
            }

            if (this.glyphs.Length == 0)
            {
                return bounds;
            }

            this.font.GetGlyphWidths(this.glyphs, out SKRect[] glyphBounds, null);

            for (int i = 0; i < this.glyphs.Length; i++)
            {
                SKRect glyphBound = glyphBounds[i];
                if (glyphBound.IsEmpty)
                {
                    continue;
                }

                glyphBound.Offset(this.positions[i]);
                bounds = bounds.IsEmpty ? glyphBound : SKRect.Union(bounds, glyphBound);
            }

            return bounds;
        }

        public void Draw(SKCanvas canvas, float x, float y, SKTextAlign textAlign, SKPaint paint)
        {
            if (this.glyphs == null)
            {
                canvas.DrawText(this.text, x, y, textAlign, this.font, paint);
                return;
            }

            if (this.glyphs.Length == 0)
            {
                return;
            }

            float alignOffset = textAlign switch
            {
                SKTextAlign.Center => this.Width / 2,
                SKTextAlign.Right => this.Width,
                _ => 0
            };

            using SKTextBlobBuilder builder = new();
            SKPositionedRunBuffer run = builder.AllocatePositionedRun(this.font, this.glyphs.Length);
            run.SetGlyphs(this.glyphs);
            run.SetPositions(this.positions);

            using SKTextBlob textBlob = builder.Build();
            canvas.DrawText(textBlob, x - alignOffset, y, paint);
        }
    }
}
