using BinaryKits.Zpl.Label;

namespace BinaryKits.Zpl.Viewer.Models;

public class CodablockBarcodeFieldData : FieldDataBase
{
    public FieldOrientation FieldOrientation { get; set; }
    public int Height { get; set; }
    public bool CheckDigits { get; set; }
    public int? Columns { get; set; }
    public int? Rows { get; set; }
    public CodablockMode Mode { get; set; }
}
