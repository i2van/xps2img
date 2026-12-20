using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Xps2ImgUI.Controls.PropertyGridEx
{
    public partial class PropertyGridEx
    {
        private class HotKeyAssigner
        {
            private class CaseInsensitiveCharEqualityComparer : IEqualityComparer<char>
            {
                private readonly CultureInfo _cultureInfo;

                public CaseInsensitiveCharEqualityComparer(CultureInfo cultureInfo) =>
                    _cultureInfo = cultureInfo;

                public bool Equals(char x, char y) =>
                    char.ToUpper(x, _cultureInfo) == char.ToUpper(y, _cultureInfo);

                public int GetHashCode(char obj) =>
                    _cultureInfo.GetHashCode();
            }

            private readonly CaseInsensitiveCharEqualityComparer _caseInsensitiveCharEqualityComparer;

            private const string HotKeyChar = "&";

            public HotKeyAssigner()
                : this(CultureInfo.CurrentCulture)
            {
            }

            private HotKeyAssigner(CultureInfo cultureInfo) =>
                _caseInsensitiveCharEqualityComparer = new CaseInsensitiveCharEqualityComparer(cultureInfo);

            public IEnumerable<string> AssignHotKeysFor(IEnumerable<string> texts, params string[] exclude) =>
                AssignHotKeysFor(texts, GetHotKeysFor(exclude).ToArray());

            private IEnumerable<string> AssignHotKeysFor(IEnumerable<string> texts, params char[] exclude)
            {
                var excluded = new HashSet<char>(exclude ?? new char[0], _caseInsensitiveCharEqualityComparer);

                return texts.Select(t => TestHotKeyFor(t, excluded) ? t : SetHotKeyFor(t.Replace(HotKeyChar, string.Empty), excluded));
            }

            private static IEnumerable<char> GetHotKeysFor(IEnumerable<string> exclude)
            {
                var list = new List<char>();
                
                foreach (var text in exclude)
                {
                    TestHotKeyFor(text, list);
                }

                return list;
            }

            private static bool TryGetHotKey(string text, out char ch)
            {
                var index = text.IndexOf(HotKeyChar, StringComparison.Ordinal);
                if (index < 0 || index == text.Length - 1)
                {
                    ch = default;
                    return false;
                }

                ch = text[index + 1];

                return true;
            }

            private static bool TestHotKeyFor(string text, ICollection<char> excluded)
            {
                if (!TryGetHotKey(text, out var ch) || excluded.Contains(ch))
                {
                    return false;
                }

                excluded.Add(ch);

                return true;
            }

            private static string SetHotKeyFor(string text, ICollection<char> excluded)
            {
                for (var ci = 0; ci < text.Length; ci++)
                {
                    var ch = text[ci];

                    if (char.IsWhiteSpace(ch) || excluded.Contains(ch))
                    {
                        continue;
                    }

                    text = string.Concat(text.Substring(0, ci), HotKeyChar, text.Substring(ci));
                    excluded.Add(ch);

                    break;
                }

                return text;
            }
        }
    }
}
