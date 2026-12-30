using System.Collections.Generic;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// Plessey Barcode ^BPo,e,h,f,g. The check digits are always encoded.
/// </summary>
public class ZplBarcodePlessey : ZplBarcode
{
    public bool PrintCheckDigit { get; private set; }

    public ZplBarcodePlessey(
        string content,
        int positionX,
        int positionY,
        int height = 100,
        int moduleWidth = 2,
        double wideBarToNarrowBarWidthRatio = 3,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool printInterpretationLine = true,
        bool printInterpretationLineAboveCode = false,
        bool printCheckDigit = false,
        bool bottomToTop = false,
        bool useDefaultPosition = false) :
        base(
            content,
            positionX,
            positionY,
            height,
            moduleWidth,
            wideBarToNarrowBarWidthRatio,
            fieldOrientation,
            hexadecimalIndicator,
            printInterpretationLine,
            printInterpretationLineAboveCode,
            bottomToTop,
            useDefaultPosition)
    {
        PrintCheckDigit = printCheckDigit;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add(RenderModuleWidth());
        result.Add($"^BP{RenderFieldOrientation()},{RenderBoolean(PrintCheckDigit)},{context.Scale(Height)},{RenderPrintInterpretationLine()},{RenderPrintInterpretationLineAboveCode()}");
        result.Add(RenderFieldDataSection());

        return result;
    }
}
