using TechOffice.Sample.Features.BoqImport;
using static TechOffice.Sample.Features.BoqImport.BoqRowParser;

namespace TechOffice.Sample.Tests;

public class BoqRowParserTests
{
    private static readonly ColumnMapping Map = new(ItemNo: 1, Description: 2, Unit: 3, Quantity: 4, UnitPrice: null, Total: null);

    private static PreviewRowDto Single(params string[] cells)
    {
        var sheet = Grid.Of(Grid.Row(1, "م", "البيان", "الوحدة", "الكمية"), Grid.Row(2, cells));
        return Assert.Single(Parse(sheet, 1, Map).Rows);
    }

    private static string[] Codes(PreviewRowDto r) => r.Flags.Select(f => f.Code).ToArray();

    [Fact]
    public void A_complete_row_is_a_valid_item_with_its_quantity_parsed()
    {
        var r = Single("1", "حفر في أي نوع من التربة", "م3", "١٬٢٥٠");
        Assert.Equal(RowStatus.Valid, r.Status);
        Assert.Equal(1250m, r.Quantity);
        Assert.Empty(r.Flags);
    }

    [Fact]
    public void Missing_quantity_is_flagged() =>
        Assert.Equal([Flags.MissingQty], Codes(Single("3", "إحلال تربة", "م3", "")));

    [Fact]
    public void Text_quantity_is_flagged_as_non_numeric()
    {
        var r = Single("6", "خرسانة مسلحة للأسقف", "م3", "حسب الطبيعة");
        Assert.Equal(RowStatus.Warning, r.Status);
        Assert.Equal([Flags.NonNumericQty], Codes(r));
        Assert.Null(r.Quantity);
        Assert.Contains("حسب الطبيعة", r.Flags[0].Message);
    }

    [Fact]
    public void Zero_quantity_and_missing_unit_are_both_flagged() =>
        Assert.Equal([Flags.ZeroQty, Flags.MissingUnit], Codes(Single("4", "سخان مياه", "", "0")));

    [Fact]
    public void Repeated_item_number_is_flagged_on_the_second_row_only()
    {
        var sheet = Grid.Of(
            Grid.Row(1, "م", "البيان", "الوحدة", "الكمية"),
            Grid.Row(2, "5", "خرسانة للقواعد", "م3", "10"),
            Grid.Row(3, "٥", "خرسانة للأعمدة", "م3", "20"));

        var rows = Parse(sheet, 1, Map).Rows;
        Assert.Empty(rows[0].Flags);
        Assert.Equal([Flags.DuplicateNo], Codes(rows[1]));
        Assert.Contains("الصف 2", rows[1].Flags[0].Message);
    }

    [Fact]
    public void Merged_rows_and_rows_without_quantity_or_unit_are_sections()
    {
        var sheet = Grid.Of(
            Grid.Row(1, "م", "البيان", "الوحدة", "الكمية"),
            Grid.Merged(2, "أولًا: الأعمال الترابية"),
            Grid.Row(3, "", "أعمال الخرسانة", "", ""),
            Grid.Row(4, "1", "حفر", "م3", "5"));

        var rows = Parse(sheet, 1, Map).Rows;
        Assert.Equal(RowStatus.Section, rows[0].Status);
        Assert.Equal("أولًا: الأعمال الترابية", rows[0].Description);   // title found even outside the description column
        Assert.Null(rows[0].ItemNo);
        Assert.Equal(RowStatus.Section, rows[1].Status);
        Assert.Equal(RowStatus.Valid, rows[2].Status);
    }

    [Theory]
    [InlineData("الإجمالي")]
    [InlineData("إجمالي أعمال الخرسانة")]
    [InlineData("Sub Total")]
    [InlineData("المجموع المنقول")]
    public void Total_rows_are_skipped(string text)
    {
        var r = Single("", text, "", "1500");
        Assert.Equal(RowStatus.Skipped, r.Status);
        Assert.Equal([Flags.TotalRow], Codes(r));
    }

    [Fact]
    public void Row_with_quantity_but_no_description_is_skipped_and_blank_rows_are_ignored()
    {
        var sheet = Grid.Of(
            Grid.Row(1, "م", "البيان", "الوحدة", "الكمية"),
            Grid.Row(2, "", "", "م2", "40"),
            Grid.Row(3, "7", "", "", ""));

        var r = Assert.Single(Parse(sheet, 1, Map).Rows);
        Assert.Equal([Flags.NoDescription], Codes(r));
    }

    [Fact]
    public void Arabic_sample_counts()
    {
        var res = Parse(Grid.Sample(SampleBoqFiles.Arabic), 3, new ColumnMapping(1, 2, 3, 4, 5, 6));
        Assert.Equal(new RowCounters(Valid: 6, Warnings: 4, Sections: 3, Skipped: 1), res.Counters);
        Assert.Equal(3150.5m, res.Rows.Single(r => r.ItemNo == "9").Quantity);
    }

    [Fact]
    public void English_sample_counts()
    {
        var res = Parse(Grid.Sample(SampleBoqFiles.English), 1, new ColumnMapping(1, 2, 4, 3, 5, 6));
        Assert.Equal(new RowCounters(Valid: 5, Warnings: 3, Sections: 2, Skipped: 1), res.Counters);
        Assert.Equal(1250m, res.Rows.Single(r => r.ItemNo == "22.01").Quantity);
    }
}
