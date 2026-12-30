using CodeGlyphX;
using CodeGlyphX.Msi;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class MsiSymbology
{
    /// <param name="content">digits, check digits included</param>
    /// <returns>one module per narrow and several per wide element</returns>
    public static bool[] Encode(string content)
    {
        return MsiEncoder.Encode(content, MsiChecksumType.None).ToModules();
    }
}
