using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Viewer.Symologies;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest;

/// <summary>
/// Symbols of ^BJ, ^BP, ^BZ, ^B5 and ^BR. The expected modules were recorded from bwip-js 4.11.4, an encoder that is
/// not related to ours: widths of the bars and spaces in modules, or rows of modules.
/// </summary>
[TestClass]
public sealed class PostalAndDataBarSymbologyTest
{
    [TestMethod]
        [DataRow("123456", "1111311111113111311111313131111111111131113131113111111131311111311")]
        [DataRow("7890", "11111111113131311111311111311131111111313111311")]
    public void Standard2of5MatchesVector(string content, string expected)
    {
        Assert.AreEqual(expected, ToWidths(Standard2of5Symbology.Encode(content)));
    }

    [TestMethod]
        [DataRow("12345", "2121122121121212122112122121121212122112211221121221211212212121321211212")]
        [DataRow("0", "21211221121212121212121212121212321211212")]
        [DataRow("9ABCDEF", "21211221211212211221122121211221121221212112212112212121212121211212211221212121321211212")]
    public void PlesseyMatchesVector(string content, string expected)
    {
        Assert.AreEqual(expected, ToWidths(PlesseySymbology.Encode(content, 1, 2).Data));
    }

    [TestMethod]
    public void PlesseyTerminationBarIsOneWideAndOneNarrowElement()
    {
        (bool[] data, string checkDigits) = PlesseySymbology.Encode("123ABC", 2, 6);

        Assert.AreEqual("0B", checkDigits);
        // Of a ZD621: 6 and 2 dots, the termination bar has 8
        Assert.AreEqual("626226626226262626622626626226262662266262622662262662622626262662622662862622626", ToWidths(data));
    }

    [TestMethod]
        [DataRow(PostalBarcodeType.Postnet, "12345", "FTTTFFTTFTFTTFFTTFTTFTFTFTTFTFTF")]
        [DataRow(PostalBarcodeType.Postnet, "123456789", "FTTTFFTTFTFTTFFTTFTTFTFTFTTFFTTFTTTFFTTFTFTFTTTFTFTF")]
        [DataRow(PostalBarcodeType.Postnet, "12345678901", "FTTTFFTTFTFTTFFTTFTTFTFTFTTFFTTFTTTFFTTFTFTFTTFFTTTTTTFFTFTTFF")]
        [DataRow(PostalBarcodeType.Planet, "12345678901", "FFFFTTFFTFTFFTTFFTFFTFTFTFFTTFFTFFFTTFFTFTFTFFTTFFFFFFTTFTFFTF")]
        [DataRow(PostalBarcodeType.IntelligentMail, "01234567094987654321", "ATTFATTDTTADTAATTDTDTATTDAFDDFADFDFTFFFFFTATFAAAATDFFTDAADFTFDTDT")]
        [DataRow(PostalBarcodeType.IntelligentMail, "0123456709498765432101234", "DTTAFADDTTFTDTFTFDTDDADADAFADFATDDFTAAAFDTTADFAAATDFDTDFADDDTDFFT")]
        [DataRow(PostalBarcodeType.IntelligentMail, "01234567094987654321012345678", "ADFTTAFDTTTTFATTADTAAATFTFTATDAAAFDDADATATDTDTTDFDTDATADADTDFFTFA")]
        [DataRow(PostalBarcodeType.IntelligentMail, "0123456709498765432101234567891", "AADTFFDFTDADTAADAATFDTDDAAADDTDTTDAFADADDDTFFFDDTTTADFAAADFTDAADA")]
    public void PostalMatchesVector(PostalBarcodeType type, string content, string expected)
    {
        StackedSymbol symbol = PostalSymbology.Encode(content, type, 2, 80);

        // A bar of 2 dots and a space of 3
        Assert.HasCount(expected.Length * 5 - 3, symbol.Rows[0]);
        Assert.AreEqual(expected, string.Concat(expected.Select((_, bar) => GetPostalBar(symbol, bar * 5))));
        CollectionAssert.AreEqual(
            type == PostalBarcodeType.IntelligentMail ? new int[] { 26, 28, 26 } : [48, 32],
            symbol.RowHeights);
    }

