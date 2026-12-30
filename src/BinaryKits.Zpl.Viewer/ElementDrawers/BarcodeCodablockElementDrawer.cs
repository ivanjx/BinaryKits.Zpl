using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Helpers;
using BinaryKits.Zpl.Viewer.Symologies;

using System.Text;

namespace BinaryKits.Zpl.Viewer.ElementDrawers;

/// <summary>
/// Drawer for CODABLOCK Barcode elements
/// </summary>
public class BarcodeCodablockElementDrawer : StackedBarcodeDrawerBase<ZplBarcodeCodablock>
{
    ///<inheritdoc/>
    protected override string ReplaceHexEscapes(string content, char hexIndicator, InternationalFont internationalFont)
    {
        // FNC1 to FNC4 and NUL are the bytes 80 to 84, whatever ^CI is
        return content.ReplaceHexEscapes(hexIndicator, Encoding.Latin1);
    }

    ///<inheritdoc/>
    protected override (StackedSymbol Symbol, string Interpretation) Encode(ZplBarcodeCodablock barcode, string content, int printDensityDpmm)
    {
        return (CodablockSymbology.Encode(content, barcode.Mode, barcode.CheckDigits, barcode.Columns, barcode.Rows, barcode.ModuleWidth, barcode.WideBarToNarrowBarWidthRatio, barcode.Height), null);
    }
}
