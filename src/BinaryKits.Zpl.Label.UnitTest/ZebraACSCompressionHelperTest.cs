using BinaryKits.Zpl.Label.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Text;

namespace BinaryKits.Zpl.Label.UnitTest
{
    [TestClass]
    public class ZebraACSCompressionHelperTest
    {
        [TestMethod]
        //[DataRow(1, "G")]
        [DataRow(2, "H")]
        [DataRow(3, "I")]
        [DataRow(4, "J")]
        [DataRow(5, "K")]
        [DataRow(6, "L")]
        [DataRow(7, "M")]
        [DataRow(8, "N")]
        [DataRow(9, "O")]
        [DataRow(10, "P")]
        [DataRow(11, "Q")]
        [DataRow(12, "R")]
        [DataRow(13, "S")]
        [DataRow(14, "T")]
        [DataRow(15, "U")]
        [DataRow(16, "V")]
        [DataRow(17, "W")]
        [DataRow(18, "X")]
        [DataRow(19, "Y")]
        [DataRow(20, "g")]
        [DataRow(40, "h")]
        [DataRow(60, "i")]
        [DataRow(80, "j")]
        [DataRow(100, "k")]
        [DataRow(120, "l")]
        [DataRow(140, "m")]
        [DataRow(160, "n")]
        [DataRow(180, "o")]
        [DataRow(200, "p")]
        [DataRow(220, "q")]
        [DataRow(240, "r")]
        [DataRow(260, "s")]
        [DataRow(280, "t")]
        [DataRow(300, "u")]
        [DataRow(320, "v")]
        [DataRow(340, "w")]
        [DataRow(360, "x")]
        [DataRow(380, "y")]
        [DataRow(400, "z")]
        public void GetZebraCharCount_Simple_Successful(int charRepeatCount, string compressed)
        {
            var zebraCharCount = ZebraACSCompressionHelper.GetZebraCharCount(charRepeatCount);
            Assert.AreEqual(compressed, zebraCharCount);
        }

        [TestMethod]
        [DataRow(21, "gG")]
        [DataRow(22, "gH")]
        [DataRow(23, "gI")]
        [DataRow(24, "gJ")]
        [DataRow(25, "gK")]
        [DataRow(30, "gP")]
        [DataRow(35, "gU")]
        [DataRow(36, "gV")]
        [DataRow(37, "gW")]
        [DataRow(38, "gX")]
        [DataRow(39, "gY")]
        [DataRow(50, "hP")]
        [DataRow(401, "zG")]
        [DataRow(419, "zY")]
        [DataRow(420, "zg")]
        [DataRow(642, "zrH")]
        [DataRow(800, "zz")]
        [DataRow(842, "zzhH")]
        public void GetZebraCharCount_Complex_Successful(int charRepeatCount, string compressed)
        {
            var zebraCharCount = ZebraACSCompressionHelper.GetZebraCharCount(charRepeatCount);
            Assert.AreEqual(compressed, zebraCharCount);
        }

        [TestMethod]
        public void Compress_ValidData1_Successful()
        {
            var compressed = ZebraACSCompressionHelper.Compress("FFFF\nF00F\nFFFF\n", 2);
            Assert.AreEqual("JFFH0FJF", compressed);
            //^XA
            //~DGR:SAMPLE.GRF,00006,02,JFGFH0GFJF
            //^FO20,20
            //^XGR:SAMPLE.GRF,1,1^FS
            //^XZ
        }

        [TestMethod]
        public void Compress_ValidData2_Successful()
        {
            var compressed = ZebraACSCompressionHelper.Compress("FFFFF00FFFFF", 2);
            Assert.AreEqual("JFFH0FJF", compressed);
            //^XA
            //~DGR:SAMPLE.GRF,00006,02,JFGFH0GFJF
            //^FO20,20
            //^XGR:SAMPLE.GRF,1,1^FS
            //^XZ
        }

        [TestMethod]
        public void Compress_ValidData3_Successful()
        {
            var compressed = ZebraACSCompressionHelper.Compress("FFFFFFFFFFFFFFFFFFFF\n8000FFFF0000FFFF0001\n8000FFFF0000FFFF0001\n8000FFFF0000FFFF0001\nFFFF0000FFFF0000FFFF\nFFFF0000FFFF0000FFFF\nFFFF0000FFFF0000FFFF\nFFFFFFFFFFFFFFFFFFFF\n", 10);
            Assert.AreEqual("gF8I0JFJ0JFI0!::JFJ0JFJ0JF::gF", compressed);
            //^XA
            //~DGR:SAMPLE.GRF,00080,010,gFG8I0JFJ0JFI0!::JFJ0JFJ0JF::gF
            //^FO20,20
            //^XGR:SAMPLE.GRF,1,1 ^ FS
            //^XZ
        }

