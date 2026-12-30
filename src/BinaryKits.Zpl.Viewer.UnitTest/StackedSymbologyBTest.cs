using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Viewer.Symologies;

using CodeGlyphX;
using CodeGlyphX.CodablockF;
using CodeGlyphX.Code49;
using CodeGlyphX.Pdf417;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BinaryKits.Zpl.Viewer.UnitTest;

/// <summary>
/// MicroPDF417, CODABLOCK, Code 49 and TLC39. <c>Data/stacked-symbology-vectors.tsv</c> is recorded from bwip-js 4.11.4:
/// command, data, mode or columns, size and the first 8 bytes of the SHA-256 of the modules as 0 and 1, rows separated
/// by a slash. The TLC39 lines have the MicroPDF417 only, made from its codewords.
/// </summary>
[TestClass]
public sealed class StackedSymbologyBTest
{
    [TestMethod]
    public void ModulesMatchTheRecordedOnes()
    {
        List<string> failures = [];

        foreach (string line in File.ReadLines(Path.Combine("Data", "stacked-symbology-vectors.tsv")))
        {
            string[] fields = line.Split('\t');
            string content = JsonSerializer.Deserialize<string>(fields[1]);
            bool[][] modules = Encode(fields[0], content, fields[2]);
            string size = $"{modules[0].Length}x{modules.Length}";
            byte[] hash = SHA256.HashData(Encoding.ASCII.GetBytes(string.Join('/', modules.Select(ToBits))));

            if (size != fields[3] || Convert.ToHexString(hash)[..16] != fields[4])
            {
                failures.Add($"{fields[0]} {fields[1]} {fields[2]}: {size}, expected {fields[3]}");
            }
        }

        Assert.IsEmpty(failures, string.Join('\n', failures));
    }

    [TestMethod]
    public void MicroPdf417HasTheSizeOfEveryMode()
    {
        // Columns, rows, letters and digits that fit, from the ^BF page of the ZPL guide
        (int Columns, int Rows, int Letters, int Digits)[] modes =
        [
            (1, 11, 6, 8), (1, 14, 12, 17), (1, 17, 18, 26), (1, 20, 22, 32), (1, 24, 30, 44), (1, 28, 38, 55),
            (2, 8, 14, 20), (2, 11, 24, 35), (2, 14, 36, 52), (2, 17, 46, 67), (2, 20, 56, 82), (2, 23, 64, 93),
            (2, 26, 72, 105), (3, 6, 10, 14), (3, 8, 18, 26), (3, 10, 26, 38), (3, 12, 34, 49), (3, 15, 46, 67),
            (3, 20, 66, 96), (3, 26, 90, 132), (3, 32, 114, 167), (3, 38, 138, 202), (3, 44, 162, 237), (4, 6, 22, 32),
            (4, 8, 34, 49), (4, 10, 46, 67), (4, 12, 58, 85), (4, 15, 76, 111), (4, 20, 106, 155), (4, 26, 142, 208),
            (4, 32, 178, 261), (4, 38, 214, 313), (4, 44, 250, 366), (4, 4, 14, 20)
        ];
        int[] widths = [38, 55, 82, 99];

        for (int mode = 0; mode < modes.Length; mode++)
        {
            (int columns, int rows, int letters, int digits) = modes[mode];

            foreach (string content in new[] { new string('Q', letters), new string('7', digits) })
            {
                StackedSymbol symbol = MicroPdf417Symbology.Encode(content, mode, 3, 7);

                Assert.HasCount(rows, symbol.Rows, $"Mode {mode}");
                Assert.IsTrue(symbol.Rows.All(row => row.Length == widths[columns - 1] * 3), $"Mode {mode}");
                Assert.IsTrue(symbol.RowHeights.SequenceEqual(Enumerable.Repeat(7, rows)), $"Mode {mode}");
                Assert.IsTrue(MicroPdf417Decoder.TryDecode(CreateMatrix(symbol, 3), out string decoded), $"Mode {mode}");
                Assert.AreEqual(content, decoded);
            }

            Assert.ThrowsExactly<ArgumentException>(() => MicroPdf417Symbology.Encode(new string('Q', letters + 1), mode, 1, 1));
        }
    }

