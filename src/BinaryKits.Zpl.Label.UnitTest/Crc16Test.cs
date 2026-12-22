using BinaryKits.Zpl.Label.Helpers;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using System.Text;

namespace BinaryKits.Zpl.Label.UnitTest
{
    /// <summary>
    /// CRC-16/XMODEM (polynomial 0x1021, initial value 0) of the Z64 and B64 data.
    /// </summary>
    [TestClass]
    public sealed class Crc16Test
    {
        [TestMethod]
        [DataRow("", 0x0000)]
        [DataRow("A", 0x58E5)]
        [DataRow("123456789", 0x31C3, DisplayName = "CRC catalogue check value")]
        public void ComputeMatchesKnownValues(string text, int expected)
        {
            Assert.AreEqual((ushort)expected, Crc16.Compute(Encoding.ASCII.GetBytes(text)));
        }

        [TestMethod]
        public void ComputeHexIsFourLowerCaseDigits()
        {
            Assert.AreEqual("58e5", Crc16.ComputeHex("A"u8.ToArray()));
            Assert.AreEqual("0000", Crc16.ComputeHex([0x00]));
        }
    }
}
