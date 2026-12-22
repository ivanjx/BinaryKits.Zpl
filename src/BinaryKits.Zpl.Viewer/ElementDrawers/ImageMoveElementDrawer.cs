using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;

using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Drawer for Image Move elements
    /// </summary>
    public class ImageMoveElementDrawer : ElementDrawerBase
    {
        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplImageMove;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplImageMove imageMove)
            {
                if (this.printerStorage.TryGetGraphic(imageMove.StorageDevice, imageMove.ObjectName, out ZplGraphic graphic))
                {
                    return this.DrawImage(graphic.Image, imageMove, currentPosition);
                }

                byte[] imageData = this.printerStorage.GetFile(imageMove.StorageDevice, imageMove.ObjectName);

                if (imageData.Length == 0)
                {
                    return currentPosition;
                }

                using SKBitmap bitmap = SKBitmap.Decode(imageData);
                using SKImage image = SKImage.FromBitmap(bitmap);

                return this.DrawImage(image, imageMove, currentPosition);
            }

            return currentPosition;
        }

        private SKPoint DrawImage(SKImage image, ZplImageMove imageMove, SKPoint currentPosition)
        {
            float x = imageMove.PositionX;
            float y = imageMove.PositionY;

            if (imageMove.UseDefaultPosition)
            {
                x = currentPosition.X;
                y = currentPosition.Y;
            }

            if (imageMove.FieldTypeset != null)
            {
                y -= image.Height;
                if (y < 0)
                {
                    y = 0;
                }
            }

            using SKPaint paint = new();
            this.skCanvas.DrawImage(image, x, y, SKSamplingOptions.Default, paint);

            return this.CalculateNextDefaultPosition(x, y, image.Width, image.Height, imageMove.FieldOrigin != null, FieldOrientation.Normal, currentPosition);
        }
    }
}
