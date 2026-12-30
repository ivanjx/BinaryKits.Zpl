using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class DataBarBarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public DataBarBarcodeZplCommandAnalyzer() : base("^BR") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        // The default is R, not the orientation of ^FW
        string orientation = GetParameter(zplDataParts, 0) is "N" or "I" or "B" ? zplDataParts[0] : "R";

        DataBarType type = DataBarType.Omnidirectional;
        if (TryParseNumber(GetParameter(zplDataParts, 1), out int number) && number is >= 1 and <= 12)
        {
            type = (DataBarType)number;
        }

        int segments = GetNumber(zplDataParts, 5, 2, 22) ?? 22;

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new DataBarBarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(orientation, virtualPrinter),
            Type = type,
            Magnification = GetNumber(zplDataParts, 2, 1, 10),
            SeparatorHeight = GetNumber(zplDataParts, 3, 1, 2) ?? 1,
            Height = GetNumber(zplDataParts, 4, 1, 32000) ?? 25,
            Segments = segments + segments % 2
        });

        return null;
    }
}
