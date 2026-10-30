namespace Tickly.Api.Common.Extensions;

internal static class TextExtensions
{
    public static string Pluralize(int count, string unit) =>
        count == 1 ? $"{count} {unit}" : $"{count} {unit}s";

    public static string Pluralize(this string unit, int count) =>
        count == 1 ? $"{count} {unit}" : $"{count} {unit}s";
}