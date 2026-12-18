using TechOffice.Sample.Features.BoqImport;

namespace TechOffice.Sample.Tests;

public class HeaderDetectorTests
{
    [Theory]
    [InlineData("الكمية", BoqField.Quantity, 1.0)]
    [InlineData("كمية", BoqField.Quantity, 1.0)]
    [InlineData("الكميـــة المقدّرة", BoqField.Quantity, 0.8)]
    [InlineData("Q'ty", BoqField.Quantity, 1.0)]
    [InlineData("وصف البند", BoqField.Description, 1.0)]
    [InlineData("البيان", BoqField.Description, 1.0)]
    [InlineData("Description of Works", BoqField.Description, 1.0)]
    [InlineData("م", BoqField.ItemNo, 1.0)]
    [InlineData("رقم البند", BoqField.ItemNo, 1.0)]
    [InlineData("Item No.", BoqField.ItemNo, 1.0)]
    [InlineData("سعر الوحدة (ريال)", BoqField.UnitPrice, 0.8)]
    [InlineData("سعر الوحدة (ريال)", BoqField.Unit, 0.6)]
    [InlineData("إجمالى", BoqField.Total, 1.0)]
    [InlineData("مجموع م", BoqField.ItemNo, 0)]     // a lone «م» only counts when it is the whole header
    [InlineData("حفر في أي نوع من التربة", BoqField.Description, 0)]
    public void Score_matches_arabic_and_english_header_spellings(string header, BoqField field, double expected)
        => Assert.Equal(expected, HeaderDetector.Score(header, field));

    [Fact]
    public void Detects_arabic_headers_on_row_3_under_a_merged_title()
    {
        var m = HeaderDetector.Detect(Grid.Sample(SampleBoqFiles.Arabic))!;

        Assert.Equal(3, m.Row);
        Assert.Equal(new ColumnMapping(ItemNo: 1, Description: 2, Unit: 3, Quantity: 4, UnitPrice: 5, Total: 6), m.Mapping);
        Assert.InRange(m.Confidence, 0.9, 0.95);       // «الكميـــة المقدّرة» is a partial match
    }

    [Fact]
    public void Detects_english_headers_on_row_1_with_quantity_before_unit()
    {
        var m = HeaderDetector.Detect(Grid.Sample(SampleBoqFiles.English))!;

        Assert.Equal(1, m.Row);
        Assert.Equal(new ColumnMapping(ItemNo: 1, Description: 2, Unit: 4, Quantity: 3, UnitPrice: 5, Total: 6), m.Mapping);
        Assert.Equal(1.0, m.Confidence);
    }

    [Fact]
    public void Unit_price_header_does_not_steal_the_unit_column()
    {
        var sheet = Grid.Of(["سعر الوحدة", "البيان", "الوحدة", "الكمية"]);
        var m = HeaderDetector.Detect(sheet)!;

        Assert.Equal(1, m.Mapping.UnitPrice);
        Assert.Equal(3, m.Mapping.Unit);
    }

    [Fact]
    public void A_title_row_mentioning_quantities_is_not_taken_as_the_header()
    {
        var sheet = Grid.Of(
            ["جدول الكميات والأسعار"],
            ["", "", ""],
            ["البند", "البيان", "الكمية"],
            ["1", "حفر", "100"]);

        Assert.Equal(3, HeaderDetector.Detect(sheet)!.Row);
    }

    [Fact]
    public void Returns_null_when_no_row_looks_like_a_boq_header_and_falls_back_to_the_longest_text_column()
    {
        var sheet = Grid.Of(
            ["1", "توريد وتركيب مواسير صرف صحي قطر 110 مم", "م.ط"],
            ["2", "توريد وتركيب غرف تفتيش خرسانية", "عدد"]);

        Assert.Null(HeaderDetector.Detect(sheet));
        Assert.Equal(2, HeaderDetector.Fallback(sheet).Description);
    }
}
