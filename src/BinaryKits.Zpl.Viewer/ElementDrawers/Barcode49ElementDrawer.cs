using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Symologies;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for Code 49 Barcode elements
/// </summary>
public class Barcode49ElementDrawer : StackedBarcodeDrawerBase<ZplBarcode49>
{
    ///<inheritdoc/>
    protected override (StackedSymbol Symbol, string Interpretation) Encode(ZplBarcode49 barcode, string content, int printDensityDpmm)
    {
        return Code49Symbology.Encode(content, barcode.Mode, barcode.ModuleWidth, barcode.Height);
    }
}
