using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Symologies;

using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers
{
    /// <summary>
    /// Drawer for PDF417 Barcode elements
    /// </summary>
    public class Pdf417ElementDrawer : BarcodeDrawerBase
    {
        ///<inheritdoc/>
        public override bool CanDraw(ZplElementBase element)
        {
            return element is ZplPDF417;
        }

        ///<inheritdoc/>
        public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont)
        {
            if (element is ZplPDF417 pdf417)
            {
                if (pdf417.Height == 0)
                {
                    return currentPosition;
                }

                string content = pdf417.Content;
                if (pdf417.HexadecimalIndicator is char hexIndicator)
                {
                    content = content.ReplaceHexEscapes(hexIndicator, internationalFont);
                }

                if (string.IsNullOrWhiteSpace(content))
                {
                    return currentPosition;
                }

                float x = pdf417.PositionX;
                float y = pdf417.PositionY;

                if (pdf417.UseDefaultPosition)
                {
                    x = currentPosition.X;
                    y = currentPosition.Y;
                }

                bool[][] modules = Pdf417Symbology.Encode(content, pdf417.Columns, pdf417.Rows, pdf417.SecurityLevel, pdf417.Compact);

                // needed to match zebra and labelary: the height of a row is set in dots, a bar is ^BY dots wide
                using BarcodeImage resizedImage = BarcodeImage.FromMatrix(modules, pdf417.ModuleWidth, pdf417.Height);
                this.DrawBarcode(resizedImage, x, y, resizedImage.Width, resizedImage.Height, pdf417.FieldOrigin != null, pdf417.FieldOrientation);

                return this.CalculateNextDefaultPosition(x, y, resizedImage.Width, resizedImage.Height, pdf417.FieldOrigin != null, pdf417.FieldOrientation, currentPosition);
            }

            return currentPosition;
        }
    }
}
