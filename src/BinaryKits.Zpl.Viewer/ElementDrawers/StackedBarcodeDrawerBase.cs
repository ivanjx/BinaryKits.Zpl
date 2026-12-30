using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Symologies;

using SkiaSharp;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Base class for drawers of barcodes whose rows can have different heights
/// </summary>
public abstract class StackedBarcodeDrawerBase<TElement> : BarcodeDrawerBase where TElement : ZplFieldDataElementBase
{
    ///<inheritdoc/>
    public override bool CanDraw(ZplElementBase element)
    {
        return element is TElement;
    }

    ///<inheritdoc/>
    public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont, int printDensityDpmm)
    {
        if (element is not TElement barcode)
        {
            return currentPosition;
        }

        float x = barcode.PositionX;
        float y = barcode.PositionY;

        if (barcode.UseDefaultPosition)
        {
            x = currentPosition.X;
            y = currentPosition.Y;
        }

        string content = barcode.Content;
        if (barcode.HexadecimalIndicator is char hexIndicator)
        {
            content = this.ReplaceHexEscapes(content, hexIndicator, internationalFont);
        }

        if (string.IsNullOrEmpty(content))
        {
            return currentPosition;
        }

        (StackedSymbol symbol, string interpretation) = this.Encode(barcode, content, printDensityDpmm);
        using BarcodeImage barcodeImage = BarcodeImage.FromRows(symbol);
        this.DrawBarcode(barcodeImage, x, y, barcodeImage.Width, barcodeImage.Height, barcode.FieldOrigin != null, barcode.FieldOrientation);

        if (barcode is ZplBarcode { PrintInterpretationLine: true } lineBarcode)
        {
            this.DrawBitmapInterpretationLine(interpretation, x, y, barcodeImage.Width, barcodeImage.Height, barcode.FieldOrigin != null, barcode.FieldOrientation, lineBarcode.PrintInterpretationLineAboveCode, options, internationalFont, printDensityDpmm, lineBarcode.ModuleWidth);
        }

        return this.CalculateNextDefaultPosition(x, y, barcodeImage.Width, barcodeImage.Height, barcode.FieldOrigin != null, barcode.FieldOrientation, currentPosition);
    }

    protected virtual string ReplaceHexEscapes(string content, char hexIndicator, InternationalFont internationalFont)
    {
        return content.ReplaceHexEscapes(hexIndicator, internationalFont);
    }

    /// <returns>symbol and the text of its interpretation line, <c>null</c> for a barcode that cannot have one</returns>
    protected abstract (StackedSymbol Symbol, string Interpretation) Encode(TElement barcode, string content, int printDensityDpmm);
}
