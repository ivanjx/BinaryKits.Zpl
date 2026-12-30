using BinaryKits.Zpl.Label;

namespace BinaryKits.Zpl.Viewer.Models;

public class DataBarBarcodeFieldData : FieldDataBase
{
    public FieldOrientation FieldOrientation { get; set; }
    public DataBarType Type { get; set; }
    public int? Magnification { get; set; }
    public int SeparatorHeight { get; set; }
    public int Height { get; set; }
    public int Segments { get; set; }
}
