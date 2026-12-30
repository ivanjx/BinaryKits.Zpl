using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Symologies;
using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Drawer for Data Matrix Barcode elements
    /// </summary>
    public class DataMatrixElementDrawer : BarcodeDrawerBase
    {
        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplDataMatrix;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplDataMatrix dataMatrix)
            {
                if (dataMatrix.Height == 0)
                    return currentPosition;

                if (string.IsNullOrWhiteSpace(dataMatrix.Content))
                    return currentPosition;

                float x = dataMatrix.PositionX;
                float y = dataMatrix.PositionY;

                if (dataMatrix.UseDefaultPosition)
                {
                    x = currentPosition.X;
                    y = currentPosition.Y;
                }

                string content = dataMatrix.Content;
                if (dataMatrix.HexadecimalIndicator is char hexIndicator)
                {
                    content = content.ReplaceHexEscapes(hexIndicator, internationalFont);
                }

                bool[][] modules = DataMatrixSymbology.Encode(content, dataMatrix.AspectRatio, dataMatrix.Columns, dataMatrix.Rows);

                using BarcodeImage resizedImage = BarcodeImage.FromMatrix(modules, dataMatrix.Height, dataMatrix.Height);
                this.DrawBarcode(resizedImage, x, y, resizedImage.Width, resizedImage.Height, dataMatrix.FieldOrigin != null, dataMatrix.FieldOrientation);

                return this.CalculateNextDefaultPosition(x, y, resizedImage.Width, resizedImage.Height, dataMatrix.FieldOrigin != null, dataMatrix.FieldOrientation, currentPosition);
            }

            return currentPosition;
        }
    }
}
