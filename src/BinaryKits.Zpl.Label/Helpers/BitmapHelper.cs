using SkiaSharp;
using System;
using System.IO;

namespace BinaryKits.Zpl.Label.Helpers
{
    internal static class BitmapHelper
    {
        /// <summary>
        /// Decode an encoded image and scale it
        /// </summary>
        /// <param name="imageData"></param>
        /// <param name="scaleFactor">1 keeps the size of the image</param>
        /// <returns></returns>
        public static SKBitmap Decode(byte[] imageData, double scaleFactor = 1)
        {
            SKBitmap image = SKBitmap.Decode(imageData);
            if (image == null)
            {
                throw new InvalidDataException("Unable to decode image data.");
            }

            if (scaleFactor == 1)
            {
                return image;
            }

            using (image)
            {
                var scaleWidth = Math.Max(1, (int)Math.Round(image.Width * scaleFactor));
                var scaleHeight = Math.Max(1, (int)Math.Round(image.Height * scaleFactor));

                var resizedImage = new SKBitmap(scaleWidth, scaleHeight, image.ColorType, image.AlphaType);
                image.ScalePixels(resizedImage, new SKSamplingOptions(SKCubicResampler.Mitchell));
                return resizedImage;
            }
        }

        public static byte[] EncodePng(SKBitmap image)
        {
            using (SKImage skImage = SKImage.FromBitmap(image))
            using (SKData data = skImage.Encode(SKEncodedImageFormat.Png, 100))
            {
                return data.ToArray();
            }
        }
    }
}
