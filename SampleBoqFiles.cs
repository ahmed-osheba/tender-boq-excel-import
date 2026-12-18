using ClosedXML.Excel;

namespace TechOffice.Sample.Features.BoqImport;

/// <summary>
/// Two small, fictional BOQ workbooks with deliberately different layouts, used by the «جرّب ملفًا جاهزًا» button,
/// the tests, and to (re)generate the files in /samples.
/// </summary>
public static class SampleBoqFiles
{
    public const string Arabic = "arabic";
    public const string English = "english";

    public static readonly IReadOnlyDictionary<string, string> FileNames = new Dictionary<string, string>
    {
        [Arabic] = "boq-arabic-title-row3.xlsx",
        [English] = "boq-english-header-row1.xlsx",
    };

    public static byte[]? Build(string key) => key switch
    {
        Arabic => Save(BuildArabic),
        English => Save(BuildEnglish),
        _ => null,
    };

    private static byte[] Save(Action<XLWorkbook> fill)
    {
        using var wb = new XLWorkbook();
        fill(wb);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>Arabic headers on row 3 under a merged title; Arabic-Indic digits, a quantity typed as text, sections as merged rows.</summary>
    private static void BuildArabic(XLWorkbook wb)
    {
        var cover = wb.AddWorksheet("الغلاف");
        cover.RightToLeft = true;
        cover.Cell("A1").Value = "كراسة الشروط — جدول الكميات";
        cover.Cell("A3").Value = "يُسعَّر كل بند شاملًا التوريد والتركيب وجميع ما يلزم حسب المواصفات.";

        var ws = wb.AddWorksheet("جدول الكميات");
        ws.RightToLeft = true;
        ws.Range("A1:F1").Merge().Value = "جدول كميات مشروع إنشاء مبنى خدمات إداري — مدينة الواحة";
        ws.Cell("A2").Value = "المنافسة رقم 2026/014";
        string[] headers = ["م", "وصف البند", "الوحدة", "الكميـــة المقدّرة", "سعر الوحدة (ريال)", "الإجمالي (ريال)"];
        for (var i = 0; i < headers.Length; i++) ws.Cell(3, i + 1).Value = headers[i];

        var r = 4;
        void Section(string title) { ws.Range(r, 1, r, 6).Merge().Value = title; ws.Row(r).Style.Font.Bold = true; r++; }
        void Item(string no, string desc, string unit, XLCellValue qty)
        {
            ws.Cell(r, 1).Value = no; ws.Cell(r, 2).Value = desc; ws.Cell(r, 3).Value = unit; ws.Cell(r, 4).Value = qty; r++;
        }

        Section("أولًا: الأعمال الترابية");
        Item("1", "حفر في أي نوع من التربة لزوم القواعد والميدات حتى المنسوب المطلوب", "م3", "١٬٢٥٠");
        Item("2", "ردم بالتربة النظيفة على طبقات مع الرش والدك حتى الكثافة المطلوبة", "م3", 980.5);
        Item("3", "إحلال تربة بمواد مختارة أسفل البلاطات", "م3", Blank.Value);
        Section("ثانيًا: أعمال الخرسانة");
        Item("4", "خرسانة عادية للنظافة أسفل القواعد بسماكة 10 سم", "م3", 85);
        Item("5", "خرسانة مسلحة للقواعد والميدات", "م3", "1,420");
        Item("5", "خرسانة مسلحة للأعمدة والرقاب", "م3", 310);
        Item("6", "خرسانة مسلحة للأسقف والكمرات", "م3", "حسب الطبيعة");
        Section("ثالثًا: أعمال المباني");
        Item("7", "مباني بلوك أسمنتي مفرغ سماكة 20 سم", "م2", "٢٤٠٠");
        Item("8", "مباني بلوك عازل للحرارة للواجهات الخارجية", "", 860);
        Item("9", "لياسة داخلية على طبقتين مع الزوايا والتشطيب", "م2", "٣٬١٥٠٫٥");
        ws.Cell(r, 2).Value = "الإجمالي"; ws.Row(r).Style.Font.Bold = true;

        ws.Column(2).Width = 60;
    }

    /// <summary>English headers on row 1, a different column order (quantity before unit), plus a summary sheet.</summary>
    private static void BuildEnglish(XLWorkbook wb)
    {
        var ws = wb.AddWorksheet("BOQ");
        string[] headers = ["Item No.", "Description of Works", "Qty", "Unit", "Rate", "Amount"];
        for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];

        var r = 2;
        void Section(string title) { ws.Range(r, 1, r, 6).Merge().Value = title; ws.Row(r).Style.Font.Bold = true; r++; }
        void Item(string no, string desc, XLCellValue qty, string unit)
        {
            ws.Cell(r, 1).Value = no; ws.Cell(r, 2).Value = desc; ws.Cell(r, 3).Value = qty; ws.Cell(r, 4).Value = unit; r++;
        }

        Section("DIVISION 22 — PLUMBING");
        Item("22.01", "uPVC drainage pipes 110 mm including fittings and supports", "1,250", "LM");
        Item("22.02", "uPVC drainage pipes 75 mm including fittings and supports", 640, "LM");
        Item("22.03", "Floor drain with stainless steel grating", 48, "No");
        Item("22.04", "Electric water heater 80 L with safety valve", 0, "No");
        Section("DIVISION 26 — ELECTRICAL");
        Item("26.01", "PVC conduit 25 mm concealed in walls and slabs", "3,400", "LM");
        Item("26.02", "LED panel light 60x60 cm, 40 W", 210, "No");
        Item("26.03", "Main distribution board 24 ways", "TBD", "No");
        Item("26.02", "Emergency exit sign with battery backup", 36, "No");
        ws.Cell(r, 2).Value = "Sub Total";

        ws.Column(2).Width = 58;

        var summary = wb.AddWorksheet("Summary");
        summary.Cell("A1").Value = "Division"; summary.Cell("B1").Value = "Amount (SAR)";
        summary.Cell("A2").Value = "Plumbing"; summary.Cell("A3").Value = "Electrical";
    }
}
