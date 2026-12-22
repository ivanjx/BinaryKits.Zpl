using BinaryKits.Zpl.Label.Helpers;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace BinaryKits.Zpl.Label.UnitTest
{
    [TestClass]
    public class ZebraZ64CompressionHelperTest
    {
        [TestMethod]
        public void CompressUncompress_Flow_Successful()
        {
            var originalData = "FFFFFFFFFFFFFFFFFFFF8000FFFF0000FFFF00018000FFFF0000FFFF00018000FFFF0000FFFF0001FFFF0000FFFF0000FFFFFFFF0000FFFF0000FFFFFFFF0000FFFF0000FFFFFFFFFFFFFFFFFFFFFFFF";

            string compressed = ZebraZ64CompressionHelper.Compress(originalData);
            string uncompressed = ZebraZ64CompressionHelper.Uncompress(compressed).ToHexFromBytes();
            Assert.AreEqual(originalData, uncompressed);
        }
        [TestMethod]
        public void Uncompress_VerifyCrc_AcceptsMatchingCrcInAnyCase()
        {
            var compressed = ZebraZ64CompressionHelper.Compress(new byte[] { 0xFF, 0x81, 0x00 });
            var crcIndex = compressed.LastIndexOf(':') + 1;
            var upperCaseCrc = compressed.Substring(0, crcIndex) + compressed.Substring(crcIndex).ToUpperInvariant();

            CollectionAssert.AreEqual(new byte[] { 0xFF, 0x81, 0x00 }, ZebraZ64CompressionHelper.Uncompress(compressed, true));
            CollectionAssert.AreEqual(new byte[] { 0xFF, 0x81, 0x00 }, ZebraZ64CompressionHelper.Uncompress(upperCaseCrc, true));
        }
        [TestMethod]
        public void Uncompress_VerifyCrc_RejectsWrongCrc()
        {
            var compressed = ZebraZ64CompressionHelper.Compress(new byte[] { 0xFF, 0x81, 0x00 });
            var crc = compressed.Substring(compressed.LastIndexOf(':') + 1);
            var data = compressed.Substring(0, compressed.Length - crc.Length);
            var wrongCrc = ((Convert.ToUInt16(crc, 16) + 1) & 0xFFFF).ToString("x4");

            Assert.ThrowsExactly<FormatException>(() => ZebraZ64CompressionHelper.Uncompress(data + wrongCrc, true));
            Assert.ThrowsExactly<FormatException>(() => ZebraZ64CompressionHelper.Uncompress(data + "0" + crc, true), "more than 4 digits");
            CollectionAssert.AreEqual(new byte[] { 0xFF, 0x81, 0x00 }, ZebraZ64CompressionHelper.Uncompress(data + wrongCrc));
        }
        [TestMethod]
        public void Compress_ValidData1_Successful()
        {
            var compressed = ZebraZ64CompressionHelper.Compress("FFFFFFFFFFFFFFFFFFFF8000FFFF0000FFFF00018000FFFF0000FFFF00018000FFFF0000FFFF0001FFFF0000FFFF0000FFFFFFFF0000FFFF0000FFFFFFFF0000FFFF0000FFFFFFFFFFFFFFFFFFFFFFFF");
            Assert.AreEqual(":Z64:eNr7/x8GGhj+/2cAYUZsLCjNAFKJjQUDAOLDM1I=:8f39", compressed);
            //^XA
            //~DGR:SAMPLE.GRF,00006,02,JFGFH0GFJF
            //^FO20,20
            //^XGR:SAMPLE.GRF,1,1^FS
            //^XZ
        }
        [TestMethod]
        [DataRow("{0}", DisplayName = "data only")]
        [DataRow("x :Z64: {0} y", DisplayName = "text around the data")]
        [DataRow("{0}:x", DisplayName = "colon after the CRC")]
        public void Uncompress_FindsTheData(string format)
        {
            var compressed = string.Format(format, ZebraZ64CompressionHelper.Compress(new byte[] { 0xFF, 0x81, 0x00 }));

            CollectionAssert.AreEqual(new byte[] { 0xFF, 0x81, 0x00 }, ZebraZ64CompressionHelper.Uncompress(compressed, true));
        }
        [TestMethod]
        [DataRow("", DisplayName = "empty")]
        [DataRow("FF8100", DisplayName = "hex")]
        [DataRow(":B64:/4EA:1234", DisplayName = "B64")]
        [DataRow(":Z64::1234", DisplayName = "no data")]
        [DataRow(":Z64:/4EA", DisplayName = "no CRC")]
        [DataRow(":Z64:/4EA:", DisplayName = "empty CRC")]
        [DataRow(":Z64:/4EA:x", DisplayName = "CRC without hex digits")]
        [DataRow(":Z64:/4 EA:1234", DisplayName = "space in the data")]
        public void Uncompress_RejectsOtherFormats(string data)
        {
            Assert.IsFalse(ZebraZ64CompressionHelper.TryUncompress(data, false, out var bytes));
            Assert.IsNull(bytes);
            Assert.ThrowsExactly<FormatException>(() => ZebraZ64CompressionHelper.Uncompress(data));
        }
        [TestMethod]
        [DataRow(":Z64:/4E:1234", DisplayName = "wrong length")]
        [DataRow(":Z64:/4E!:1234", DisplayName = "wrong character")]
        [DataRow(":Z64:=:1234", DisplayName = "only padding")]
        [DataRow(":Z64:/4=A:1234", DisplayName = "padding inside")]
        public void Uncompress_InvalidBase64_Throws(string data)
        {
            Assert.ThrowsExactly<FormatException>(() => ZebraZ64CompressionHelper.Uncompress(data));
        }
    }
}
