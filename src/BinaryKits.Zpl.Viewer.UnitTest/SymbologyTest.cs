using BinaryKits.Zpl.Label;
using BinaryKits.Zpl.Viewer.Symologies;

using CodeGlyphX;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Modules of the symbologies against <c>Data/symbology-vectors.tsv</c>: name, data, size and the first 8 bytes of
    /// the SHA-256 of the modules as 0 and 1, rows separated by a slash. Recorded from ZXing.Net 0.16.11 and the
    /// encoders this project had before CodeGlyphX, so they check the library independently.
    /// </summary>
    [TestClass]
    public sealed class SymbologyTest
    {
        [TestMethod]
        public void ModulesMatchTheRecordedOnes()
        {
            List<string> failures = [];

            foreach (string line in File.ReadLines(Path.Combine("Data", "symbology-vectors.tsv")))
            {
                string[] fields = line.Split('\t');
                string content = JsonSerializer.Deserialize<string>(fields[1]);
                bool[][] modules = Encode(fields[0], content);
                string size = modules.Length == 1 ? $"{modules[0].Length}" : $"{modules[0].Length}x{modules.Length}";
                string bits = string.Join('/', modules.Select(row => string.Concat(row.Select(o => o ? '1' : '0'))));
                string hash = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(bits)))[..16];

                if (size != fields[2] || hash != fields[3])
                {
                    failures.Add($"{fields[0]} {fields[1]}: {size}, expected {fields[2]}");
                }
            }

            Assert.IsEmpty(failures, string.Join('\n', failures));
        }

        [TestMethod]
        [DataRow(4, "HELLO MAXI")]
        [DataRow(4, "itRI6J4n2L&apGye6F}wf4#%Qx<>4T-DC>wQ!Y)XEb(")]
        [DataRow(5, "975598455198757356813")]
        [DataRow(6, "eNuCfCCATWpiqrlbnFygAGsPuFjkRdZvPidlVOFbesFOXazSJtkGWxwY")]
        public void MaxiCodeKeepsItsData(int mode, string content)
        {
            Assert.IsTrue(MaxiCodeDecoder.TryDecodeDetailed(CreateMaxiCode(MaxiCodeSymbology.EncodeExact(content, mode)), out MaxiCodeDecoded decoded));
            Assert.AreEqual((MaxiCodeMode)mode, decoded.Mode);
            Assert.AreEqual(content, decoded.Text);
        }

        [TestMethod]
        [DataRow(2, "001840152382802secondary Message", "152382802")]
        [DataRow(2, "00184015238secondary", "152380000", DisplayName = "Short ZIP code")]
        [DataRow(3, "002276AB12CDsecondary", "AB12CD")]
        public void MaxiCodeKeepsItsPrimaryMessage(int mode, string content, string postalCode)
        {
            Assert.IsTrue(MaxiCodeDecoder.TryDecodeDetailed(CreateMaxiCode(MaxiCodeSymbology.EncodeExact(content, mode)), out MaxiCodeDecoded decoded));
            Assert.AreEqual((MaxiCodeMode)mode, decoded.Mode);
            Assert.AreEqual(postalCode, decoded.PostalCode);
            Assert.AreEqual(int.Parse(content[..3]), decoded.ServiceClass);
            Assert.AreEqual(int.Parse(content[3..6]), decoded.CountryCode);
            StringAssert.EndsWith(decoded.Text, "secondary" + (content.EndsWith("Message") ? " Message" : ""));
        }

        [TestMethod]
        public void MaxiCodeThatIsTooLongIsCutOff()
        {
            string content = string.Concat(Enumerable.Range(0, 100).Select(o => $"Part{o};"));

            Assert.IsTrue(MaxiCodeDecoder.TryDecodeDetailed(CreateMaxiCode(MaxiCodeSymbology.Encode(content, 4)), out MaxiCodeDecoded decoded));
            Assert.IsNotEmpty(decoded.Text);
            StringAssert.StartsWith(content, decoded.Text);
            Assert.ThrowsExactly<ArgumentException>(() => MaxiCodeSymbology.EncodeExact(content, 4));
        }

        [TestMethod]
        [DataRow("HELLO AZTEC", 0)]
        [DataRow("lower CASE 123", 50)]
        [DataRow("HELLO", 102)]
        [DataRow("HELLO", 205)]
        [DataRow("こんにちは", 0)]
        public void AztecKeepsItsData(string content, int errorControl)
        {
            bool[][] modules = AztecSymbology.Encode(content, errorControl);

            Assert.IsTrue(AztecCode.TryDecode(CreateMatrix(modules), out string decoded));
            Assert.AreEqual(content, decoded);

            if (errorControl > 100)
            {
                int layers = errorControl % 100;
                int size = errorControl < 200 ? 11 + 4 * layers : 14 + 4 * layers + 1 + 2 * ((2 * layers + 6) / 15);
                Assert.HasCount(size, modules);
            }
        }

        private static bool[][] Encode(string name, string content)
        {
            return name switch
            {
                "EAN-13" => [EanUpcSymbology.EncodeEan13(content)],
                "EAN-8" => [EanUpcSymbology.EncodeEan8(content)],
                "UPC-A" => [EanUpcSymbology.EncodeUpcA(content)],
                "UPC-E" => [EanUpcSymbology.EncodeUpcE(content)],
                "UPC extension" => [UpcExtensionSymbology.Encode(content)],
                "Code 39" => [Code39Symbology.Encode(content)],
                "Code 93" => [Code93Symbology.Encode(content)],
                "Interleaved 2 of 5" => [Interleaved2of5Symbology.Encode(content)],
                "Industrial 2 of 5" => [SetWidths(Industrial2of5Symbology.Encode(content))],
                "MSI" => [MsiSymbology.Encode(content)],
                "Code 11, 1 check digit" => [Code11Symbology.Encode(content, Code11CheckDigitCount.One).Data],
                "Code 11, 2 check digits" => [Code11Symbology.Encode(content, Code11CheckDigitCount.Two).Data],
                "Codabar A B" => [CodabarSymbology.Encode(content, 'A', 'B').Data],
                "Code 128 N" => [EncodeCode128(content, Code128CodeSet.Code128B, "N")],
                "Code 128 A" => [EncodeCode128(content, Code128CodeSet.Code128, "A")],
                "Code 128 D" => [EncodeCode128(content, Code128CodeSet.Code128, "D")],
                "Code 128 U" => [EncodeCode128(content, Code128CodeSet.Code128, "U")],
                "QR L" => QrCodeSymbology.Encode(content, ErrorCorrectionLevel.HighDensity, 7),
                "QR M" or "QR GS1" => QrCodeSymbology.Encode(content, ErrorCorrectionLevel.Standard, 7),
                "QR Q" => QrCodeSymbology.Encode(content, ErrorCorrectionLevel.HighReliability, 7),
                "QR H" => QrCodeSymbology.Encode(content, ErrorCorrectionLevel.UltraHighReliability, 7),
                "PDF417" => Pdf417Symbology.Encode(content, null, null, -1, false),
                "PDF417 compact" => Pdf417Symbology.Encode(content, null, null, 2, true),
                "PDF417 3 columns" => Pdf417Symbology.Encode(content, 3, null, 0, false),
                "PDF417 20 rows" => Pdf417Symbology.Encode(content, null, 20, 1, false),
                _ => throw new InvalidOperationException($"Unknown symbology {name}")
            };
        }

        private static bool[] EncodeCode128(string content, Code128CodeSet codeSet, string mode)
        {
            return ZplCode128Symbology.Encode(content, codeSet, false, mode, false).Item1;
        }

        /// <summary>
        /// Two modules per narrow and five per wide element. The old encoder had other widths, only the kind counts.
        /// </summary>
        private static bool[] SetWidths(bool[] modules)
        {
            List<bool> result = [];

            for (int i = 0; i < modules.Length;)
            {
                int end = i;

                while (end < modules.Length && modules[end] == modules[i])
                {
                    end++;
                }

                result.AddRange(Enumerable.Repeat(modules[i], end - i > 1 ? 5 : 2));
                i = end;
            }

            return [.. result];
        }

        private static BitMatrix CreateMaxiCode(bool[] modules)
        {
            BitMatrix matrix = new(30, 33);
            int index = 0;

            for (int row = 0; row < 33; row++)
            {
                for (int column = 0; column < 30 - row % 2; column++)
                {
                    matrix[column, row] = modules[index++];
                }
            }

            return matrix;
        }

        private static BitMatrix CreateMatrix(bool[][] modules)
        {
            BitMatrix matrix = new(modules[0].Length, modules.Length);

            for (int row = 0; row < matrix.Height; row++)
            {
                for (int column = 0; column < matrix.Width; column++)
                {
                    matrix[column, row] = modules[row][column];
                }
            }

            return matrix;
        }
    }
}
