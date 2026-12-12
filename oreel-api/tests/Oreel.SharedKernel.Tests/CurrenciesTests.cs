using Oreel.SharedKernel;

namespace Oreel.SharedKernel.Tests;

public class CurrenciesTests
{
    [Theory]
    [InlineData("USD", true)]
    [InlineData("ngn", true)]
    [InlineData("EUR", true)]
    [InlineData("GBP", true)]
    [InlineData("JPY", false)]
    [InlineData("", false)]
    public void Supports_the_storefront_currencies(string code, bool supported)
    {
        Assert.Equal(supported, Currencies.IsSupported(code));
    }

    [Fact]
    public void Base_currency_is_usd()
    {
        Assert.Equal("USD", Currencies.Base);
    }
}
