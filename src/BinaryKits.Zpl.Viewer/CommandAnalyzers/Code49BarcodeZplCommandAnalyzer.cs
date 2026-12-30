using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class Code49BarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public Code49BarcodeZplCommandAnalyzer() : base("^B4") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        string interpretationLine = GetParameter(zplDataParts, 2);

        int? mode = null;
        if (TryParseNumber(GetParameter(zplDataParts, 3), out int number) && number is >= 0 and <= 5)
        {
            mode = number;
        }

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new Code49BarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            Height = GetNumber(zplDataParts, 1, 1, 32000) ?? virtualPrinter.BarcodeInfo.Height,
            PrintInterpretationLine = interpretationLine is "A" or "B",
            PrintInterpretationLineAboveCode = interpretationLine == "A",
            Mode = mode
        });

        return null;
    }
}
