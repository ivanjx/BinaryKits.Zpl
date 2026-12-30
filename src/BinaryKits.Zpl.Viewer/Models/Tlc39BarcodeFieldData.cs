using BinaryKits.Zpl.Label;

namespace BinaryKits.Zpl.Viewer.Models;

public class Tlc39BarcodeFieldData : FieldDataBase
{
    public FieldOrientation FieldOrientation { get; set; }
    public int? ModuleWidth { get; set; }
    public double WideBarToNarrowBarWidthRatio { get; set; }
    public int? Height { get; set; }
    public int? MicroPdfModuleWidth { get; set; }
    public int? MicroPdfRowHeight { get; set; }
}
