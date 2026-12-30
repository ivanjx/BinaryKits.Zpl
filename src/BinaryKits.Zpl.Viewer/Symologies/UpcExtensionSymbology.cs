using CodeGlyphX.Ean;

namespace BinaryKits.Zpl.Viewer.Symologies;

public static class UpcExtensionSymbology
{
    /// <param name="content">2 or 5 digits</param>
    public static bool[] Encode(string content)
    {
        return EanSupplementEncoder.Encode(content).ToModules();
    }
}