    [TestMethod]
    [DataRow("caf\u00E9 cr\u00E8me")]
    [DataRow("\u6F22\u5B57 ABC")]
    [DataRow("\u0663\u0664")]
    [DataRow("a1, B2; 12345678901234567 \u0001")]
    public void MicroPdf417KeepsItsData(string content)
    {
        StackedSymbol symbol = MicroPdf417Symbology.Encode(content, 28, 1, 1);

        Assert.IsTrue(MicroPdf417Decoder.TryDecode(CreateMatrix(symbol, 1), out string decoded));
        Assert.AreEqual(content, decoded);
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("A", -1)]
    [DataRow("A", 34)]
    public void MicroPdf417RejectsInvalidInput(string content, int mode)
    {
        Assert.Throws<ArgumentException>(() => MicroPdf417Symbology.Encode(content, mode, 2, 4));
    }

    // Rows of the BWIPP tests for codablocka, the example of AIM HD-13-005 and its figure 9 among them
    [TestMethod]
    [DataRow("CODABLOCK A IS CODE 39 STACKED IN ROWS", 10, null, "OCODABLOCK O|0A IS CODE 0|139 STACKED1|2 IN ROWSTO2")]
    [DataRow("ABCD4", 5, null, "MABCD4M|0   Z00")]
    [DataRow("CODABLOCK A", 5, null, "NCODABN|0LOCK 0|1A  B+1")]
    public void CodablockAHasTheRowsOfTheSpecification(string content, int columns, int? rows, string expected)
    {
        AssertCodablockA(CodablockSymbology.Encode(content, CodablockMode.A, true, columns, rows, 1, 3, 8), expected);
    }

    [TestMethod]
    public void CodablockAIsPaddedToItsRows()
    {
        StackedSymbol symbol = CodablockSymbology.Encode("ABCD4", CodablockMode.A, true, 5, 3, 1, 3, 8);

        Assert.HasCount(7, symbol.Rows);
        CollectionAssert.AreEqual(CreateCode39("NABCD4N"), symbol.Rows[1]);
        CollectionAssert.AreEqual(CreateCode39("1   I81"), symbol.Rows[5]);
    }

    [TestMethod]
    public void CodablockASeparatorsKeepTheStartAndStopCharacters()
    {
        StackedSymbol symbol = CodablockSymbology.Encode("ABCD4", CodablockMode.A, true, 5, null, 2, 3, 8);

        Assert.AreEqual(new string('1', 286), ToBits(symbol.Rows[0]));
        Assert.AreEqual(
            Widen("1000101110111010" + new string('1', 111) + "0100010111011101", 2),
            ToBits(symbol.Rows[2]));
        Assert.AreEqual(new string('1', 286), ToBits(symbol.Rows[4]));
        CollectionAssert.AreEqual(new[] { 2, 16, 2, 16, 2 }, symbol.RowHeights);
    }

    [TestMethod]
    [DataRow("ABCDEFGHI", 3, 3, "NABCN|0DEF0|1GHI1")]
    [DataRow("ABCDEFGH", 3, null, "NABCN|0DEF0|1GH 1")]
    [DataRow("ABCDEF", null, 2, "MABCM|0DEF0")]
    public void CodablockAWithoutCheckDigitsUsesAllCells(string content, int? columns, int? rows, string expected)
    {
        AssertCodablockA(CodablockSymbology.Encode(content, CodablockMode.A, false, columns, rows, 1, 3, 8), expected);
    }

    [TestMethod]
    [DataRow(null, null)]
    [DataRow(null, 1)]
    [DataRow(6, 1)]
    [DataRow(63, null)]
    public void CodablockAWithOneRowHasNoCheckDigits(int? columns, int? rows)
    {
        AssertCodablockA(CodablockSymbology.Encode("ABC123", CodablockMode.A, true, columns, rows, 1, 3, 8), "LABC123");
    }

    [TestMethod]
    [DataRow(true, 7, "LABCD4  ")]
    [DataRow(true, 5, "MABCD4M|0   Z00")]
    [DataRow(false, 5, "LABCD4")]
    [DataRow(false, 4, "MABCDM|04   0")]
    public void CodablockACountsCheckDigitsForItsRows(bool checkDigits, int columns, string expected)
    {
        AssertCodablockA(CodablockSymbology.Encode("ABCD4", CodablockMode.A, checkDigits, columns, null, 1, 3, 8), expected);
    }

