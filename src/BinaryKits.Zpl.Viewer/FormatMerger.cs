using BinaryKits.Zpl.Label.Elements;
using BinaryKits.Zpl.Viewer.Models;

using System;
using System.Collections.Generic;
using System.IO;

namespace BinaryKits.Zpl.Viewer
{
    /// <summary>
    /// Helper class responsible of merging several LabelInfo based on format data (templating).
    /// </summary>
    public class FormatMerger : IFormatMerger
    {
        internal const int DefaultMaxElements = 100_000;

        private readonly int maxElements;

        public FormatMerger() : this(DefaultMaxElements) { }

        /// <param name="maxElements">
        /// Largest number of elements in all merged labels and formats together. A format can recall others, so a few
        /// commands could give any number of elements.
        /// </param>
        public FormatMerger(int maxElements)
        {
            this.maxElements = maxElements;
        }

        /// <inheritdoc />
        public List<LabelInfo> MergeFormats(List<LabelInfo> rawLabelInfos)
        {
            List<LabelInfo> mergedLabelInfos = [];
            // Format label infos indexed by download format name
            Dictionary<string, LabelInfo> templateFormats = [];
            int remainingElements = this.maxElements;

            foreach (LabelInfo rawLabelInfo in rawLabelInfos)
            {
                List<ZplElementBase> elements = this.GetMergedElements(rawLabelInfo, templateFormats, remainingElements);
                remainingElements -= elements.Count;

                LabelInfo labelInfo = new() { ZplElements = elements.ToArray() };

                if (rawLabelInfo.DownloadFormatName != null)
                {
                    templateFormats[rawLabelInfo.DownloadFormatName] = labelInfo;
                }
                else
                {
                    mergedLabelInfos.Add(labelInfo);
                }
            }

            return mergedLabelInfos;
        }

        private List<ZplElementBase> GetMergedElements(
            LabelInfo rawLabelInfo,
            Dictionary<string, LabelInfo> templateFormats,
            int remainingElements)
        {
            List<ZplElementBase> elements = [];
            Dictionary<int, ZplRecallFieldNumber> values = null;
            bool hasFieldNumbers = false;

            foreach (ZplElementBase zplElement in rawLabelInfo.ZplElements)
            {
                if (zplElement is ZplRecallFormat recallFormat)
                {
                    LabelInfo formatLabelInfo = GetFormatLabelInfo(recallFormat, templateFormats);
                    values ??= GetValues(rawLabelInfo);

                    foreach (ZplElementBase formatElement in GetMergedElements(values, formatLabelInfo))
                    {
                        AddElement(formatElement);
                    }
                }
                else if (zplElement is ZplRecallFieldNumber recallFieldNumber)
                {
                    for (int i = 0; hasFieldNumbers && i < elements.Count; i++)
                    {
                        if (elements[i] is ZplFieldNumber fieldNumber && fieldNumber.Number == recallFieldNumber.Number)
                        {
                            elements[i] = fieldNumber.CreateElement(recallFieldNumber.Text);
                        }
                    }
                }
                else
                {
                    AddElement(zplElement);
                    hasFieldNumbers |= zplElement is ZplFieldNumber;
                }
            }

            return elements;

            void AddElement(ZplElementBase element)
            {
                if (elements.Count >= remainingElements)
                {
                    throw new InvalidOperationException($"The labels have more than {this.maxElements} elements");
                }

                elements.Add(element);
            }
        }

        /// <summary>
        /// First value of every field number
        /// </summary>
        private static Dictionary<int, ZplRecallFieldNumber> GetValues(LabelInfo labelInfo)
        {
            Dictionary<int, ZplRecallFieldNumber> values = [];

            foreach (ZplElementBase element in labelInfo.ZplElements)
            {
                if (element is ZplRecallFieldNumber value)
                {
                    values.TryAdd(value.Number, value);
                }
            }

            return values;
        }

        private static LabelInfo GetFormatLabelInfo(
            ZplRecallFormat recallFormat,
            Dictionary<string, LabelInfo> templateFormats)
        {
            string formatName = Path.GetFileNameWithoutExtension(recallFormat.FormatName);
            if (!templateFormats.TryGetValue(formatName, out LabelInfo value))
            {
                throw new InvalidOperationException($"Could not find format {recallFormat.FormatName}");
            }

            return value;
        }

        /// <summary>
        /// Elements of a format filled with the values of a label
        /// </summary>
        /// <param name="values">Values by field number</param>
        /// <param name="formatLabelInfo">Label info providing format</param>
        private static IEnumerable<ZplElementBase> GetMergedElements(
            Dictionary<int, ZplRecallFieldNumber> values,
            LabelInfo formatLabelInfo)
        {
            foreach (ZplElementBase formatElement in formatLabelInfo.ZplElements)
            {
                if (formatElement is ZplFieldNumber fieldNumber)
                {
                    if (fieldNumber.FormatElement != null && values.TryGetValue(fieldNumber.Number, out ZplRecallFieldNumber value))
                    {
                        yield return fieldNumber.CreateElement(value.Text);
                    }
                }
                else
                {
                    yield return formatElement;
                }
            }
        }
    }
}
