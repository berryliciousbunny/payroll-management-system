using System.Text;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace Payroll.Api;

// Embeds a Unicode font so names keep their accents. The standard PDF fonts cannot show Vietnamese letters.
public static class PayslipDocument
{
    static PayslipDocument() => GlobalFontSettings.FontResolver = new PayslipFontResolver();

    public static byte[] Render(IEnumerable<string> lines)
    {
        using var document = new PdfDocument();
        var page = document.AddPage();
        page.Width = XUnit.FromPoint(612);
        page.Height = XUnit.FromPoint(842);
        var font = new XFont(PayslipFontResolver.Family, 11);
        using (var graphics = XGraphics.FromPdfPage(page))
        {
            double y = 52;
            foreach (var line in lines)
            {
                if (line.Length > 0)
                    graphics.DrawString(line.Normalize(NormalizationForm.FormC), font, XBrushes.Black, new XPoint(50, y));
                y += 16;
            }
        }
        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    private sealed class PayslipFontResolver : IFontResolver
    {
        public const string Family = "Noto Sans";
        private const string Resource = "NotoSans-Regular.ttf";

        public FontResolverInfo? ResolveTypeface(string familyName, bool bold, bool italic) =>
            familyName == Family ? new FontResolverInfo(Resource) : null;

        public byte[]? GetFont(string faceName)
        {
            using var stream = typeof(PayslipDocument).Assembly.GetManifestResourceStream(Resource)
                ?? throw new InvalidOperationException("The payslip font is missing from the build.");
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
    }
}
