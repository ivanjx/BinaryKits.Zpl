using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Symologies;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for GS1 DataBar Barcode elements
/// </summary>
public class BarcodeDataBarElementDrawer : StackedBarcodeDrawerBase<ZplBarcodeDataBar>
{
    ///<inheritdoc/>
    protected override (StackedSymbol Symbol, string Interpretation) Encode(ZplBarcodeDataBar barcode, string content, int printDensityDpmm)
    {
        int magnification = barcode.Magnification ?? DataBarSymbology.GetDefaultMagnification(printDensityDpmm);

        return (DataBarSymbology.Encode(content, barcode.Type, magnification, barcode.SeparatorHeight, barcode.Height, barcode.Segments), null);
    }
}
