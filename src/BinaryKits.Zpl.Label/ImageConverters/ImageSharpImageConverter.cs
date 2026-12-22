using BinaryKits.Zpl.Label.Helpers;
using SkiaSharp;
using System;
using System.Runtime.InteropServices;

namespace BinaryKits.Zpl.Label.ImageConverters
{
    public class ImageSharpImageConverter : IImageConverter
    {
        /// <summary>
        /// SKColors.Black, the same in every 32 bit color type
        /// </summary>
        private const uint BlackPixel = 0xFF000000;

        /// <summary>
        /// Convert image to bitonal image (grf)
        /// </summary>
        /// <param name="imageData"></param>
        /// <returns></returns>
        public ImageResult ConvertImage(byte[] imageData)
        {
            using (SKBitmap image = BitmapHelper.Decode(imageData))
            {
                return ConvertImage(image);
            }
        }

        /// <summary>
        /// Convert image to bitonal image (grf)
        /// </summary>
        /// <param name="image"></param>
        /// <returns></returns>
        internal static ImageResult ConvertImage(SKBitmap image)
        {
            if (image.ColorType != SKColorType.Bgra8888 && image.ColorType != SKColorType.Rgba8888)
            {
                using (SKBitmap convertedImage = image.Copy(SKColorType.Bgra8888))
                {
                    return ConvertImage(convertedImage);
                }
            }

            var width = image.Width;
            var bytesPerRow = (width + 7) / 8;
            var rawData = new byte[image.Height * bytesPerRow];

            ReadOnlySpan<byte> imagePixels = image.GetPixelSpan();
            var isPremultiplied = image.AlphaType == SKAlphaType.Premul;

            for (var y = 0; y < image.Height; y++)
            {
                ReadOnlySpan<uint> pixels = MemoryMarshal.Cast<byte, uint>(imagePixels.Slice(y * image.RowBytes, width * 4));
                Span<byte> row = rawData.AsSpan(y * bytesPerRow, bytesPerRow);

                for (var x = 0; x < pixels.Length; x++)
                {
                    if (IsBlack(pixels[x], isPremultiplied))
                    {
                        row[x >> 3] |= (byte)(0x80 >> (x & 7));
                    }
                }
            }

            return new ImageResult
            {
                RawData = rawData,
                BinaryByteCount = rawData.Length,
                BytesPerRow = bytesPerRow
            };
        }

        /// <summary>
        /// Whether the average of the color channels is below 128. All channels weigh the same, so their order does not matter.
        /// </summary>
        private static bool IsBlack(uint pixel, bool isPremultiplied)
        {
            var channel1 = pixel & 0xFF;
            var channel2 = (pixel >> 8) & 0xFF;
            var channel3 = (pixel >> 16) & 0xFF;
            var alpha = pixel >> 24;

            if (isPremultiplied && alpha != 0 && alpha != 255)
            {
                // 8.24 fixed point, rounds like SKBitmap.GetPixel
                var scale = ((255u << 24) + alpha / 2) / alpha;
                channel1 = Unpremultiply(channel1, scale);
                channel2 = Unpremultiply(channel2, scale);
                channel3 = Unpremultiply(channel3, scale);
            }

            return channel1 + channel2 + channel3 < 128 * 3;
        }

        private static uint Unpremultiply(uint channel, uint scale)
        {
            return (uint)(((ulong)channel * scale + (1 << 23)) >> 24);
        }

        /// <summary>
        /// Convert from bitonal image (grf) to png image
        /// </summary>
        /// <param name="imageData"></param>
        /// <param name="bytesPerRow"></param>
        /// <returns></returns>
        public byte[] ConvertImage(byte[] imageData, int bytesPerRow)
        {
            var imageHeight = imageData.Length / bytesPerRow;
            var imageWidth = bytesPerRow * 8;

            using (var image = new SKBitmap(imageWidth, imageHeight, SKColorType.Bgra8888, SKAlphaType.Premul))
            {
                image.Erase(SKColors.Transparent);

                // The rows of a new bitmap have no padding, so 8 pixels follow each other for every byte
                Span<uint> pixels = MemoryMarshal.Cast<byte, uint>(image.GetPixelSpan());

                for (var i = 0; i < imageHeight * bytesPerRow; i++)
                {
                    int bits = imageData[i];

                    for (var pixel = i * 8; bits != 0; pixel++)
                    {
                        if ((bits & 0x80) != 0)
                        {
                            pixels[pixel] = BlackPixel;
                        }

                        bits = (bits << 1) & 0xFF;
                    }
                }

                return BitmapHelper.EncodePng(image);
            }
        }
    }
}
