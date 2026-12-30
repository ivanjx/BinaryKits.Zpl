using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class MicroPdf417BarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public MicroPdf417BarcodeZplCommandAnalyzer() : base("^BF") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        int mode = 0;
        if (TryParseNumber(GetParameter(zplDataParts, 2), out int number) && number is >= 0 and <= 33)
        {
            mode = number;
        }

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new MicroPdf417BarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            Height = GetNumber(zplDataParts, 1, 1, 9999) ?? virtualPrinter.BarcodeInfo.Height,
            Mode = mode
        });

        return null;
    }
}