    [TestMethod]
    [DataRow(1, 3)]
    [DataRow(2, 5)]
    [DataRow(3, 8)]
    [DataRow(4, 10)]
    public void PostalSpaceIsOneAndAHalfBarsRoundedUp(int moduleWidth, int pitch)
    {
        bool[] row = PostalSymbology.Encode("12345", PostalBarcodeType.Postnet, moduleWidth, 80).Rows[1];

        Assert.HasCount(31 * pitch + moduleWidth, row);
        Assert.IsTrue(row[pitch]);
        Assert.IsFalse(row[pitch - 1]);
    }

    [TestMethod]
    [DataRow(PostalBarcodeType.Postnet, "12345")]
    [DataRow(PostalBarcodeType.IntelligentMail, "01234567094987654321")]
    public void PostalKeepsAnyHeight(PostalBarcodeType type, string content)
    {
        for (int height = 1; height <= 10; height++)
        {
            StackedSymbol symbol = PostalSymbology.Encode(content, type, 2, height);

            Assert.HasCount(symbol.Rows.Length, symbol.RowHeights);
            Assert.AreEqual(height, symbol.RowHeights.Sum());
            Assert.IsGreaterThan(0, symbol.RowHeights.Min());
        }
    }

    [TestMethod]
        [DataRow(DataBarType.Omnidirectional, "2001234567890", "01111331151274111221215125121112112833212123211")]
        [DataRow(DataBarType.Omnidirectional, "0000000000001", "01111112181382117211111111112117118321812111111")]
        [DataRow(DataBarType.Truncated, "0950110153000", "01151115111382114121113213212123116522312132211")]
        [DataRow(DataBarType.Limited, "1501234567890", "011322232121111231121111211221121211232132222115")]
        [DataRow(DataBarType.Limited, "0000000000000", "011111111111161631113111121211111111111116163115")]
        [DataRow(DataBarType.Expanded, "0109501101530003", "011411152211841134312211162121131146322116122331131323641111")]
        [DataRow(DataBarType.Expanded, "01950123456789033103000123", "01111313431184111135231133231221114632113331314111432364111312162111")]
        [DataRow(DataBarType.Expanded, "10ABC-1\u001D21xyz9", "011323232111841111131523116241111156223153111131522213641132312231412111521182341511113113312333461111")]
        [DataRow(DataBarType.Expanded, "01972159202211901727021021956", "011312142131841132131241333112311156216241111251231213641121152222332142111182311451212121522223461111")]
        [DataRow(DataBarType.UpcA, "03600029145", "11132111411111432113211321111111212231122221113212312122111")]
        [DataRow(DataBarType.UpcE, "04210000526", "111231121221321221211142221111111")]
        [DataRow(DataBarType.Ean13, "590123412345", "11131121123122221221411231111111222121221411113212311312111")]
        [DataRow(DataBarType.Ean8, "1234567", "1112221212214111132111111231111413123211111")]
    public void LinearDataBarMatchesVector(DataBarType type, string content, string expected)
    {
        StackedSymbol symbol = DataBarSymbology.Encode(content, type, 1, 1, 25, 22);

        Assert.HasCount(1, symbol.Rows);
        string actual = ToWidths(symbol.Rows[0]);

        // The retail types have their quiet zones
        Assert.AreEqual(type >= DataBarType.UpcA ? $"07{expected}7" : expected, actual);
    }

