namespace Tickly.Api.Common.Extensions;

public static class EnumExtensions
{
    public static TEnum FromIndexOrDefault<TEnum>(this int index, TEnum defaultValue)
        where TEnum : struct, Enum
    {
        var values = EnumValues<TEnum>.All;
        return (uint)index < (uint)values.Length ? values[index] : defaultValue;
    }

    private static class EnumValues<TEnum> where TEnum : struct, Enum
    {
        public static readonly TEnum[] All = Enum.GetValues<TEnum>();
    }
}