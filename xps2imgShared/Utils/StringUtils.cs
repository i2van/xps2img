using System.Linq;
using System.Text;

// ReSharper disable UnusedMember.Global

namespace Xps2Img.Shared.Utils
{
    public static class StringUtils
    {
        public const char   SpaceChar   = '\x20';
        public const string SpaceString = "\x20";

        public static string TabsToSpaces(this string srcString, int tabSize)
        {
            var strings = srcString.Split('\n');
            var stringBuilder = new StringBuilder(srcString.Length + strings.Length * 8);

            foreach (var parts in strings.Select(str => str.Split('\t')))
            {
                foreach (var part in parts)
                {
                    stringBuilder.Append(part.PadRight(tabSize * (part.Length / tabSize + 1)));
                }
                stringBuilder.Append("\n");
            }

            return stringBuilder.ToString();
        }

        public static string AppendDot(this string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }

            message = message.TrimEnd();

            return ",.?!-:*&`~$\'\")]".Contains(message.Last()) ? message : message + ".";
        }

        public static string RemoveSpaces(this string str) =>
            str.Replace(SpaceString, string.Empty);

        public static string ToUpperFirst(this string str)
        {
            if (string.IsNullOrEmpty(str))
            {
                return str;
            }

            var charArray = str.ToCharArray();
            charArray[0] = char.ToUpper(charArray[0]);

            return new string(charArray);
        }
    }
}