    [TestMethod]
        [DataRow(DataBarType.Stacked, "2001234567890", 22,
            "01010001110100000100111111100001010011011011111010/" +
            "00001110101011011010010101011010101001001001010000/" +
            "10110000010010100101100000000111000110110110001101")]
        [DataRow(DataBarType.StackedOmnidirectional, "2001234567890", 22,
            "01010001110100000100111111100001010011011011111010/" +
            "00001110001011111010000000010100101100100100000000/" +
            "00000101010101010101010101010101010101010101010000/" +
            "00001111101101011010010101010000111001001001110000/" +
            "10110000010010100101100000000111000110110110001101")]
        [DataRow(DataBarType.Expanded, "01950123456789033103000123", 4,
            "10100010001111000101111111100001010111000001100010111000110001001101011110000001110010111000111011101/" +
            "00011101110000111010000000010100101000111110011101000111001110110010100001010100001101000111000100000/" +
            "00001010101010101010101010101010101010101010101010101010101010101010101010101010101010101010101010000/" +
            "00000001010000111001010000001010010111011011111100000000000000000000000000000000000000000000000000000/" +
            "01011110101111000110001111110000101000100100000011010000000000000000000000000000000000000000000000000")]
        [DataRow(DataBarType.Expanded, "0109501101530003", 2,
            "01010000110011000110111111110000101110010000101100010/" +
            "00001111001100111001000000001010010001101111010010000/" +
            "00000101010101010101010101010101010101010101010100000/" +
            "00001111100100101110100001010100001100101111110110000/" +
            "10100000011011010001011110000001110011010000001001101/" +
            "00001111100100101110100001010100001100101111110110000/" +
            "00000101010101010101010101010101010101010101010100000/" +
            "00001000101110111001010000001010010111100111110110000/" +
            "01000111010001000110001111110000101000011000001001010")]
        [DataRow(DataBarType.StackedOmnidirectional, "4897660660780", 22,
            "01000100110110000100011111111001010100100001110010/" +
            "00001011001001111010100000000100101011011110000000/" +
            "00000101010101010101010101010101010101010101010000/" +
            "00000000001101011010000000000100111110111001010000/" +
            "10101111110010100101111111110111000001000110101101")]
        [DataRow(DataBarType.Expanded, "019224730419255539228792", 4,
            "010010111100100000101111111100001010010000011101100110010001100011101011111100001110011001000110011101/" +
            "000001000011011111010000000010100101101111100010011001101110011100010100000010100001100110111001100000/" +
            "000001010101010101010101010101010101010101010101010101010101010101010101010101010101010101010101010000/" +
            "000000100000000101100101111100111011110001011001000100101000000101000110100001100000000000000000000000/" +
            "101110011111111010011010000011000100001110100110111010000111111000111001011110011101000000000000000000")]
        [DataRow(DataBarType.Omnidirectional, "2001234567890|10ABC", 22,
            "1101101110100001001000010001011011110001110010011101001111011110100100011011001100001100110110001010/" +
            "1101101100111011011100001001111101100011011010011001001001100011111010011101011001000000110010001010/" +
            "1101101000110111110101000001000111010000110010011001101001111001000001011100110010111110111010001010/" +
            "0000000000111011010000100000010101001010000100110111001110101101111010000010101000101111110001010000/" +
            "0000010011000100101111001111100000010101111011001000110001010010000101111100000111010000001110100101")]
        [DataRow(DataBarType.Gs1128CompositeAB, "0103212345678906|10ABC", 22,
            "0000000000000000000001101101110100001001000010001011011110001110010011101001111011110100100011011001100001100110110001010000000000000000000000000/" +
            "0000000000000000000001101101100111011011100001001111101100011011010011001001001100011111010011101011001000000110010001010000000000000000000000000/" +
            "0000000000000000000001101101000110111110101000001000111010000110010011001101001111001000001011100110010111110111010001010000000000000000000000000/" +
            "0010110001100001010001001100100110110110011100100011011000100100010100010011101111010011001001000010110011011100010100001000100010010011100010100/" +
            "1101001110011110101110110011011001001001100011011100100111011011101011101100010000101100110110111101001100100011101011110111011101101100011101011")]
        [DataRow(DataBarType.Gs1128CompositeC, "0103212345678906|10ABC", 22,
            "1111111101010100011101010111000000111010100011100001110111110111010010000010000100010111011010110000001010000010001000011110101001111000111111101000101001/" +
            "1111111101010100011110101000010000111010110000010001111010001100011010110010001111110110000010111001001110011001110100011111010101100000111111101000101001/" +
            "1111111101010100011101010011111100100011110100000101000011001001110011101011111000100101110000001001101001110111001111010101000011110000111111101000101001/" +
            "0000000001011000110000101000100110010011011011001110010001101100010010001010001001110111101001100100100001011001101110100001000101110011101001110001010000/" +
            "0000000110100111001111010111011001101100100100110001101110010011101101110101110110001000010110011011011110100110010001011110111010001100010110001110101100")]
        [DataRow(DataBarType.Ean13, "590123412345|10ABC", 22,
            "110110111010000100100001000101101111000111001001110100111101111010010001101100110000110011011000101/" +
            "110110110011101101110000100111110110001101101001100100100110001111101001110101100100000011001000101/" +
            "110110100011011111010100000100011101000011001001100110100111100100000101110011001011111011101000101/" +
            "000100000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000010/" +
            "001000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000001/" +
            "000100000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000010/" +
            "000101000101101001110110011001001101111010011101010101100110110110010000101011100100111010001001010")]
    public void StackedDataBarMatchesVector(DataBarType type, string content, int segments, string expected)
    {
        StackedSymbol symbol = DataBarSymbology.Encode(content, type, 1, 1, 25, segments);

        Assert.AreEqual(expected, string.Join('/', Trim(symbol.Rows)));
    }

