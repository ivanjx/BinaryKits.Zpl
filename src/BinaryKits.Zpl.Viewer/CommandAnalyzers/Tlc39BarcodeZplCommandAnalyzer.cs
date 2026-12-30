using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

using System;
using System.Globalization;

namespace BinaryKits.Zpl.Viewer.CommandAnalyzers;

public class Tlc39BarcodeZplCommandAnalyzer : ZplCommandAnalyzerBase
{
    public Tlc39BarcodeZplCommandAnalyzer() : base("^BT") { }

    ///<inheritdoc/>
    public override ZplElementBase Analyze(string zplCommand, VirtualPrinter virtualPrinter, IPrinterStorage printerStorage)
    {
        string[] zplDataParts = this.SplitCommand(zplCommand);

        decimal ratio = 2;
        if (decimal.TryParse(GetParameter(zplDataParts, 2), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal value))
        {
            ratio = Math.Round(Math.Clamp(value, 2, 3), 1);
        }

        //The field data are processing in the FieldDataZplCommandAnalyzer
        virtualPrinter.SetNextElementFieldData(new Tlc39BarcodeFieldData
        {
            FieldOrientation = this.ConvertFieldOrientation(zplDataParts[0], virtualPrinter),
            ModuleWidth = GetNumber(zplDataParts, 1, 1, 10),
            WideBarToNarrowBarWidthRatio = (double)ratio,
            Height = GetNumber(zplDataParts, 3, 1, 9999),
            MicroPdfModuleWidth = GetNumber(zplDataParts, 4, 1, 10),
            MicroPdfRowHeight = GetNumber(zplDataParts, 5, 1, 255)
        });

        return null;
    }
}
