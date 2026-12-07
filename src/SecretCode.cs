using System;
using System.Text;

internal enum SecretCodeAction
{
    Unknown=0,
    Plain=1,
    CowboyHat=2,
    SantaHat=3
}

internal static class SecretCode
{
    // Hedgehog (U+1F994), Cowboy Hat Face (U+1F920), Santa Claus (U+1F385)
    internal const string PlainCanonical="\uD83E\uDD94";
    internal const string CowboyHatCanonical="\uD83E\uDD94\uD83E\uDD20";
    internal const string SantaHatCanonical="\uD83E\uDD94\uD83C\uDF85";

    internal static string Normalize(string input)
    {
        if(String.IsNullOrEmpty(input))return String.Empty;
        StringBuilder sb=new StringBuilder(input.Length);
        for(int i=0;i<input.Length;i++)
        {
            char c=input[i];
            if(Char.IsWhiteSpace(c)||c=='+'||c=='\uFE0F'||c=='\uFE0E'||c=='\u200D')continue;
            // Skip Emoji Fitzpatrick skin-tone modifiers (U+1F3FB..U+1F3FF = \uD83C \uDFFB..\uDFFF)
            if(c=='\uD83C'&&i+1<input.Length&&input[i+1]>='\uDFFB'&&input[i+1]<='\uDFFF')
            {
                i++;
                continue;
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    internal static SecretCodeAction Parse(string input)
    {
        string norm=Normalize(input);
        if(String.Equals(norm,PlainCanonical,StringComparison.Ordinal))return SecretCodeAction.Plain;
        if(String.Equals(norm,CowboyHatCanonical,StringComparison.Ordinal))return SecretCodeAction.CowboyHat;
        if(String.Equals(norm,SantaHatCanonical,StringComparison.Ordinal))return SecretCodeAction.SantaHat;
        return SecretCodeAction.Unknown;
    }

    internal static bool IsCowboyHatCode(string input)
    {
        return Parse(input)==SecretCodeAction.CowboyHat;
    }

    internal static bool IsKnownCode(string input)
    {
        return Parse(input)!=SecretCodeAction.Unknown;
    }
}
