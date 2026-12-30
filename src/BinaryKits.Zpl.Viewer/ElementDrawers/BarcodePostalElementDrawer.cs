using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Symologies;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for POSTNET, PLANET and Intelligent Mail Barcode elements
/// </summary>
public class BarcodePostalElementDrawer : StackedBarcodeDrawerBase<ZplBarcodePostal>
{
    ///<inheritdoc/>
    protected override (StackedSymbol Symbol, string Interpretation) Encode(ZplBarcodePostal barcode, string content, int printDensityDpmm)
    {
        return (PostalSymbology.Encode(content, barcode.Type, barcode.ModuleWidth, barcode.Height), content);
    }
}