    [TestMethod]
    [DataRow(DataBarType.Omnidirectional, "2001234567890", 22, new int[] { 33 }, new int[] { 33 })]
    [DataRow(DataBarType.Truncated, "2001234567890", 22, new int[] { 13 }, new int[] { 13 })]
    [DataRow(DataBarType.Stacked, "2001234567890", 22, new int[] { 5, 1, 7 }, new int[] { 5, 2, 7 })]
    [DataRow(DataBarType.StackedOmnidirectional, "2001234567890", 22, new int[] { 33, 1, 1, 1, 33 }, new int[] { 33, 2, 2, 2, 33 })]
    [DataRow(DataBarType.Limited, "1001234567890", 22, new int[] { 10 }, new int[] { 10 })]
    [DataRow(DataBarType.Expanded, "0109501101530003", 22, new int[] { 34 }, new int[] { 34 })]
    [DataRow(DataBarType.Expanded, "0109501101530003", 4, new int[] { 34, 1, 1, 1, 34 }, new int[] { 34, 2, 2, 2, 34 })]
    [DataRow(DataBarType.UpcA, "03600029145", 22, new int[] { 74 }, new int[] { 74 })]
    [DataRow(DataBarType.UpcE, "0425261", 22, new int[] { 74 }, new int[] { 74 })]
    [DataRow(DataBarType.Ean13, "590123412345", 22, new int[] { 74 }, new int[] { 74 })]
    [DataRow(DataBarType.Ean8, "1234567", 22, new int[] { 60 }, new int[] { 60 })]
    [DataRow(DataBarType.Stacked, "2001234567890|10ABC", 22, new int[] { 2, 2, 2, 2, 2, 1, 5, 1, 7 }, new int[] { 2, 2, 2, 2, 2, 2, 5, 2, 7 })]
    [DataRow(DataBarType.Ean13, "590123412345|10ABC", 22, new int[] { 2, 2, 2, 2, 2, 2, 74 }, new int[] { 2, 2, 2, 4, 4, 4, 74 })]
    public void DataBarRowsHaveTheHeightOfTheStandard(DataBarType type, string content, int segments, int[] expected, int[] expectedWithHighSeparator)
    {
        // The height parameter is only for the GS1-128 types
        CollectionAssert.AreEqual(
            expected.Select(o => o * 3).ToArray(),
            DataBarSymbology.Encode(content, type, 3, 1, 500, segments).RowHeights);
        CollectionAssert.AreEqual(
            expectedWithHighSeparator,
            DataBarSymbology.Encode(content, type, 1, 2, 500, segments).RowHeights);
    }

