using TechOffice.Sample.Common;

namespace TechOffice.Sample.Tests;

public class ArabicTextTests
{
    [Theory]
    [InlineData("أسعار", "اسعار")]
    [InlineData("إجمالي", "اجمالي")]
    [InlineData("آلات", "الات")]
    [InlineData("الكمية", "الكميه")]
    [InlineData("مستوى", "مستوي")]
    [InlineData("الكميـــة", "الكميه")]            // tatweel
    [InlineData("الكَمِّيَّة", "الكميه")]           // diacritics
    [InlineData("  Unit   Price. ", "unit price")]
    [InlineData("سعر الوحدة (ريال)", "سعر الوحده ريال")]
    [InlineData("رقم ٢٢", "رقم 22")]
    public void Normalize_unifies_letter_forms_case_and_punctuation(string input, string expected)
        => Assert.Equal(expected, ArabicText.Normalize(input));

    [Fact]
    public void Key_drops_the_definite_article_so_both_spellings_match()
    {
        Assert.Equal(ArabicText.Key("كمية"), ArabicText.Key("الكمية"));
        Assert.Equal("وصف بند", ArabicText.Key("وصف البند"));
        Assert.Equal("ال", ArabicText.Key("ال"));      // too short to be an article
    }

    [Theory]
    [InlineData("١٢٣٤٥٦٧٨٩٠", "1234567890")]
    [InlineData("۱۲۳", "123")]
    [InlineData("٣٬١٥٠٫٥", "3,150.5")]
    public void ToWesternDigits_converts_arabic_indic_and_persian_digits(string input, string expected)
        => Assert.Equal(expected, ArabicText.ToWesternDigits(input));

    [Theory]
    [InlineData("980", 980)]
    [InlineData(" 980.5 ", 980.5)]
    [InlineData("١٬٢٥٠", 1250)]
    [InlineData("٢٤٠٠", 2400)]
    [InlineData("٣٬١٥٠٫٥", 3150.5)]
    [InlineData("1,250", 1250)]
    [InlineData("1,250,000.75", 1250000.75)]
    [InlineData("12,5", 12.5)]                       // decimal comma
    [InlineData("-3", -3)]
    public void ParseQuantity_reads_numbers_people_type(string input, double expected)
        => Assert.Equal((decimal)expected, ArabicText.ParseQuantity(input));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("حسب الطبيعة")]
    [InlineData("LS")]
    [InlineData("120 م2")]
    [InlineData("1.2.3")]
    public void ParseQuantity_returns_null_for_text_that_is_not_a_number(string input)
        => Assert.Null(ArabicText.ParseQuantity(input));
}
