using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Symologies;

using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    public class AztecBarcodeElementDrawer : BarcodeDrawerBase
    {
        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplAztecBarcode;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplAztecBarcode aztecBarcode)
            {
                float x = aztecBarcode.PositionX;
                float y = aztecBarcode.PositionY;

                string content = aztecBarcode.Content;

                if (string.IsNullOrEmpty(content))
                {
                    return currentPosition;
                }

                if (aztecBarcode.UseDefaultPosition)
                {
                    x = currentPosition.X;
                    y = currentPosition.Y;
                }

                if (aztecBarcode.HexadecimalIndicator is char hexIndicator)
                {
                    content = content.ReplaceHexEscapes(hexIndicator, internationalFont);
                }

                bool[][] modules = AztecSymbology.Encode(content, aztecBarcode.ErrorControl);
                using BarcodeImage resizedImage = BarcodeImage.FromMatrix(modules, aztecBarcode.MagnificationFactor, aztecBarcode.MagnificationFactor);
                this.DrawBarcode(resizedImage, x, y, resizedImage.Width, resizedImage.Height, aztecBarcode.FieldOrigin != null, aztecBarcode.FieldOrientation);
                return this.CalculateNextDefaultPosition(x, y, resizedImage.Width, resizedImage.Height, aztecBarcode.FieldOrigin != null, aztecBarcode.FieldOrientation, currentPosition);
            }

            return currentPosition;
        }
    }
}