    [TestMethod]
    [DataRow(DataBarType.Gs1128CompositeAB, new int[] { 6, 6, 6, 3, 100 })]
    [DataRow(DataBarType.Gs1128CompositeC, new int[] { 9, 9, 9, 3, 100 })]
    public void Gs1128CompositeHasItsHeightInDots(DataBarType type, int[] expected)
    {
        StackedSymbol symbol = DataBarSymbology.Encode("0103212345678906|10ABC", type, 3, 1, 100, 22);

        CollectionAssert.AreEqual(expected, symbol.RowHeights);
        Assert.AreEqual(30, Array.IndexOf(symbol.Rows[^1], true));
    }

    [TestMethod]
    public void Gs1128CompositeABGrowsToComponentB()
    {
        StackedSymbol symbol = DataBarSymbology.Encode("0103212345678906|91" + new string('A', 50), DataBarType.Gs1128CompositeAB, 1, 1, 25, 22);

        // 15 rows, a separator and the GS1-128
        Assert.HasCount(17, symbol.Rows);
        Assert.AreEqual(2, symbol.RowHeights[0]);
    }

    [TestMethod]
    [DataRow(DataBarType.Omnidirectional, "123", "0000000000123")]
    [DataRow(DataBarType.Limited, "123", "0000000000123")]
    [DataRow(DataBarType.UpcA, "123", "00000000123")]
    [DataRow(DataBarType.UpcE, "4210000526", "0425261")]
    [DataRow(DataBarType.UpcE, "01234500006", "0123456")]
    [DataRow(DataBarType.UpcE, "01234000005", "0123454")]
    [DataRow(DataBarType.UpcE, "01230000045", "0123453")]
    public void DataBarCompletesShortData(DataBarType type, string content, string complete)
    {
        StackedSymbol expected = DataBarSymbology.Encode(complete, type, 1, 1, 25, 22);
        StackedSymbol actual = DataBarSymbology.Encode(content, type, 1, 1, 25, 22);

        CollectionAssert.AreEqual(expected.Rows[0], actual.Rows[0]);
    }

    [TestMethod]
    [DataRow(DataBarType.Omnidirectional, "")]
    [DataRow(DataBarType.Omnidirectional, "12345678901234", DisplayName = "Omnidirectional, too long")]
    [DataRow(DataBarType.StackedOmnidirectional, "12A")]
    [DataRow(DataBarType.Stacked, " 123")]
    [DataRow(DataBarType.Limited, "2000000000000", DisplayName = "Limited, first digit above 1")]
    [DataRow(DataBarType.Expanded, "(01)09501101530003", DisplayName = "Expanded, parentheses")]
    [DataRow(DataBarType.Expanded, "0109501101530004", DisplayName = "Expanded, wrong check digit")]
    [DataRow(DataBarType.Expanded, "10ABC\u00E9")]
    [DataRow(DataBarType.Expanded, "99ABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJKLMNOPQRSTUVWXYZABCDEFGHIJ", DisplayName = "Expanded, too long")]
    [DataRow(DataBarType.UpcA, "123456789012")]
    [DataRow(DataBarType.UpcE, "2123456", DisplayName = "UPC-E, number system 2")]
    [DataRow(DataBarType.UpcE, "01234567890", DisplayName = "UPC-E, UPC-A that cannot be shortened")]
    [DataRow(DataBarType.Ean13, "12345678901X")]
    [DataRow(DataBarType.Ean8, "12345678")]
    [DataRow(DataBarType.Gs1128CompositeAB, "0103212345678906", DisplayName = "GS1-128 without component")]
    [DataRow(DataBarType.Gs1128CompositeAB, "|10ABC")]
    [DataRow(DataBarType.Gs1128CompositeC, "0103212345678906|")]
    [DataRow(DataBarType.Omnidirectional, "123|10A|21B", DisplayName = "Three components")]
    [DataRow(DataBarType.Gs1128CompositeAB, "0103212345678906|4\u001Dc298\u00E947909", DisplayName = "Component with other characters")]
    [DataRow((DataBarType)13, "123")]
    public void DataBarThrowsForInvalidData(DataBarType type, string content)
    {
        Assert.Throws<ArgumentException>(() => DataBarSymbology.Encode(content, type, 2, 1, 25, 22));
    }

