using Oreel.Orders.Domain;

namespace Oreel.Orders.Tests.Domain;

public class ShippingAddressTests
{
    [Fact]
    public void Valid_address_passes()
    {
        Assert.True(OrderFactory.Lagos.Validate().IsSuccess);
    }

    [Theory]
    [InlineData("", "+234", "line", "City", "NG")]
    [InlineData("Ada", "", "line", "City", "NG")]
    [InlineData("Ada", "+234", "", "City", "NG")]
    [InlineData("Ada", "+234", "line", "", "NG")]
    [InlineData("Ada", "+234", "line", "City", "Nigeria")]
    [InlineData("Ada", "+234", "line", "City", "ng")]
    public void Missing_or_malformed_fields_fail(string name, string phone, string line1, string city, string country)
    {
        var address = new ShippingAddress(name, phone, line1, null, city, null, null, country);

        Assert.Equal("orders.address.invalid", address.Validate().Error.Code);
    }
}