        [TestMethod]
        public void CompressUncompress_Flow_Successful()
        {
            var originalData = "FFFFFFFFFFFFFFFFFFFF\n8000FFFF0000FFFF0001\n8000FFFF0000FFFF0001\n8000FFFF0000FFFF0001\nFFFF0000FFFF0000FFFF\nFFFF0000FFFF0000FFFF\nFFFF0000FFFF0000FFFF\nFFFFFFFFFFFFFFFFFFFF\n";

            var compressed = ZebraACSCompressionHelper.Compress(originalData, 10);
            var uncompressed = ZebraACSCompressionHelper.Uncompress(compressed, 10);
            Assert.AreEqual(originalData, uncompressed);
        }

        [TestMethod]
        public void Uncompress_ValidData1_Successful()
        {
            var compressedData = "gO0E\n";

            var uncompressed = ZebraACSCompressionHelper.Uncompress(compressedData, 10);
            Assert.AreEqual("00000000000000000000000000000E\n", uncompressed);
        }

        [TestMethod]
        public void Uncompress_ValidData2_Successful()
        {
            var compressedData = "gO0GE\n";

            var uncompressed = ZebraACSCompressionHelper.Uncompress(compressedData, 10);
            Assert.AreEqual("00000000000000000000000000000E\n", uncompressed);
        }

        [TestMethod]
        [DataRow(",", "0000\n", DisplayName = "empty line of zeros")]
        [DataRow("!", "1111\n", DisplayName = "empty line of ones")]
        [DataRow("F,", "F000\n", DisplayName = "zeros to the end")]
        [DataRow("F8!", "F811\n", DisplayName = "ones to the end")]
        [DataRow("F,::", "F000\nF000\nF000\n", DisplayName = "repeated lines")]
        [DataRow("F,:JA:", "F000\nF000\nAAAA\nAAAA\n", DisplayName = "repeat of the latest line")]
        [DataRow("AB12:", "AB12\nAB12\n", DisplayName = "repeat of a line without counts")]
        [DataRow("HaHb", "aabb\n", DisplayName = "lower case digits")]
        public void Uncompress_FillsAndRepeats_Successful(string compressed, string expected)
        {
            Assert.AreEqual(expected, ZebraACSCompressionHelper.Uncompress(compressed, 2));
        }

        [TestMethod]
        [DataRow(":", 2, DisplayName = "no line to repeat")]
        [DataRow("AB:", 2, DisplayName = "incomplete line to repeat")]
        [DataRow("KA,", 2, DisplayName = "line longer than the row")]
        [DataRow(",", 1000000000, DisplayName = "row longer than a string")]
        public void Uncompress_InvalidData_Throws(string compressed, int bytesPerRow)
        {
            Assert.Throws<Exception>(() => ZebraACSCompressionHelper.Uncompress(compressed, bytesPerRow));
            Assert.Throws<Exception>(() => ZebraACSCompressionHelper.UncompressToBytes(compressed, bytesPerRow));
        }

        [TestMethod]
        public void Uncompress_CountsAddUp_Successful()
        {
            var uncompressed = ZebraACSCompressionHelper.Uncompress("zzhHFgY0GA", 451);

            Assert.AreEqual(new string('F', 842) + new string('0', 39) + "A", uncompressed);
        }

        [TestMethod]
        public void CompressUncompress_LargeGraphic_Successful()
        {
            const int bytesPerRow = 300;
            var graphic = new StringBuilder();

            for (var row = 0; row < 200; row++)
            {
                graphic.Append(CreateRow(row, bytesPerRow * 2));
                graphic.Append('\n');
            }

            var compressed = ZebraACSCompressionHelper.Compress(graphic.ToString(), bytesPerRow);

            Assert.IsLessThan(graphic.Length / 10, compressed.Length);
            Assert.Contains(":::", compressed);
            Assert.AreEqual(graphic.ToString(), ZebraACSCompressionHelper.Uncompress(compressed, bytesPerRow));

            var bytes = graphic.ToString().ToBytesFromHex();
            Assert.AreEqual(compressed, ZebraACSCompressionHelper.Compress(bytes, bytesPerRow));
            CollectionAssert.AreEqual(bytes, ZebraACSCompressionHelper.UncompressToBytes(compressed, bytesPerRow));
        }

        /// <summary>
        /// Blocks of 25 equal rows: blank, solid, all ones, one long run between two dots, and mixed runs.
        /// </summary>
        private static string CreateRow(int row, int length)
        {
            return (row / 25 % 5) switch
            {
                0 => new string('0', length),
                1 => new string('F', length),
                2 => new string('1', length),
                3 => "8" + new string('0', length - 2) + "1",
                _ => new string('A', 21) + "B" + new string('C', 419) + new string('0', length - 441)
            };
        }
    }
}
