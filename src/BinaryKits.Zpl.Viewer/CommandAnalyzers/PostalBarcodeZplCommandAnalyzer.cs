using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class PostalBarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public PostalBarcodeZplCommandAnalyzer() : base("^BZ") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new PostalBarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            Height = GetNumber(zplDataParts, 1, 1, 32000) ?? virtualPrinter.BarcodeInfo.Height,
            PrintInterpretationLine = this.ConvertBoolean(GetParameter(zplDataParts, 2), "N"),
            PrintInterpretationLineAboveCode = this.ConvertBoolean(GetParameter(zplDataParts, 3), "N"),
            Type = ConvertType(GetParameter(zplDataParts, 4))
        });

        return null;
    }

    private static PostalBarcodeType ConvertType(string type)
    {
        return type switch
        {
            "1" => PostalBarcodeType.Planet,
            "3" => PostalBarcodeType.IntelligentMail,
            _ => PostalBarcodeType.Postnet
        };
    }
}
