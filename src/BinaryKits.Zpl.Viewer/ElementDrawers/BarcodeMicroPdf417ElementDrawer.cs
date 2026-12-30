using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Symologies;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for MicroPDF417 Barcode elements
/// </summary>
public class BarcodeMicroPdf417ElementDrawer : StackedBarcodeDrawerBase<ZplBarcodeMicroPdf417>
{
    ///<inheritdoc/>
    protected override (StackedSymbol Symbol, string Interpretation) Encode(ZplBarcodeMicroPdf417 barcode, string content, int printDensityDpmm)
    {
        return (MicroPdf417Symbology.Encode(content, barcode.Mode, barcode.ModuleWidth, barcode.Height), null);
    }
}
