using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class PlanetBarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public PlanetBarcodeZplCommandAnalyzer() : base("^B5") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new PostalBarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            Height = GetNumber(zplDataParts, 1, 1, 9999) ?? virtualPrinter.BarcodeInfo.Height,
            PrintInterpretationLine = this.ConvertBoolean(GetParameter(zplDataParts, 2), "N"),
            PrintInterpretationLineAboveCode = this.ConvertBoolean(GetParameter(zplDataParts, 3), "N"),
            Type = PostalBarcodeType.Planet
        });

        return null;
    }
}