    [TestMethod]
    [DataRow(DataBarType.Gs1128CompositeAB, 400)]
    [DataRow(DataBarType.Gs1128CompositeC, 2500)]
    [DataRow(DataBarType.Omnidirectional, 400)]
    public void ComponentThatIsTooLongThrows(DataBarType type, int length)
    {
        string linear = type == DataBarType.Omnidirectional ? "2001234567890" : "0103212345678906";

        Assert.Throws<ArgumentException>(() => DataBarSymbology.Encode($"{linear}|91{new string('A', length)}", type, 2, 1, 25, 22));
    }

    [TestMethod]
    [DataRow(PostalBarcodeType.Postnet, "")]
    [DataRow(PostalBarcodeType.Postnet, "123456")]
    [DataRow(PostalBarcodeType.Postnet, "1234A")]
    [DataRow(PostalBarcodeType.Postnet, "123456789012")]
    [DataRow(PostalBarcodeType.Planet, "1234567890")]
    [DataRow(PostalBarcodeType.IntelligentMail, "01234567094987654321-01234")]
    [DataRow(PostalBarcodeType.IntelligentMail, "05234567094987654321", DisplayName = "Intelligent Mail, second digit above 4")]
    [DataRow(PostalBarcodeType.IntelligentMail, "01234567094987654321012345678912")]
    [DataRow((PostalBarcodeType)2, "12345")]
    public void PostalThrowsForInvalidData(PostalBarcodeType type, string content)
    {
        Assert.Throws<ArgumentException>(() => PostalSymbology.Encode(content, type, 2, 80));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("12G")]
    [DataRow("1 2")]
    public void PlesseyThrowsForInvalidData(string content)
    {
        Assert.Throws<ArgumentException>(() => PlesseySymbology.Encode(content, 2, 5));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("12A")]
    public void Standard2of5ThrowsForInvalidData(string content)
    {
        Assert.Throws<ArgumentException>(() => Standard2of5Symbology.Encode(content));
    }

    /// <returns>width of each bar and space, with a 0 first when the row starts with a space</returns>
    private static string ToWidths(bool[] modules)
    {
        string widths = modules[0] ? "" : "0";
        int start = 0;

        for (int i = 1; i <= modules.Length; i++)
        {
            if (i == modules.Length || modules[i] != modules[start])
            {
                widths += i - start;
                start = i;
            }
        }

        return widths;
    }

    /// <returns>rows of 0 and 1 without the columns that are empty at the left and at the right</returns>
    private static string[] Trim(bool[][] rows)
    {
        int start = rows.Min(row => Array.IndexOf(row, true));
        int end = rows.Max(row => Array.LastIndexOf(row, true)) + 1;

        return [.. rows.Select(row => string.Concat(row[start..end].Select(o => o ? '1' : '0')))];
    }

    /// <returns>F for a full bar, A with the upper, D with the lower part, T for a short one</returns>
    private static char GetPostalBar(StackedSymbol symbol, int column)
    {
        bool hasUpper = symbol.Rows[0][column];

        if (symbol.Rows.Length < 3)
        {
            return hasUpper ? 'F' : 'T';
        }

        return (hasUpper, symbol.Rows[2][column]) switch
        {
            (true, true) => 'F',
            (true, false) => 'A',
            (false, true) => 'D',
            _ => 'T'
        };
    }
}
