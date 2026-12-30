using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class CodablockBarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public CodablockBarcodeZplCommandAnalyzer() : base("^BB") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        CodablockMode mode = GetParameter(zplDataParts, 5) switch
        {
            "A" => CodablockMode.A,
            "E" => CodablockMode.E,
            _ => CodablockMode.F
        };
        bool isModeA = mode == CodablockMode.A;

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new CodablockBarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            Height = GetNumber(zplDataParts, 1, 2, 32000) ?? 8,
            CheckDigits = this.ConvertBoolean(GetParameter(zplDataParts, 2), "Y"),
            Columns = GetNumber(zplDataParts, 3, 2, 62),
            Rows = GetNumber(zplDataParts, 4, isModeA ? 1 : 2, isModeA ? 22 : 4),
            Mode = mode
        });

        return null;
    }
}
