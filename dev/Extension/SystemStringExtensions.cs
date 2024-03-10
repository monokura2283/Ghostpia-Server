using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;


namespace UhoLumin.Core.Shared.FluentExtension.CSharp
{
    /// <summary>
    ///     A set of extension methods for the <see cref="string" /> type.
    /// </summary>
    public static class SystemStringExtensions
    {
        private static readonly Regex guidRegex = new(@"[a-fA-F0-9]{8}(\-[a-fA-F0-9]{4}){3}\-[a-fA-F0-9]{12}");

        /// <summary>
        ///    Determines whether the specified string is null or empty.
        /// </summary>
        /// <param name="strVal">The string to check.</param>
        /// <returns>
        ///     <c>true</c> if the string is null or empty; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsNullOrEmpty(this string strVal)
        {
            return string.IsNullOrEmpty(strVal);
        }

        /// <summary>
        ///     Determines whether the specified string is not null and not empty.
        /// </summary>
        /// <param name="strVal">The string to check.</param>
        /// <returns>
        ///     <c>true</c> if the string is not null and not empty; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsNotNullAndEmpty(this string strVal)
        {
            return !string.IsNullOrEmpty(strVal);
        }

        /// <summary>
        ///     Determines whether the specified string is null or empty after being trimmed.
        /// </summary>
        /// <param name="strVal">The string to check.</param>
        /// <returns>
        ///     <c>true</c> if the string is null or empty after being trimmed; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsTrimNullOrEmpty(this string strVal)
        {
            return strVal == null || string.IsNullOrEmpty(strVal.Trim());
        }

        /// <summary>
        ///     Determines whether the specified string is not null and not empty after being trimmed.
        /// </summary>
        /// <param name="strVal">The string to check.</param>
        /// <returns>
        ///     <c>true</c> if the string is not null and not empty after being trimmed; otherwise, <c>false</c>.
        /// </returns>
        public static bool IsTrimNotNullAndEmpty(this string strVal)
        {
            return strVal != null && !string.IsNullOrEmpty(strVal.Trim());
        }

        /// <summary>
        ///     Returns the string with quotes around it.
        /// </summary>
        /// <param name="strVal">The string to add quotes to.</param>
        /// <returns>The string with quotes around it.</returns>
        public static string ToQuoted(this string strVal)
        {
            return $"\"{strVal}\"";
        }

        /// <summary>
        ///     Returns the end of the string of the specified length.
        /// </summary>
        /// <param name="strVal">The string to get the end of.</param>
        /// <param name="count">The number of characters to get from the end of the string.</param>
        /// <returns>The end of the string of the specified length.</returns>
        public static string EndString(this string strVal, int count)
        {
            return strVal.Substring(strVal.Length - count);
        }

        /// <summary>
        ///     Removes the specified number of characters from the end of the string.
        /// </summary>
        /// <param name="strVal">The string to remove characters from.</param>
        /// <param name="count">The number of characters to remove.</param>
        /// <returns>The string with the specified number of characters removed from the end.</returns>
        public static string RemoveFromEnd(this string strVal, int count)
        {
            return strVal.Remove(strVal.Length - count);
        }

        /// <summary>
        ///     Removes the specified pattern from the end of the string if it matches.
        /// </summary>
        /// <param name="strVal">The string to remove the pattern from.</param>
        /// <param name="patten">The pattern to remove from the end of the string.</param>
        /// <returns>The string with the pattern removed from the end, or the original string if the pattern did not match.</returns>
        public static string RemoveFromEnd(this string strVal, string patten)
        {
            if (strVal.EndString(patten.Length) == patten)
                return strVal.RemoveFromEnd(patten.Length);
            return strVal;
        }

        public static bool IsNullOrWhiteSpace(string s)
        {
            return s == null || s.Trim() == string.Empty;
        }

        public static string FallbackEmpty(string s, string fallback)
        {
            if (string.IsNullOrEmpty(s)) s = fallback;

            return s;
        }

        public static string FallbackWhitespace(string s, string fallback)
        {
            if (IsNullOrWhiteSpace(s)) s = fallback;

            return s;
        }

        public static void AppendLineFormat(this StringBuilder sb, string format, params object[] args)
        {
            sb.AppendFormat(format, args);
            sb.AppendLine();
        }

        public static string ToSeparatedString(this IEnumerable enumerable, string separator)
        {
            return string.Join(separator, enumerable.Cast<object>().Select(o => o?.ToString() ?? "(null)").ToArray());
        }

