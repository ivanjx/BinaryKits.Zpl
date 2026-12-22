using Microsoft.VisualStudio.TestTools.UnitTesting;

using SkiaSharp;

using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace BinaryKits.Zpl.Viewer.UnitTest
{
    /// <summary>
    /// Compares drawn labels with the reference images in Data/Png (see README.md).
    /// </summary>
    internal static class GoldenImage
    {
        private const string UpdateVariable = "BINARYKITS_UPDATE_GOLDEN_IMAGES";

        /// <summary>
        /// Fails when a pixel of the image differs from Data/Png/<paramref name="name"/>.png; the drawn image is then
        /// saved in the temp directory.
        /// </summary>
        public static void AssertMatches(string name, byte[] actualPng, [CallerFilePath] string testFilePath = "")
        {
            string fileName = name + ".png";

            if (Environment.GetEnvironmentVariable(UpdateVariable) == "1")
            {
                string sourceDirectory = Path.Combine(Path.GetDirectoryName(testFilePath), "Data", "Png");
                Directory.CreateDirectory(sourceDirectory);
                File.WriteAllBytes(Path.Combine(sourceDirectory, fileName), actualPng);
                Assert.Inconclusive($"{fileName} updated");
            }

            string goldenPath = Path.Combine(AppContext.BaseDirectory, "Data", "Png", fileName);
            Assert.IsTrue(File.Exists(goldenPath), $"{fileName} is missing; set {UpdateVariable}=1 to create it.");

            using SKBitmap expected = Common.Decode(File.ReadAllBytes(goldenPath));
            using SKBitmap actual = Common.Decode(actualPng);

            Assert.AreEqual(expected.Info.Size, actual.Info.Size, fileName);

            ReadOnlySpan<SKColor> expectedPixels = Common.GetPixels(expected);
            ReadOnlySpan<SKColor> actualPixels = Common.GetPixels(actual);
            int first = expectedPixels.CommonPrefixLength(actualPixels);

            if (first == expectedPixels.Length)
            {
                return;
            }

            int count = 0;
            for (int i = first; i < expectedPixels.Length; i++)
            {
                if (expectedPixels[i] != actualPixels[i])
                {
                    count++;
                }
            }

            string actualPath = Path.Combine(Path.GetTempPath(), "BinaryKits.Zpl.Viewer.UnitTest", fileName);
            Directory.CreateDirectory(Path.GetDirectoryName(actualPath));
            File.WriteAllBytes(actualPath, actualPng);

            Assert.Fail(
                $"{count} pixels differ from {fileName}, the first at {first % expected.Width},{first / expected.Width}: " +
                $"expected {expectedPixels[first]}, actual {actualPixels[first]}. Drawn image: {actualPath}");
        }
    }
}
