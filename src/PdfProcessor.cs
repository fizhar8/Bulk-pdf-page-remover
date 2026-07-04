using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PdfPageRemover
{
    public static class PdfProcessor
    {
        /// <summary>
        /// Parses a page selection string (e.g. "1, 3-5, last") into a list of 0-based page indices.
        /// </summary>
        public static List<int> ParsePages(string input, int totalPages)
        {
            var targetIndices = new HashSet<int>();
            
            if (string.IsNullOrWhiteSpace(input))
                throw new ArgumentException("Page input cannot be empty.");

            // Split by comma
            string[] parts = input.Split(',');
            foreach (string partRaw in parts)
            {
                string part = partRaw.Trim();
                if (string.IsNullOrEmpty(part)) continue;

                // Check for single value "last" or "end"
                if (part.Equals("last", StringComparison.OrdinalIgnoreCase) || 
                    part.Equals("end", StringComparison.OrdinalIgnoreCase))
                {
                    targetIndices.Add(totalPages - 1);
                    continue;
                }

                // Check for range (e.g. "3-5" or "3-last" or "last-3" or "3 - 5")
                if (part.Contains("-"))
                {
                    string[] rangeParts = part.Split('-');
                    if (rangeParts.Length != 2)
                        throw new FormatException(string.Format("Invalid range format: '{0}'", part));

                    string startStr = rangeParts[0].Trim();
                    string endStr = rangeParts[1].Trim();

                    int start = ParsePageNumber(startStr, totalPages);
                    int end = ParsePageNumber(endStr, totalPages);

                    int min = Math.Min(start, end);
                    int max = Math.Max(start, end);

                    for (int i = min; i <= max; i++)
                    {
                        if (i >= 1 && i <= totalPages)
                        {
                            targetIndices.Add(i - 1); // convert to 0-based index
                        }
                        else
                        {
                            throw new IndexOutOfRangeException(string.Format("Page number {0} is out of bounds (1-{1}).", i, totalPages));
                        }
                    }
                }
                else
                {
                    // Single page number
                    int page = ParsePageNumber(part, totalPages);
                    if (page >= 1 && page <= totalPages)
                    {
                        targetIndices.Add(page - 1); // convert to 0-based index
                    }
                    else
                    {
                        throw new IndexOutOfRangeException(string.Format("Page number {0} is out of bounds (1-{1}).", page, totalPages));
                    }
                }
            }

            // Sort descending to allow safe removal from end of document
            var sortedList = targetIndices.ToList();
            sortedList.Sort((a, b) => b.CompareTo(a));
            return sortedList;
        }

        private static int ParsePageNumber(string text, int totalPages)
        {
            if (text.Equals("last", StringComparison.OrdinalIgnoreCase) || 
                text.Equals("end", StringComparison.OrdinalIgnoreCase))
            {
                return totalPages;
            }

            int result;
            if (int.TryParse(text, out result))
            {
                return result;
            }

            throw new FormatException(string.Format("Invalid page number or token: '{0}'", text));
        }

        /// <summary>
        /// Removes the specified pages from a PDF file and overwrites the file in place.
        /// </summary>
        /// <param name="filePath">Absolute path to the PDF file.</param>
        /// <param name="pagesString">The raw page numbers selection string.</param>
        /// <param name="logCallback">Optional logging callback for progress reporting.</param>
        /// <returns>A string with details of the operation.</returns>
        public static string RemovePages(string filePath, string pagesString, Action<string> logCallback = null)
        {
            if (!File.Exists(filePath))
                throw new FileNotFoundException("The specified file does not exist.", filePath);

            if (logCallback != null)
            {
                logCallback("Opening file: " + Path.GetFileName(filePath));
            }

            // Read the file bytes to avoid holding a file lock
            byte[] fileBytes = File.ReadAllBytes(filePath);
            
            using (var memoryStream = new MemoryStream(fileBytes))
            {
                using (PdfDocument document = PdfReader.Open(memoryStream, PdfDocumentOpenMode.Modify))
                {
                    int originalPageCount = document.Pages.Count;
                    if (logCallback != null)
                    {
                        logCallback("Document has " + originalPageCount + " pages.");
                    }

                    if (originalPageCount == 0)
                        throw new InvalidOperationException("The PDF document has 0 pages and cannot be processed.");

                    // Parse indices to remove
                    List<int> indicesToRemove = ParsePages(pagesString, originalPageCount);

                    if (indicesToRemove.Count == 0)
                        throw new ArgumentException("No valid pages were specified for removal.");

                    if (indicesToRemove.Count >= originalPageCount)
                        throw new InvalidOperationException(string.Format("Cannot remove all pages. A PDF must have at least 1 page remaining. (Requested to remove {0} of {1} pages).", indicesToRemove.Count, originalPageCount));

                    if (logCallback != null)
                    {
                        logCallback("Removing " + indicesToRemove.Count + " pages...");
                    }

                    foreach (int index in indicesToRemove)
                    {
                        // Log 1-based page number being removed
                        if (logCallback != null)
                        {
                            logCallback("Removing page " + (index + 1) + "...");
                        }
                        document.Pages.RemoveAt(index);
                    }

                    int newPageCount = document.Pages.Count;
                    if (logCallback != null)
                    {
                        logCallback("Saving modifications (new page count: " + newPageCount + ")...");
                    }

                    using (var outStream = new MemoryStream())
                    {
                        document.Save(outStream);
                        byte[] outBytes = outStream.ToArray();
                        
                        // Overwrite original file
                        File.WriteAllBytes(filePath, outBytes);
                    }

                    // For string formatting, convert 0-based indices back to 1-based page numbers
                    var pageNums = indicesToRemove.Select(i => i + 1).OrderBy(x => x).Select(x => x.ToString()).ToArray();
                    string removedPagesText = string.Join(", ", pageNums);

                    string summary = string.Format("Successfully processed {0}: Removed {1} pages ({2}). Pages remaining: {3}.", 
                        Path.GetFileName(filePath), 
                        indicesToRemove.Count, 
                        removedPagesText, 
                        newPageCount);

                    if (logCallback != null)
                    {
                        logCallback(summary);
                    }
                    return summary;
                }
            }
        }
    }
}
