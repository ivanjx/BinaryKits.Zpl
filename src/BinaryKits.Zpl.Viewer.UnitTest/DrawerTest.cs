using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.ElementDrawers;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    [TestClass]
    public class DrawerTest
    {
        [TestMethod]
        public void FontAssignment()
        {
            string zplString = Common.LoadZPL("font-assign");
            SKTypeface triumvirate = Common.TriumvirateFontManager.FontLoader("0");
            SKTypeface symbols = Common.TriumvirateFontManager.TypefaceGS;
            List<string> requestedNames = [];

            byte[] Render(Func<string, SKTypeface> fontLoader)
            {
                FontManager fontManager = new() { FontLoader = fontLoader };
                return Common.Render(zplString, new DrawerOptions(fontManager));
            }

            byte[] same = Render(fontName =>
            {
                requestedNames.Add(fontName);
                return triumvirate;
            });

            CollectionAssert.AreEqual(new[] { "1", "0" }, requestedNames);
            Assert.IsNotEmpty(Common.DecodeInk(same));

            CollectionAssert.AreEqual(same, Render(_ => triumvirate));
            CollectionAssert.AreNotEqual(same, Render(fontName => fontName == "1" ? symbols : triumvirate), "typeface of ^A1");
            CollectionAssert.AreNotEqual(same, Render(fontName => fontName == "0" ? symbols : triumvirate), "typeface of ^A0");
        }

        [TestMethod]
        public void FormatHandling()
        {
            string zplString = Common.LoadZPL("merge");
            DrawerOptions options = Common.CreateFixedFontOptions();

            using PrinterStorage printerStorage = new();
            ZplElementBase[] elements = Common.Analyze(zplString, printerStorage);

            CollectionAssert.AreEquivalent(
                new[] { "C19755BA01:F9111", "3758292", "P/N :" },
                elements.OfType<ZplTextField>().Select(o => o.Text).ToArray());
            Assert.AreEqual("3758292", elements.OfType<ZplBarcode128>().Single().Content);

            // The recalled format draws like a label with the values in place of the field numbers
            string template = zplString[..(zplString.IndexOf("^XZ") + 3)];
            string merged = template
                .Replace("^DFETIQUE-1^FS", "")
                .Replace("^FN999", "^FDC19755BA01:F9111")
                .Replace("^FN997", "^FD3758292");

            HashSet<(int X, int Y)> expected = Common.RenderInk(merged, options);
            Assert.IsNotEmpty(expected);
            CollectionAssert.AreEquivalent(expected.ToList(), Common.DecodeInk(Common.Render(printerStorage, elements, options)).ToList());
        }

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void EncoderOptionsKeepThePixels(bool opaque)
        {
            const string zpl = "^XA^FO10,10^GB80,60,8^FS^FO20,90^A0N,40^FDTEXT^FS^FO40,40^FR^GC60,10^FS^XZ";

            byte[] Render(Action<DrawerOptions> configure)
            {
                DrawerOptions options = Common.CreateFixedFontOptions();
                options.OpaqueBackground = opaque;
                configure(options);

                return Common.Render(zpl, options, width: 30, height: 20);
            }

            byte[] expected = Render(_ => { });
            byte[] png = Render(options => options.PngEncoderOptions = new SKPngEncoderOptions(SKPngEncoderFilterFlags.Sub, 1));
            byte[] webp = Render(options =>
            {
                options.RenderFormat = SKEncodedImageFormat.Webp;
                options.WebpEncoderOptions = new SKWebpEncoderOptions(SKWebpEncoderCompression.Lossless, 0);
            });

            CollectionAssert.AreNotEqual(expected, png);

            AssertSamePixels(expected, SKEncodedImageFormat.Png, png);
            AssertSamePixels(expected, SKEncodedImageFormat.Webp, webp);
        }

        private static void AssertSamePixels(byte[] expected, SKEncodedImageFormat format, byte[] actual)
        {
            using SKCodec codec = SKCodec.Create(new SKMemoryStream(actual));
            using SKBitmap expectedBitmap = Common.Decode(expected);
            using SKBitmap actualBitmap = Common.Decode(actual);

            Assert.AreEqual(format, codec.EncodedFormat);
            CollectionAssert.AreEqual(expectedBitmap.Bytes, actualBitmap.Bytes);
        }

        /// <summary>
        /// White and black ^FR boxes with rounded corners, from https://github.com/BinaryKits/BinaryKits.Zpl/pull/64
        /// </summary>
        [TestMethod]
        public void InvertColor()
        {
            GoldenImage.AssertMatches("invert2", Common.Render(Common.LoadZPL("invert2"), width: 50));
        }
    }
}