    [TestMethod]
    public void CodablockAHasUpTo22Rows()
    {
        StackedSymbol symbol = CodablockSymbology.Encode(new string('A', 1340), CodablockMode.A, true, 61, null, 1, 3, 1);

        Assert.HasCount(45, symbol.Rows);
        CollectionAssert.AreEqual(CreateCode39($"%{new string('A', 61)}%"), symbol.Rows[1]);

        // The indicators are beside the start and stop characters, 16 modules with the gap
        string lastRow = ToBits(symbol.Rows[^2]);
        StringAssert.StartsWith(lastRow, ToBits(CreateCode39($"K{new string('A', 59)}"))[..^16]);
        StringAssert.EndsWith(lastRow, ToBits(CreateCode39("K"))[16..]);
        Assert.ThrowsExactly<ArgumentException>(() => CodablockSymbology.Encode(new string('A', 1341), CodablockMode.A, true, 61, null, 1, 3, 1));
        Assert.ThrowsExactly<ArgumentException>(() => CodablockSymbology.Encode(new string('A', 1500), CodablockMode.A, true, null, 22, 1, 3, 1));
    }

    [TestMethod]
    [DataRow(null, null, 2)]
    [DataRow(null, 1, 2)]
    [DataRow(null, 3, 3)]
    [DataRow(null, 4, 4)]
    [DataRow(63, null, 2)]
    [DataRow(4, 2, 12)]
    public void CodablockFChoosesItsColumns(int? columns, int? rows, int expectedRows)
    {
        const string content = "ZEBRA TECHNOLOGIES 333 CORPORATE WOODS PARKWAY";
        StackedSymbol symbol = CodablockSymbology.Encode(content, CodablockMode.F, true, columns, rows, 2, 3, 8);

        Assert.HasCount(expectedRows * 2 + 1, symbol.Rows);
        CollectionAssert.AreEqual(new[] { 2, 16, 2 }, symbol.RowHeights[..3]);
        Assert.IsTrue(CodablockFDecoder.TryDecode(CreateMatrix(symbol, 2), out CodablockFDecoded decoded));
        Assert.AreEqual(content, decoded.Text);
        Assert.IsFalse(decoded.IsGs1);
    }

    [TestMethod]
    [DataRow("0112345678901231", "0112345678901231")]
    [DataRow("(01)|A", "(01)|A")]
    [DataRow("A\u0080B\u0084C", "A\u001DB\0C")]
    public void CodablockEStartsWithFnc1(string content, string expected)
    {
        StackedSymbol symbol = CodablockSymbology.Encode(content, CodablockMode.E, true, 8, null, 1, 3, 8);

        Assert.IsTrue(CodablockFDecoder.TryDecode(CreateMatrix(symbol, 1), out CodablockFDecoded decoded));
        Assert.AreEqual(expected, decoded.Text);
        Assert.IsTrue(decoded.IsGs1);
    }

    [TestMethod]
    [DataRow("", CodablockMode.A, 8, null)]
    [DataRow("", CodablockMode.F, 8, null)]
    [DataRow("abc", CodablockMode.A, 8, null)]
    [DataRow("AB*", CodablockMode.A, 8, null)]
    [DataRow("ABC", CodablockMode.A, 1, null)]
    [DataRow("ABC", CodablockMode.A, 8, 23)]
    [DataRow("ABC", CodablockMode.F, 3, null)]
    [DataRow("ABC", CodablockMode.F, 63, 2)]
    [DataRow("ABC", CodablockMode.F, 8, 5)]
    [DataRow("AB\u0085", CodablockMode.F, 8, null)]
    [DataRow("AB\uE001", CodablockMode.E, 8, null)]
    [DataRow("AB\u0083", CodablockMode.E, 8, null)]
    public void CodablockRejectsInvalidInput(string content, CodablockMode mode, int? columns, int? rows)
    {
        Assert.Throws<ArgumentException>(() => CodablockSymbology.Encode(content, mode, true, columns, rows, 2, 3, 8));
    }

    [TestMethod]
    public void CodablockFRejectsDataThatIsTooLong()
    {
        Assert.Throws<ArgumentException>(() => CodablockSymbology.Encode(new string('A', 2727), CodablockMode.F, true, 62, null, 2, 3, 8));
    }

