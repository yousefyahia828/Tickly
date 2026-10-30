namespace Tickly.UnitTests.Extensions;

internal static class ShouldExtensions
{
    public static void ShouldContainThatItem<T>(this IEnumerable<T> actual, T expected, string? customMessage = null)
    {
        ArgumentNullException.ThrowIfNull(actual);
        ArgumentNullException.ThrowIfNull(expected);

        if (actual.Count() > 1)
        {
            throw new ShouldAssertException(
                new ExpectedActualShouldlyMessage(
                    expected,
                    actual,
                    "Collection contains more than one item." ?? customMessage).ToString());
        }

        if (!actual.Contains(expected))
            throw new ShouldAssertException(
                new ExpectedActualShouldlyMessage(
                    expected,
                    actual,
                    "Collection doesn't contain desired item" ?? customMessage).ToString());
    }
}
