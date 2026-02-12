using System.Text.RegularExpressions;

namespace Zc.DotDocCN.Utils;

public static class StringExtensions
{
    public static bool ContainsChinese(this string text) =>
        Regex.IsMatch(text, @"[\u4e00-\u9fff]");

    public static string ToSimpleSignature(this string memberName)
    {
        if (string.IsNullOrEmpty(memberName)) return memberName;
        var parts = memberName.Split(':');
        if (parts.Length < 2) return memberName;
        var signature = parts[1];
        var lastDot = signature.LastIndexOf('.');
        if (lastDot > 0)
            return signature.Substring(lastDot + 1).Replace("(", "(").Replace(")", ")");
        return signature;
    }
}