    [TestMethod]
    [DataRow(0, "HELLO", "HELLO", "HELLO")]
    [DataRow(0, "A>BC<0", "AbC'", "AbC'")]
    [DataRow(0, "A=12345=B", "A12345B", "A12345B")]
    [DataRow(1, "HELLO", "HELLO", "HELLO")]
    [DataRow(2, "12345", "12345", "12345")]
    [DataRow(2, "12", "12", "12")]
    [DataRow(2, "12=AB", "12AB", "12AB")]
    [DataRow(2, "1234567890123=AB", "1234567890123AB", "1234567890123AB")]
    [DataRow(3, "1HELLO", "HELLO", "HELLO", DisplayName = "First of two")]
    [DataRow(4, "0ABC", "'ABC", "'ABC")]
    [DataRow(5, "A1", "a1", "a1")]
    [DataRow(0, "A:B", "AB", "A\u001DB")]
    // An invalid sequence ends the data
    [DataRow(0, "ABCdEF", "ABC", "ABC")]
    [DataRow(0, "AB<<C", "AB", "AB")]
    [DataRow(0, "AB<%C", "AB", "AB")]
    [DataRow(0, "AB>", "AB", "AB")]
    [DataRow(0, "AB=C", "AB", "AB")]
    [DataRow(2, "12345A", "12345", "12345")]
    public void Code49TranslatesTheInternalCharacters(int mode, string content, string interpretation, string text)
    {
        (StackedSymbol symbol, string line) = Code49Symbology.Encode(content, mode, 1, 4);

        Assert.AreEqual(interpretation, line);
        Assert.IsTrue(Code49Decoder.TryDecode(CreateMatrix(symbol, 1), out Code49Decoded decoded));
        Assert.AreEqual(text, decoded.Text);
        Assert.AreEqual(mode, decoded.Mode);
    }

    [TestMethod]
    public void Code49PacksEveryNumberOfDigits()
    {
        for (int length = 1; length <= 81; length++)
        {
            string content = string.Concat(Enumerable.Range(1, length).Select(o => o % 10));
            (StackedSymbol symbol, _) = Code49Symbology.Encode(content, 2, 1, 1);

            Assert.IsTrue(Code49Decoder.TryDecode(CreateMatrix(symbol, 1), out Code49Decoded decoded), content);
            Assert.AreEqual(content, decoded.Text);
        }
    }

    [TestMethod]
    public void Code49ShiftsReachAllOfAscii()
    {
        const string characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
        HashSet<char> shifted = [];

        foreach (string content in characters.SelectMany(o => new[] { $"<{o}", $">{o}" }).Where(o => o != "<%"))
        {
            (StackedSymbol symbol, string interpretation) = Code49Symbology.Encode(content, 0, 1, 1);

            Assert.IsTrue(Code49Decoder.TryDecode(CreateMatrix(symbol, 1), out Code49Decoded decoded), content);
            Assert.AreEqual(decoded.Text, interpretation, content);
            shifted.Add(interpretation[0]);
        }

        Assert.IsTrue(Enumerable.Range(0, 128).All(o => shifted.Contains((char)o) || characters.Contains((char)o)));
    }

    [TestMethod]
    public void Code49HasSeparatorsOfOneModule()
    {
        (StackedSymbol symbol, string interpretation) = Code49Symbology.Encode("Hello", null, 2, 10);

        Assert.AreEqual("Hello", interpretation);
        CollectionAssert.AreEqual(new[] { 2, 20, 2, 20, 2 }, symbol.RowHeights[..5]);

        // The quiet zones are 10 modules on the left and 1 on the right
        Assert.AreEqual(new string('1', 162), ToBits(symbol.Rows[0]));
        Assert.AreEqual(new string('0', 20) + new string('1', 140) + "00", ToBits(symbol.Rows[2]));
        Assert.AreEqual(new string('1', 162), ToBits(symbol.Rows[^1]));
    }

    [TestMethod]
    [DataRow("", null)]
    [DataRow("\u00E9", null)]
    [DataRow("", 0)]
    [DataRow("abc", 0)]
    [DataRow("A", 2)]
    [DataRow("1", 3)]
    [DataRow("0ABC", 3)]
    [DataRow("%", 4)]
    [DataRow(">A", 5)]
    [DataRow("A", 6)]
    [DataRow("A", -1)]
    public void Code49RejectsInvalidInput(string content, int? mode)
    {
        Assert.Throws<ArgumentException>(() => Code49Symbology.Encode(content, mode, 2, 10));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow(0)]
    public void Code49RejectsDataThatIsTooLong(int? mode)
    {
        Assert.Throws<ArgumentException>(() => Code49Symbology.Encode(new string('A', 50), mode, 2, 10));
    }

    [TestMethod]
    [DataRow("123456")]
    [DataRow("123456,")]
    [DataRow("1234567")]
    [DataRow("1234567,SERIAL")]
    [DataRow("123456 ,SERIAL")]
    public void Tlc39WithoutSerialIsACode39(string content)
    {
        StackedSymbol symbol = Tlc39Symbology.Encode(content, 1, 3, 40, 2, 4);

        Assert.HasCount(1, symbol.Rows);
        CollectionAssert.AreEqual(CreateCode39("123456"), symbol.Rows[0]);
        CollectionAssert.AreEqual(new[] { 40 }, symbol.RowHeights);
    }

