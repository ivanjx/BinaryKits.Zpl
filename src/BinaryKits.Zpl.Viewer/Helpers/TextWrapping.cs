using System;

namespace BinaryKits.Zpl.Viewer.Helpers
{
    /// <summary>
    /// Splits words that are wider than a block
    /// </summary>
    internal static class TextWrapping
    {
        /// <summary>
        /// End of the longest part of <paramref name="word"/> from <paramref name="start"/> on that fits, or
        /// <paramref name="start"/> if not even one character does. A longer part is never narrower, so the parts
        /// between the ends that are tried need no measuring.
        /// </summary>
        public static int FindEnd(string word, int start, float maxWidth, Func<string, float> measureText)
        {
            int fittingEnd = start;
            int tooLongEnd = word.Length + 1;
            int step = 1;

            while (fittingEnd < word.Length)
            {
                int end = Math.Min(fittingEnd + step, word.Length);
                if (IsInsideCharacter(word, end))
                {
                    end++;
                }

                if (measureText(word[start..end]) > maxWidth)
                {
                    tooLongEnd = end;
                    break;
                }

                fittingEnd = end;
                step *= 2;
            }

            while (tooLongEnd - fittingEnd > 1)
            {
                int end = (fittingEnd + tooLongEnd) / 2;
                if (IsInsideCharacter(word, end))
                {
                    end--;
                }

                if (end == fittingEnd)
                {
                    end = GetNextCharacter(word, end);
                    if (end == tooLongEnd)
                    {
                        break;
                    }
                }

                if (measureText(word[start..end]) > maxWidth)
                {
                    tooLongEnd = end;
                }
                else
                {
                    fittingEnd = end;
                }
            }

            return fittingEnd;
        }

        public static int GetNextCharacter(string word, int index)
        {
            return IsInsideCharacter(word, index + 1) ? index + 2 : index + 1;
        }

        public static int GetPreviousCharacter(string word, int index)
        {
            return IsInsideCharacter(word, index - 1) ? index - 2 : index - 1;
        }

        /// <summary>
        /// The index is between the two halves of a surrogate pair
        /// </summary>
        private static bool IsInsideCharacter(string word, int index)
        {
            return index > 0 && index < word.Length && char.IsSurrogatePair(word[index - 1], word[index]);
        }
    }
}
