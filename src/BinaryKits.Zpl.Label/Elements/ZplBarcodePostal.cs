using System.Collections.Generic;

namespace BinaryKits.Zpl.Label.Elements;

/// <summary>
/// POSTNET, PLANET or Intelligent Mail Barcode ^BZo,h,f,g,t. ^B5 is the same as a PLANET ^BZ.
/// </summary>
public class ZplBarcodePostal : ZplBarcode
{
    public PostalBarcodeType Type { get; private set; }

    public ZplBarcodePostal(
        string content,
        int positionX,
        int positionY,
        int height = 100,
        int moduleWidth = 2,
        double wideBarToNarrowBarWidthRatio = 3,
        FieldOrientation fieldOrientation = FieldOrientation.Normal,
        char? hexadecimalIndicator = null,
        bool printInterpretationLine = false,
        bool printInterpretationLineAboveCode = false,
        PostalBarcodeType type = PostalBarcodeType.Postnet,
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
        Type = type;
    }

    ///<inheritdoc/>
    public override IEnumerable<string> Render(ZplRenderOptions context)
    {
        List<string> result = [];
        result.AddRange(RenderPosition(context));
        result.Add(RenderModuleWidth());
        result.Add($"^BZ{RenderFieldOrientation()},{context.Scale(Height)},{RenderPrintInterpretationLine()},{RenderPrintInterpretationLineAboveCode()},{(int)Type}");
        result.Add(RenderFieldDataSection());

        return result;
    }
}
