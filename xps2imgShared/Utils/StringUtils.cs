using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// ReSharper disable UnusedMember.Global

namespace Xps2Img.Shared.Utils;

public static partial class StringUtils
{
    public const char   SpaceChar   = '\x20';
    public const string SpaceString = "\x20";

    private const string UserNamePlaceholder = "%USERNAME%";

    [GeneratedRegex(@"(?<=[\\/]Users[\\/])[^\\/:*?""<>|\r\n]+(?=[\\/])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserProfileFolderRegex();

    extension(string srcString)
    {
        internal string TabsToSpaces(int tabSize)
        {
            // Spaces between \r and \n would make two line breaks.
            var strings = srcString.ReplaceLineEndings("\n").Split('\n');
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
    }

    extension(string? message)
    {
        public string AppendDot()
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return string.Empty;
            }

            message = message.TrimEnd();

            return ",.?!-:*&`~$\'\")]".Contains(message.Last()) ? message : message + ".";
        }
    }

    extension(string str)
    {
        internal string RemoveSpaces() =>
            str.Replace(SpaceString, string.Empty);

        public string HideUserName() =>
            str.HideUserName(Environment.UserName);

        public string HideUserName(string userName)
        {
            if (string.IsNullOrWhiteSpace(str))
            {
                return str;
            }

            // Match path segments only: user name might be a part of type or method name.
            if (!string.IsNullOrWhiteSpace(userName))
            {
                str = Regex.Replace(str, $@"(?<=[\\/]){Regex.Escape(userName)}(?!\w)", UserNamePlaceholder, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }

            // Profile folder might differ from user name: short 8.3 name, renamed account or build machine path.
            return UserProfileFolderRegex().Replace(str, UserNamePlaceholder);
        }

        public string ToUpperFirst()
        {
            if (string.IsNullOrWhiteSpace(str))
            {
                return str;
            }

            var charArray = str.ToCharArray();
            charArray[0] = char.ToUpper(charArray[0]);

            return new string(charArray);
        }
    }
}
