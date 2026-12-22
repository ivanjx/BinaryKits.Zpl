using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.ElementDrawers;
using BinaryKits.Zpl.Viewer.Models;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Analyzes, draws and decodes labels in memory. The font managers are shared by all tests: do not change them.
    /// </summary>
    internal static class Common
    {
        private const string TriumvirateFileName = "Triumvirate-CondensedBold.ttf";

        private static readonly Lazy<byte[]> triumvirate = new(ReadTriumvirate);
        private static readonly Lazy<FontManager> triumvirateFontManager = new(CreateTriumvirateFontManager);

        /// <summary>
        /// Fonts of the host, for tests that do not depend on the glyph shapes
        /// </summary>
        public static FontManager SystemFontManager { get; } = new();

        /// <summary>
        /// Triumvirate for every font name: the same glyphs on every host
        /// </summary>
        public static FontManager TriumvirateFontManager => triumvirateFontManager.Value;

        /// <summary>
        /// Font file of the main repository (not part of this public fork)
        /// </summary>
        public static byte[] Triumvirate => triumvirate.Value;

        /// <summary>
        /// Load zpl strings from files in the Data/Zpl directory
        /// </summary>
        /// <param name="name">name of the file without the .zpl2 extension</param>
        public static string LoadZPL(string name)
        {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Data", "Zpl", name + ".zpl2"));
        }

        /// <summary>
        /// Options with fixed fonts: Triumvirate outlines and <see cref="TestBitmapFont"/> for the resident bitmap fonts
        /// </summary>
        public static DrawerOptions CreateFixedFontOptions(ZplTextRenderingMode textRenderingMode = ZplTextRenderingMode.BitmapStrict)
        {
            return new DrawerOptions(TriumvirateFontManager)
            {
                TextRenderingMode = textRenderingMode,
                BitmapFontProvider = TestBitmapFont.Provider,
                ReplaceDashWithEnDash = false
            };
        }

        /// <summary>
        /// Elements of the only label in the zpl; fails on analyzer errors
        /// </summary>
        public static ZplElementBase[] Analyze(string zpl, IPrinterStorage printerStorage)
        {
            AnalyzeInfo analyzeInfo = new ZplAnalyzer(printerStorage).Analyze(zpl);

            Assert.IsEmpty(analyzeInfo.Errors, string.Join(Environment.NewLine, analyzeInfo.Errors));
            Assert.HasCount(1, analyzeInfo.LabelInfos);

            return analyzeInfo.LabelInfos[0].ZplElements;
        }

        /// <summary>
        /// Draws the only label in the zpl
        /// </summary>
        /// <param name="zpl"></param>
        /// <param name="options">default: transparent PNG with the fonts of the host</param>
        /// <param name="width">label width in mm</param>
        /// <param name="height">label height in mm</param>
        /// <param name="dpmm"></param>
        /// <param name="printerStorage">default: an empty storage</param>
        /// <returns>encoded image</returns>
        public static byte[] Render(
            string zpl,
            DrawerOptions options = null,
            double width = 100,
            double height = 50,
            int dpmm = 8,
            IPrinterStorage printerStorage = null)
        {
            using PrinterStorage ownStorage = printerStorage == null ? new PrinterStorage() : null;
            printerStorage ??= ownStorage;

            ZplElementBase[] elements = Analyze(zpl, printerStorage);
            return Render(printerStorage, elements, options, width, height, dpmm);
        }

        public static byte[] Render(
            IPrinterStorage printerStorage,
            ZplElementBase[] elements,
            DrawerOptions options = null,
            double width = 100,
            double height = 50,
            int dpmm = 8)
        {
            ZplElementDrawer drawer = new(printerStorage, options ?? new DrawerOptions(SystemFontManager));
            return drawer.Draw(elements, width, height, dpmm);
        }

        /// <summary>
        /// Dots of the drawn label that are not transparent
        /// </summary>
        public static HashSet<(int X, int Y)> RenderInk(
            string zpl,
            DrawerOptions options = null,
            double width = 100,
            double height = 50,
            int dpmm = 8,
            IPrinterStorage printerStorage = null)
        {
            return DecodeInk(Render(zpl, options, width, height, dpmm, printerStorage));
        }

        /// <summary>
        /// Dots of the image that are not transparent
        /// </summary>
        public static HashSet<(int X, int Y)> DecodeInk(byte[] image)
        {
            using SKBitmap bitmap = Decode(image);
            ReadOnlySpan<SKColor> pixels = GetPixels(bitmap);
            HashSet<(int X, int Y)> ink = [];

            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].Alpha > 0)
                {
                    ink.Add((i % bitmap.Width, i / bitmap.Width));
                }
            }

            return ink;
        }

        /// <summary>
        /// Decodes an image for <see cref="GetPixels"/>
        /// </summary>
        public static SKBitmap Decode(byte[] image)
        {
            using SKCodec codec = SKCodec.Create(new SKMemoryStream(image));
            return SKBitmap.Decode(codec, new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
        }

        /// <summary>
        /// Pixels of a <see cref="Decode"/> result row by row, without a native call per pixel
        /// </summary>
        public static ReadOnlySpan<SKColor> GetPixels(SKBitmap bitmap)
        {
            // SKColor is a 0xAARRGGBB value: the BGRA byte order on little-endian hosts
            return MemoryMarshal.Cast<byte, SKColor>(bitmap.GetPixelSpan());
        }

        private static FontManager CreateTriumvirateFontManager()
        {
            SKTypeface typeface = SKTypeface.FromStream(new MemoryStream(Triumvirate));
            return new FontManager { FontLoader = _ => typeface };
        }

        private static byte[] ReadTriumvirate()
        {
            string relativePath = Path.Combine("zplimgapi", "Resources", "Static", "Fonts", TriumvirateFileName);

            for (DirectoryInfo directory = new(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                string path = Path.Combine(directory.FullName, relativePath);
                if (File.Exists(path))
                {
                    return File.ReadAllBytes(path);
                }
            }

            throw new FileNotFoundException($"{TriumvirateFileName} not found above the test directory; the tests need a checkout of the main repository.", relativePath);
        }
    }
}