    [TestMethod]
    [DataRow("123456,ABCd12345678901234")]
    [DataRow("123456,ABCd12345678901234,5551212,88899")]
    public void Tlc39HasALinkedMicroPdf417(string content)
    {
        StackedSymbol symbol = Tlc39Symbology.Encode(content, 2, 2, 40, 2, 4);

        // Code 39 of 103 modules, quiet zone of 10, the character T of 12
        const string flag = "101011011001";
        string code39 = ToBits(Code39Symbology.Encode("123456")).Replace("111", "11").Replace("000", "00");
        Assert.AreEqual(Widen(code39 + new string('0', 10) + flag, 2), ToBits(symbol.Rows[^1]));
        Assert.AreEqual(40, symbol.RowHeights[^1]);

        Assert.IsTrue(symbol.Rows.All(row => row.Length == 250));
        Assert.IsTrue(symbol.RowHeights[..^1].All(height => height == 4));

        foreach (string row in symbol.Rows[..^1].Select(ToBits))
        {
            // Above the first space of the Code 39
            Assert.AreEqual("0011", row[..4]);
            Assert.AreEqual("11", row[198..200]);
            Assert.AreEqual(new string('0', 50), row[200..]);
        }
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("12345")]
    [DataRow("12345,SERIAL")]
    [DataRow("A23456")]
    [DataRow("123456,SERIAL-1")]
    [DataRow("123456,S1,,A")]
    [DataRow("123456,ABCDEFGHIJKLMNOPQRSTUVWXYZ")]
    [DataRow("123456,A,ABCDEFGHIJKLMNOPQRSTUVWXYZ")]
    public void Tlc39RejectsInvalidInput(string content)
    {
        Assert.ThrowsExactly<ArgumentException>(() => Tlc39Symbology.Encode(content, 2, 2, 40, 2, 4));
    }

    [TestMethod]
    public void Tlc39HoldsUpTo150Characters()
    {
        string fields = string.Join(',', Enumerable.Repeat("ABCDE1234567890FGHIJKLMNO", 5));

        Assert.HasCount(39, Tlc39Symbology.Encode($"123456,{fields},{new string('A', 20)}", 2, 2, 40, 2, 4).Rows);
        Assert.ThrowsExactly<ArgumentException>(() => Tlc39Symbology.Encode($"123456,{fields},{new string('A', 21)}", 2, 2, 40, 2, 4));
    }

    private static bool[][] Encode(string command, string content, string option)
    {
        return command switch
        {
            "BF" => MicroPdf417Symbology.Encode(content, int.Parse(option), 1, 1).Rows,
            "BBE" => CodablockSymbology.Encode(content, CodablockMode.E, true, int.Parse(option), null, 1, 3, 8).Rows,
            "BBF" => CodablockSymbology.Encode(content, CodablockMode.F, true, int.Parse(option), null, 1, 3, 8).Rows,
            "B4" => Code49Symbology.Encode(content, null, 1, 8).Symbol.Rows,
            "BT" => [.. Tlc39Symbology.Encode(content, 1, 2, 40, 1, 2).Rows[..^1].Select(row => row[1..100])],
            _ => throw new ArgumentException(command)
        };
    }

    private static void AssertCodablockA(StackedSymbol symbol, string expected)
    {
        string[] rows = expected.Split('|');
        Assert.HasCount(rows.Length * 2 + 1, symbol.Rows);

        for (int row = 0; row < rows.Length; row++)
        {
            CollectionAssert.AreEqual(CreateCode39(rows[row]), symbol.Rows[row * 2 + 1], rows[row]);
        }
    }

    /// <returns>Code 39 with wide elements of three modules</returns>
    private static bool[] CreateCode39(string content)
    {
        string bits = ToBits(Code39Symbology.Encode(content));

        // The library may write wide elements with two modules
        return [.. System.Text.RegularExpressions.Regex.Replace(bits, "11+|00+", o => new string(o.Value[0], 3)).Select(o => o == '1')];
    }

    private static BitMatrix CreateMatrix(StackedSymbol symbol, int moduleWidth)
    {
        BitMatrix matrix = new(symbol.Rows[0].Length / moduleWidth, symbol.Rows.Length);

        for (int row = 0; row < matrix.Height; row++)
        {
            for (int column = 0; column < matrix.Width; column++)
            {
                matrix[column, row] = symbol.Rows[row][column * moduleWidth];
            }
        }

        return matrix;
    }

    private static string ToBits(bool[] row) => string.Concat(row.Select(o => o ? '1' : '0'));

    private static string Widen(string bits, int width) => string.Concat(bits.Select(o => new string(o, width)));
}