        public static string ToCommaSeparatedString(this IEnumerable enumerable)
        {
            return ToSeparatedString(enumerable, ", ");
        }

        public static string ToLineSeparatedString(this IEnumerable enumerable)
        {
            return ToSeparatedString(enumerable, Environment.NewLine);
        }

        public static bool ContainsInsensitive(this string haystack, string needle)
        {
            return haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static IEnumerable<int> AllIndexesOf(this string haystack, string needle)
        {
            if (string.IsNullOrEmpty(needle)) yield break;

            for (var index = 0;; index += needle.Length)
            {
                index = haystack.IndexOf(needle, index, StringComparison.OrdinalIgnoreCase);

                if (index == - 1) break;

                yield return index;
            }
        }

        public static string Filter(this string s, bool letters = true, bool numbers = true, bool whitespace = true,
            bool symbols = true, bool punctuation = true)
        {
            var sb = new StringBuilder();

            foreach (var c in s)
            {
                if ((!letters && char.IsLetter(c)) ||
                    (!numbers && char.IsNumber(c)) ||
                    (!whitespace && char.IsWhiteSpace(c)) ||
                    (!symbols && char.IsSymbol(c)) ||
                    (!punctuation && char.IsPunctuation(c)))
                    continue;

                sb.Append(c);
            }

            return sb.ToString();
        }

        public static string FilterReplace(this string s, char replacement, bool merge, bool letters = true,
            bool numbers = true, bool whitespace = true, bool symbols = true, bool punctuation = true)
        {
            var sb = new StringBuilder();

            var wasFiltered = false;

            foreach (var c in s)
                if ((!letters && char.IsLetter(c)) ||
                    (!numbers && char.IsNumber(c)) ||
                    (!whitespace && char.IsWhiteSpace(c)) ||
                    (!symbols && char.IsSymbol(c)) ||
                    (!punctuation && char.IsPunctuation(c)))
                {
                    if (!merge || !wasFiltered) sb.Append(replacement);

                    wasFiltered = true;
                }
                else
                {
                    sb.Append(c);

                    wasFiltered = false;
                }

            return sb.ToString();
        }

        public static bool IsWordDelimiter(char c)
        {
            return char.IsWhiteSpace(c) || char.IsSymbol(c) || char.IsPunctuation(c);
        }

        public static bool IsWordBeginning(char? previous, char current, char? next)
        {
            var isFirst = previous == null;
            var isLast = next == null;

            var isLetter = char.IsLetter(current);
            var wasLetter = previous != null && char.IsLetter(previous.Value);

            var isNumber = char.IsNumber(current);
            var wasNumber = previous != null && char.IsNumber(previous.Value);

            var isUpper = char.IsUpper(current);
            var wasUpper = previous != null && char.IsUpper(previous.Value);

            var isDelimiter = IsWordDelimiter(current);
            var wasDelimiter = previous != null && IsWordDelimiter(previous.Value);

            var willBeLower = next != null && char.IsLower(next.Value);

            return
                (!isDelimiter && isFirst) ||
                (!isDelimiter && wasDelimiter) ||
                (isLetter && wasLetter && isUpper && !wasUpper) || // camelCase => camel_Case
                (isLetter && wasLetter && isUpper && wasUpper && !isLast && willBeLower) || // => ABBRWord => ABBR_Word
                (isNumber && wasLetter) || // Vector3 => Vector_3
                (isLetter && wasNumber && isUpper && willBeLower); // Word1Word => Word_1_Word, Word1word => Word_1word
        }

        public static string RemoveConsecutiveCharacters(this string s, char c)
        {
            var sb = new StringBuilder();

            var previous = '\0';

            foreach (var current in s)
                if (current != c || current != previous)
                {
                    sb.Append(current);
                    previous = current;
                }

            return sb.ToString();
        }

        public static string Truncate(this string value, int maxLength, string suffix = "...")
        {
            return value.Length <= maxLength ? value : value.Substring(0, maxLength) + suffix;
        }

        public static string TrimEnd(this string source, string value)
        {
            if (!source.EndsWith(value)) return source;

            return source.Remove(source.LastIndexOf(value));
        }

        public static string TrimStart(this string source, string value)
        {
            if (!source.StartsWith(value)) return source;

            return source.Substring(value.Length);
        }

        public static string FirstCharacterToLower(this string s)
        {
            if (string.IsNullOrEmpty(s) || char.IsLower(s, 0)) return s;

            return char.ToLowerInvariant(s[0]) + s.Substring(1);
        }

        public static string FirstCharacterToUpper(this string s)
        {
            if (string.IsNullOrEmpty(s) || char.IsUpper(s, 0)) return s;

            return char.ToUpperInvariant(s[0]) + s.Substring(1);
        }

        public static string NullIfEmpty(this string s)
        {
            if (s == string.Empty)
                return null;
            return s;
        }

        public static string ToBinaryString(this int value)
        {
            return Convert.ToString(value, 2).PadLeft(8, '0');
        }

        public static string ToBinaryString(this long value)
        {
            return Convert.ToString(value, 2).PadLeft(16, '0');
        }

        public static string ToBinaryString(this Enum value)
        {
            return Convert.ToString(Convert.ToInt64(value), 2).PadLeft(16, '0');
        }

        public static int CountIndices(this string s, char c)
        {
            var count = 0;

            foreach (var _c in s)
                if (c == _c)
                    count++;

            return count;
        }

        public static bool IsGuid(string value)
        {
            return guidRegex.IsMatch(value);
        }

        public static string PathEllipsis(string s, int maxLength)
        {
            var ellipsis = "...";

            if (s.Length < maxLength) return s;

            var fileName = Path.GetFileName(s);
            var directory = Path.GetDirectoryName(s);

            var maxDirectoryLength = maxLength - fileName.Length - ellipsis.Length;

            if (maxDirectoryLength > 0)
                return directory.Substring(0, maxDirectoryLength) + ellipsis + Path.DirectorySeparatorChar + fileName;
            return ellipsis + Path.DirectorySeparatorChar + fileName;
        }

        public static string ToHexString(this byte[] bytes)
        {
            return BitConverter.ToString(bytes).Replace("-", "");
        }


        /// <summary>
        ///     Returns true if this string is null, empty, or contains only whitespace.
        /// </summary>
        /// <param name="str">The string to check.</param>
        /// <returns><c>true</c> if this string is null, empty, or contains only whitespace; otherwise, <c>false</c>.</returns>
        public static bool IsNullOrWhitespace(this string str)
        {
            if (!string.IsNullOrEmpty(str))
                for (var index = 0; index < str.Length; ++index)
                    if (!char.IsWhiteSpace(str[index]))
                        return false;
            return true;
        }
        
        
        /// <summary>
        /// "Camel case string" => "CamelCaseString" 
        /// </summary>
        public static string ToCamelCase(this string message) {
            message = message.Replace("-", " ").Replace("_", " ");
            message = CultureInfo.InvariantCulture.TextInfo.ToTitleCase(message);
            message = message.Replace(" ", "");
            return message;
        }

        /// <summary>
        /// "CamelCaseString" => "Camel Case String"
        /// </summary>
        public static string SplitCamelCase(this string camelCaseString)
        {
            if (string.IsNullOrEmpty(camelCaseString)) return camelCaseString;

            string camelCase = Regex.Replace(Regex.Replace(camelCaseString, @"(\P{Ll})(\P{Ll}\p{Ll})", "$1 $2"), @"(\p{Ll})(\P{Ll})", "$1 $2");
            string firstLetter = camelCase.Substring(0, 1).ToUpper();

            if (camelCaseString.Length > 1)
            {
                string rest = camelCase.Substring(1);

                return firstLetter + rest;
            }

            return firstLetter;
        }

        
        public static string ExtractLastParenthesesContent(this string input)
        {
            Match match = Regex.Match(input, @"\(([^)]*)\)$");

            if (match.Success)
            {
                Group group = match.Groups[1];
                return group.Value;
            }

            return string.Empty; 
        }

        #region tag stylished

        /// <summary>
        /// Surround string with "color" tag
        /// </summary>
        public static string Colored(this string message, string colorCode) => $"<color={colorCode}>{message}</color>";

        /// <summary>
        /// Surround string with "size" tag
        /// </summary>
        public static string Sized(this string message, int size) => $"<size={size}>{message}</size>";
		
        /// <summary>
        /// Surround string with "u" tag
        /// </summary>
        public static string Underlined(this string message) => $"<u>{message}</u>";

        /// <summary>
        /// Surround string with "b" tag
        /// </summary>
        public static string Bold(this string message) => $"<b>{message}</b>";

        /// <summary>
        /// Surround string with "i" tag
        /// </summary>
        public static string Italics(this string message) => $"<i>{message}</i>";

        #endregion
        
     
    }
}