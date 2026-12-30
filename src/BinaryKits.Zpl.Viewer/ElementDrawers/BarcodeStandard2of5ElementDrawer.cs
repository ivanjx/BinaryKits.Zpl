using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Symologies;

using SkiaSharp;

using System;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for Standard 2 of 5 Barcode elements
/// </summary>
public class BarcodeStandard2of5ElementDrawer : BarcodeDrawerBase
{
    ///<inheritdoc/>
    public override bool CanDraw(ZplElementBase element)
    {
        return element is ZplBarcodeStandard2of5;
    }

    ///<inheritdoc/>
    public override SKPoint Draw(ZplElementBase element, DrawerOptions options, SKPoint currentPosition, InternationalFont internationalFont, int printDensityDpmm)
    {
        if (element is not ZplBarcodeStandard2of5 barcode)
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
            content = content.ReplaceHexEscapes(hexIndicator, internationalFont);
        }

        if (string.IsNullOrEmpty(content))
        {
            return currentPosition;
        }

        int narrow = barcode.ModuleWidth;
        int wide = (int)Math.Floor(barcode.WideBarToNarrowBarWidthRatio * narrow);
        bool[] modules = AdjustWidths(Standard2of5Symbology.Encode(content), wide, narrow);

        using BarcodeImage barcodeImage = BarcodeImage.FromModules(modules, barcode.Height);
        this.DrawBarcode(barcodeImage, x, y, barcodeImage.Width, barcodeImage.Height, barcode.FieldOrigin != null, barcode.FieldOrientation);

        if (barcode.PrintInterpretationLine)
        {
            this.DrawBitmapInterpretationLine(content, x, y, barcodeImage.Width, barcodeImage.Height, barcode.FieldOrigin != null, barcode.FieldOrientation, barcode.PrintInterpretationLineAboveCode, options, internationalFont, printDensityDpmm, barcode.ModuleWidth);
        }

        return this.CalculateNextDefaultPosition(x, y, barcodeImage.Width, barcodeImage.Height, barcode.FieldOrigin != null, barcode.FieldOrientation, currentPosition);
    }
}
