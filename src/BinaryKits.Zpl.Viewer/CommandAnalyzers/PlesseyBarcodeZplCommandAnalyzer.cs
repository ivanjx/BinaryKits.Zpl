using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class PlesseyBarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public PlesseyBarcodeZplCommandAnalyzer() : base("^BP") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new PlesseyBarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            PrintCheckDigit = this.ConvertBoolean(GetParameter(zplDataParts, 1), "N"),
            Height = GetNumber(zplDataParts, 2, 1, 32000) ?? virtualPrinter.BarcodeInfo.Height,
            PrintInterpretationLine = this.ConvertBoolean(GetParameter(zplDataParts, 3), "Y"),
            PrintInterpretationLineAboveCode = this.ConvertBoolean(GetParameter(zplDataParts, 4), "N")
        });

        return null;
    }
}
