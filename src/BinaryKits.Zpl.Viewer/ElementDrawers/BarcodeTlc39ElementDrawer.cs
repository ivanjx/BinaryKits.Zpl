using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Symologies;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for TLC39 Barcode elements
/// </summary>
public class BarcodeTlc39ElementDrawer : StackedBarcodeDrawerBase<ZplBarcodeTlc39>
{
    ///<inheritdoc/>
    protected override (StackedSymbol Symbol, string Interpretation) Encode(ZplBarcodeTlc39 barcode, string content, int printDensityDpmm)
    {
        (int moduleWidth, int height, int microPdfModuleWidth, int microPdfRowHeight) = Tlc39Symbology.GetDefaultSizes(printDensityDpmm);
        StackedSymbol symbol = Tlc39Symbology.Encode(
            content,
            barcode.ModuleWidth ?? moduleWidth,
            barcode.WideBarToNarrowBarWidthRatio,
            barcode.Height ?? height,
            barcode.MicroPdfModuleWidth ?? microPdfModuleWidth,
            barcode.MicroPdfRowHeight ?? microPdfRowHeight);

        return (symbol, null);
    }
}
