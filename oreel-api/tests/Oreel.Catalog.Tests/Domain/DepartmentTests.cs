using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Tests.Domain;

public class DepartmentTests
{
    [Fact]
    public void Department_labels_drive_option_names()
    {
        var hair = new Department("hair", "Hair", "HD lace wigs", "wig", "#3B2418",
            new OptionLabels("Colour", "Length", "Details & care"),
            new ReturnPolicy(14, "Returns within 14 days if unworn, lace uncut"), sortOrder: 2);

        Assert.Equal("Length", hair.Labels.Size);
        Assert.Equal(14, hair.Returns.WindowDays);
    }

    [Fact]
    public void Department_rejects_invalid_slug()
    {
        Assert.Throws<ArgumentException>(() => new Department("Hair Care", "Hair", "t", "wig", "#000000",
            new OptionLabels("Colour", "Length", "Details"), new ReturnPolicy(14, "n"), 1));
    }

    [Fact]
    public void Return_window_cannot_be_negative()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReturnPolicy(-1, "n"));
    }
}
