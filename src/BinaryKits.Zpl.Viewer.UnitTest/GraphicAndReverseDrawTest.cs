using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Label.Helpers;
using BinaryKits.Zpl.Viewer.ElementDrawers;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.Linq;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Downloaded and drawn graphics, ^FR/^LR and the backgrounds and outputs of the drawer.
    /// </summary>
    [TestClass]
    public sealed class GraphicAndReverseDrawTest
    {
        private const int BytesPerRow = 3;

        // 24×6 dots with an empty and a repeated row, which ACS compresses differently
        private static readonly byte[] graphic =
        [
            0x80, 0x00, 0x01,
            0xF0, 0xCA, 0x35,
            0xF0, 0xCA, 0x35,
            0x00, 0x00, 0x00,
            0xFF, 0xFF, 0xFF,
            0x12, 0x34, 0x56
        ];

        [TestMethod]
        [DataRow("HEX")]
        [DataRow("ACS")]
        [DataRow("B64")]
        [DataRow("Z64")]
        public void GraphicDrawsItsBits(string encoding)
        {
            string data = Encode(encoding);
            string size = $"{graphic.Length},{BytesPerRow}";

            AssertInk(GetGraphicInk(10, 20), Render($"^FO10,20^GFA,{graphic.Length},{size},{data}^FS"));
            AssertInk(GetGraphicInk(10, 44), Render($"^FT10,50^GFA,{graphic.Length},{size},{data}^FS"));

            string downloaded = $"~DGR:G.GRF,{size},{data}^XA^FO10,20^XGR:G.GRF,1,1^FS^XZ";
            AssertInk(GetGraphicInk(10, 20), Common.DecodeInk(Common.Render(downloaded)));
        }

        [TestMethod]
        [DataRow("shapes-box",
            "^FO10,10^GB100,60,5^FS^FO130,10^GB100,60,40^FS^FO250,10^GB100,60,8,B,3^FS^FO370,10^GB60,60,60,B,8^FS" +
            "^FO10,100^GB100,0,6^FS^FO130,100^GB0,60,6^FS^FT250,160^GB100,60,5^FS^FO370,100^GB60,60,60^FS^FO380,110^GB30,30,30,W^FS")]
        [DataRow("shapes-round",
            "^FO10,10^GC80,6^FS^FO110,10^GC80,40^FS^FO210,10^GE120,60,6^FS^FO350,10^GE120,60,60^FS" +
            "^FT10,200^GC80,6^FS^FT210,200^GE120,60,6^FS^FO350,110^GC90,90^FS^FO370,130^GC40,40,W^FS")]
        [DataRow("shapes-diagonal",
            "^FO10,10^GD100,60,5,B,R^FS^FO130,10^GD100,60,5,B,L^FS^FO250,10^GD30,120,12,B,R^FS^FT330,130^GD100,60,5,B,L^FS")]
        [DataRow("shapes-reverse",
            "^FO0,0^GB300,100,100^FS^FO10,60^FR^GB60,80,20^FS^FO90,60^FR^GC80,10^FS^FO190,60^FR^GE80,80,10^FS^FO280,60^FR^GD80,80,8^FS")]
        public void ShapesMatchGoldenImage(string name, string fields)
        {
            GoldenImage.AssertMatches(name, Common.Render($"^XA{fields}^XZ", width: 62, height: 30));
        }

        [TestMethod]
        [DataRow("^FO60,20{0}^GB80,60,60", DisplayName = "filled box")]
        [DataRow("^FO60,20{0}^GB80,60,4", DisplayName = "box")]
        [DataRow("^FO60,20{0}^GB80,60,30,B,4", DisplayName = "rounded box")]
        [DataRow("^FO60,20{0}^GC80,10", DisplayName = "circle")]
        [DataRow("^FO60,20{0}^GD80,60,8", DisplayName = "diagonal")]
        [DataRow("^FO60,20^A0N,60,50{0}^FDREVERSE", DisplayName = "outline text")]
        [DataRow("^FO60,20^A0R,60,50{0}^FDREV", DisplayName = "outline text R")]
        [DataRow("^FO60,20^A0I,60,50{0}^FDREVERSE", DisplayName = "outline text I")]
        [DataRow("^FO60,20^A0B,60,50{0}^FDREV", DisplayName = "outline text B")]
        [DataRow("^FT60,80^A0N,60,50{0}^FDREVERSE", DisplayName = "typeset text")]
        [DataRow("^FO60,20^AAN,36,20{0}^FDREVERSE", DisplayName = "bitmap text")]
        [DataRow("^FO80,20^AAR,36,20{0}^FDREVERSE", DisplayName = "bitmap text R")]
        [DataRow("^FO60,20^A0N,30,30{0}^FB120,3,0,C^FDREVERSE FIELD BLOCK", DisplayName = "field block")]
        [DataRow("^FO60,20^AAN,18,10{0}^FB120,3,0,J^FDREVERSE FIELD BLOCK", DisplayName = "bitmap field block")]
        [DataRow("^FO60,20^A0N,30,30{0}^TBN,120,90^FDREVERSE TEXT BLOCK", DisplayName = "text block")]
        [DataRow("^FO90,20^A0N,30,30{0}^FPV^FDABC", DisplayName = "vertical text")]
        [DataRow("^FO110,20^A0N,30,30{0}^FPR^FDABC", DisplayName = "reversed text")]
        [DataRow("^FO70,20^GSN,60,60{0}^FDA", DisplayName = "graphic symbol")]
        public void ReversedFieldInvertsTheDotsBelow(string field)
        {
            const string box = "^FO0,0^GB100,300,100^FS";

            string plain = string.Format(field, "") + "^FS";
            string reversed = string.Format(field, "^FR") + "^FS";

            AssertInverted(RenderAlpha(box), RenderAlpha(plain), RenderAlpha(box + reversed));
        }

        [TestMethod]
        [DataRow("^GB80,60,30")]
        [DataRow("^GC80,40")]
        [DataRow("^GE80,60,30")]
        public void WhiteShapeIsDrawnWhite(string shape)
        {
            using SKBitmap bitmap = Common.Decode(Common.Render($"^XA^FO0,0^GB100,300,100^FS^FO60,20{shape},W^FS^XZ"));

            Assert.AreEqual(SKColors.White, bitmap.GetPixel(90, 50), "on the black box");
            Assert.AreEqual(SKColors.White, bitmap.GetPixel(110, 50), "beside the black box");
            Assert.AreEqual(SKColors.Black, bitmap.GetPixel(50, 50), "black box");
        }

        [TestMethod]
        [DataRow("^GB80,60,4")]
        [DataRow("^GC80,10")]
        [DataRow("^GE80,60,10")]
        public void WhiteReversedShapeActsLikeABlackOne(string shape)
        {
            const string box = "^FO0,0^GB100,300,100^FS";

            using SKBitmap black = Common.Decode(Common.Render($"^XA{box}^FO60,20^FR{shape},B^FS^XZ"));
            using SKBitmap white = Common.Decode(Common.Render($"^XA{box}^FO60,20^FR{shape},W^FS^XZ"));
            ReadOnlySpan<SKColor> blackPixels = Common.GetPixels(black);
            ReadOnlySpan<SKColor> whitePixels = Common.GetPixels(white);

            for (int i = 0; i < blackPixels.Length; i++)
            {
                SKColor expected = blackPixels[i];
                SKColor actual = whitePixels[i];

                // The color inversion rounds the antialiased edges of ellipses
                if (expected.WithAlpha(0) != actual.WithAlpha(0) || Math.Abs(expected.Alpha - actual.Alpha) > 1)
                {
                    Assert.Fail($"{i % black.Width},{i / black.Width}: black gives {expected}, white {actual}");
                }
            }
        }

        [TestMethod]
        public void LabelReverseAppliesToEveryField()
        {
            string[] fields = ["^FO0,0^GB100,300,100^FS", "^FO60,20^GB80,60,60^FS", "^FO80,40^A0N,60,50^FDREV^FS"];

            CollectionAssert.AreEqual(
                RenderAlpha(string.Concat(fields.Select(o => "^FR" + o))),
                RenderAlpha("^LRY" + string.Concat(fields)));
            AssertInverted(RenderAlpha(fields[0]), RenderAlpha(fields[1]), RenderAlpha("^LRY" + fields[0] + fields[1]));
        }

        [TestMethod]
        [DataRow(false, 0xFFFFFFFF, DisplayName = "white")]
        [DataRow(true, 0xFFFFFFFF, DisplayName = "white with ^FR")]
        [DataRow(false, 0xFFFFE040, DisplayName = "yellow")]
        [DataRow(true, 0xFFFFE040, DisplayName = "yellow with ^FR")]
        public void OpaqueBackgroundIsBelowTheTransparentLabel(bool reverse, uint background)
        {
            string fields =
                "^FO0,0^GB100,300,100^FS^FO20,20^GB30,30,30,W^FS^FO60,20" + (reverse ? "^FR" : "") +
                "^GC90,20^FS^FO60,150^A0N,60,50" + (reverse ? "^FR" : "") + "^FDTEXT^FS";
            SKColor color = new(background);

            DrawerOptions options = Common.CreateFixedFontOptions();
            options.OpaqueBackground = true;
            options.BackgroundColor = color;

            using SKBitmap transparent = Common.Decode(Common.Render($"^XA{fields}^XZ", Common.CreateFixedFontOptions()));
            using SKBitmap opaque = Common.Decode(Common.Render($"^XA{fields}^XZ", options));
            ReadOnlySpan<SKColor> transparentPixels = Common.GetPixels(transparent);
            ReadOnlySpan<SKColor> opaquePixels = Common.GetPixels(opaque);

            for (int i = 0; i < opaquePixels.Length; i++)
            {
                SKColor top = transparentPixels[i];
                SKColor actual = opaquePixels[i];

                bool matches = actual.Alpha == 255 &&
                    Math.Abs(Blend(top.Red, color.Red, top.Alpha) - actual.Red) <= 2 &&
                    Math.Abs(Blend(top.Green, color.Green, top.Alpha) - actual.Green) <= 2 &&
                    Math.Abs(Blend(top.Blue, color.Blue, top.Alpha) - actual.Blue) <= 2;

                if (!matches)
                {
                    Assert.Fail($"{i % opaque.Width},{i / opaque.Width}: {top} on {color} is drawn as {actual}");
                }
            }

            static double Blend(byte top, byte bottom, byte alpha)
            {
                return (top * alpha + bottom * (255 - alpha)) / 255.0;
            }
        }

        [TestMethod]
        [DataRow("")]
        [DataRow("^FR")]
        public void DrawSurfaceDrawsTheSameLabel(string reverse)
        {
            string zpl = $"^XA^FO0,0^GB100,300,100^FS^FO60,20{reverse}^GC90,20^FS^FO60,150^A0N,60,50{reverse}^FDTEXT^FS^XZ";
            DrawerOptions options = Common.CreateFixedFontOptions();

            using PrinterStorage printerStorage = new();
            ZplElementBase[] elements = Common.Analyze(zpl, printerStorage);
            using SKSurface surface = SKSurface.Create(new SKImageInfo(800, 400));
            surface.Canvas.Clear(SKColors.Transparent);

            new ZplElementDrawer(printerStorage, options).DrawSurface(surface, elements, 100, 50, 8);

            using SKImage image = surface.Snapshot();
            using SKData png = image.Encode(SKEncodedImageFormat.Png, 100);
            CollectionAssert.AreEqual(
                GetAlpha(Common.Render(printerStorage, elements, options)),
                GetAlpha(png.ToArray()));
        }

        private static string Encode(string encoding)
        {
            string hex = Convert.ToHexString(graphic);

            return encoding switch
            {
                "ACS" => ZebraACSCompressionHelper.Compress(hex, BytesPerRow),
                "B64" => ZebraB64CompressionHelper.Compress(graphic),
                "Z64" => ZebraZ64CompressionHelper.Compress(graphic),
                _ => hex
            };
        }

        private static IEnumerable<(int X, int Y)> GetGraphicInk(int x, int y)
        {
            const int width = BytesPerRow * 8;

            return Enumerable.Range(0, graphic.Length * 8)
                .Where(i => (graphic[i / 8] >> (7 - i % 8) & 1) != 0)
                .Select(i => (x + i % width, y + i / width));
        }

        private static HashSet<(int X, int Y)> Render(string fields)
        {
            return Common.RenderInk($"^XA{fields}^XZ");
        }

        private static byte[] RenderAlpha(string fields)
        {
            return GetAlpha(Common.Render($"^XA{fields}^XZ", Common.CreateFixedFontOptions(), width: 50, height: 40));
        }

        private static byte[] GetAlpha(byte[] png)
        {
            using SKBitmap bitmap = Common.Decode(png);
            ReadOnlySpan<SKColor> pixels = Common.GetPixels(bitmap);
            byte[] alpha = new byte[pixels.Length];

            for (int i = 0; i < alpha.Length; i++)
            {
                alpha[i] = pixels[i].Alpha;
            }

            return alpha;
        }

        /// <summary>
        /// The field is unchanged on an empty background and transparent on a black one.
        /// </summary>
        private static void AssertInverted(byte[] background, byte[] field, byte[] actual)
        {
            Assert.IsTrue(background.Zip(field).Any(o => o.First == 255 && o.Second == 255), "field on the background");
            Assert.IsTrue(background.Zip(field).Any(o => o.First == 0 && o.Second == 255), "field beside the background");

            for (int i = 0; i < actual.Length; i++)
            {
                double expected = (background[i] * (255 - field[i]) + field[i] * (255 - background[i])) / 255.0;

                if (Math.Abs(expected - actual[i]) > 2)
                {
                    Assert.Fail($"{i % 400},{i / 400}: alpha {actual[i]}, expected {expected:0}");
                }
            }
        }

        private static void AssertInk(IEnumerable<(int X, int Y)> expected, HashSet<(int X, int Y)> actual)
        {
            CollectionAssert.AreEquivalent(expected.ToList(), actual.ToList());
        }
    }
}
