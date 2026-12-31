using Payroll.Api;
using PdfSharp.Pdf.IO;
using Xunit;

namespace Payroll.Tests;

public sealed class PayslipDocumentTests
{
    [Fact]
    public void VietnameseNamesKeepTheirLetters()
    {
        const string name = "Nguyễn Thị Đào";
        var pdf = DocumentExports.Payslip(new Tenant { Name = "Công ty Đại Việt", Currency = "VND" },
            new Employee { FullName = name, Number = 1 }, new PayRun { Currency = "VND" }, new PayLine());
        using var document = PdfReader.Open(new MemoryStream(pdf), PdfDocumentOpenMode.Import);
        // The embedded font's ToUnicode map lists every character that can be read or copied from the page.
        var mapped = string.Concat(document.Internals.GetAllObjects().OfType<PdfSharp.Pdf.PdfDictionary>()
            .Where(x => x.Stream is not null)
            .Select(x => System.Text.Encoding.Latin1.GetString(x.Stream!.UnfilteredValue))
            .Where(x => x.Contains("begincmap"))).ToUpperInvariant();
        foreach (var letter in name.Where(c => c != ' '))
            Assert.Contains("<" + ((int)letter).ToString("X4") + ">", mapped);
    }
}
