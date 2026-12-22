using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;

using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Drawer for Graphic Field elements
    /// </summary>
    public class GraphicFieldElementDrawer : ElementDrawerBase
    {
        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplGraphicField;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplGraphicField graphicField)
            {
                byte[] rawData = graphicField.RawData ?? ImageHelper.GetImageBytes(graphicField.Data, graphicField.BytesPerRow, int.MaxValue);
                using ZplGraphic graphic = new(rawData, graphicField.BytesPerRow);

                float x = graphicField.PositionX;
                float y = graphicField.PositionY;

                if (graphicField.UseDefaultPosition)
                {
                    x = currentPosition.X;
                    y = currentPosition.Y;
                }

                bool useFieldTypeset = graphicField.FieldTypeset != null;
                if (useFieldTypeset)
                {
                    y -= graphic.Height;
                    if (y < 0)
                    {
                        y = 0;
                    }
                }

                using SKPaint paint = new();
                this.skCanvas.DrawImage(graphic.Image, x, y, SKSamplingOptions.Default, paint);

                return this.CalculateNextDefaultPosition(x, y, graphic.Width, graphic.Height, graphicField.FieldOrigin != null, Label.FieldOrientation.Normal, currentPosition);
            }

            return currentPosition;
        }
    }
}
