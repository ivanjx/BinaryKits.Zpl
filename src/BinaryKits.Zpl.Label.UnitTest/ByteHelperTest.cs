using BinaryKits.Zpl.Label.Helpers;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System;

namespace BinaryKits.Zpl.Label.UnitTest
{
    [TestClass]
    public sealed class ByteHelperTest
    {
        [TestMethod]
        [DataRow("00FFA5", DisplayName = "upper case")]
        [DataRow("00ffa5", DisplayName = "lower case")]
        [DataRow("00\r\nFF\nA5\r\n", DisplayName = "line breaks")]
        [DataRow("0\r\n0F\nFA\r5", DisplayName = "line breaks inside a byte")]
        public void HexToBytesReadsHex(string hex)
        {
            CollectionAssert.AreEqual(new byte[] { 0x00, 0xFF, 0xA5 }, ByteHelper.HexToBytes(hex));
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("\r\n")]
        public void HexToBytesOfNoDigitsIsEmpty(string hex)
        {
            Assert.IsEmpty(ByteHelper.HexToBytes(hex));
        }

        [TestMethod]
        [DataRow("ABC", DisplayName = "odd digit count")]
        [DataRow("0G", DisplayName = "not a hex digit")]
        [DataRow("00 FF", DisplayName = "space")]
        public void HexToBytesRejectsInvalidHex(string hex)
        {
            Assert.ThrowsExactly<FormatException>(() => ByteHelper.HexToBytes(hex));
        }

        [TestMethod]
        public void BytesToHexIsUpperCase()
        {
            Assert.AreEqual("00FFA5", ByteHelper.BytesToHex([0x00, 0xFF, 0xA5]));
            Assert.AreEqual("", ByteHelper.BytesToHex([]));
        }
    }
}
