using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class Standard2of5BarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public Standard2of5BarcodeZplCommandAnalyzer() : base("^BJ") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new Standard2of5BarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            Height = GetNumber(zplDataParts, 1, 1, 32000) ?? virtualPrinter.BarcodeInfo.Height,
            PrintInterpretationLine = this.ConvertBoolean(GetParameter(zplDataParts, 2), "Y"),
            PrintInterpretationLineAboveCode = this.ConvertBoolean(GetParameter(zplDataParts, 3), "N")
        });

        return null;
    }
}
