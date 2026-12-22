using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;

using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Drawer for Recall Graphic elements
    /// </summary>
    public class RecallGraphicElementDrawer : ElementDrawerBase
    {
        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplRecallGraphic;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplRecallGraphic recallGraphic)
            {
                if (this.printerStorage.TryGetGraphic(recallGraphic.StorageDevice, recallGraphic.ImageName, out ZplGraphic graphic))
                {
                    return this.DrawImage(graphic.Image, recallGraphic, currentPosition);
                }

                byte[] imageData = this.printerStorage.GetFile(recallGraphic.StorageDevice, recallGraphic.ImageName);

                if (imageData.Length == 0)
                {
                    return currentPosition;
                }

                using SKBitmap bitmap = SKBitmap.Decode(imageData);
                using SKImage image = SKImage.FromBitmap(bitmap);

                return this.DrawImage(image, recallGraphic, currentPosition);
            }

            return currentPosition;
        }

        private SKPoint DrawImage(SKImage image, ZplRecallGraphic recallGraphic, SKPoint currentPosition)
        {
            float x = recallGraphic.PositionX;
            float y = recallGraphic.PositionY;

            if (recallGraphic.UseDefaultPosition)
            {
                x = currentPosition.X;
                y = currentPosition.Y;
            }

            float width = image.Width * recallGraphic.MagnificationFactorX;
            float height = image.Height * recallGraphic.MagnificationFactorY;

            if (recallGraphic.FieldTypeset != null)
            {
                y -= height;
                if (y < 0)
                {
                    y = 0;
                }
            }

            using SKPaint paint = new();
            this.skCanvas.DrawImage(image, new SKRect(x, y, x + width, y + height), SKSamplingOptions.Default, paint);

            return this.CalculateNextDefaultPosition(x, y, width, height, recallGraphic.FieldOrigin != null, FieldOrientation.Normal, currentPosition);
        }
    }
}
