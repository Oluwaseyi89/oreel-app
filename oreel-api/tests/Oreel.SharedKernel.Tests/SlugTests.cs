using Oreel.SharedKernel;

namespace Oreel.SharedKernel.Tests;

public class SlugTests
{
    [Theory]
    [InlineData("Bias-cut satin slip dress", "bias-cut-satin-slip-dress")]
    [InlineData("  Oud Rose  eau de parfum ", "oud-rose-eau-de-parfum")]
    [InlineData("Crème & Bouclé!", "creme-boucle")]
    [InlineData("Body wave HD lace wig 26\"", "body-wave-hd-lace-wig-26")]
    public void From_produces_url_safe_slugs(string input, string expected)
    {
        Assert.Equal(expected, Slug.From(input));
    }

    [Theory]
    [InlineData("oud-rose-parfum", true)]
    [InlineData("Oud-Rose", false)]
    [InlineData("oud--rose", false)]
    [InlineData("-oud", false)]
    [InlineData("", false)]
    public void IsValid_accepts_only_canonical_slugs(string slug, bool valid)
    {
        Assert.Equal(valid, Slug.IsValid(slug));
    }
}
