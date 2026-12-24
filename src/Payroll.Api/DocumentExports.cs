using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace Payroll.Api;

public static class DocumentExports
{
    public static byte[] Payslip(Tenant company, Employee employee, PayRun run, PayLine line)
    {
        string Money(decimal n) => n.ToString(run.Currency == "VND" ? "0" : "0.00", CultureInfo.InvariantCulture) + " " + (run.Currency ?? company.Currency);
        var text = new List<string> { company.Name, "PAYSLIP", employee.FullName + "  |  Employee " + employee.Number,
            "Period: " + run.PeriodStart + " to " + run.PeriodEnd, "Pay date: " + run.PayDate,
            run.CorrectionOfId is null ? "Regular payroll" : "Payroll correction: " + run.CorrectionReason,
            "", "Base: " + Money(line.BaseAmount), "Earnings: " + Money(line.Earnings),
            "Gross: " + Money(line.Gross), "Tax: " + Money(line.Tax), "Insurance: " + Money(line.Insurance),
            "Other deductions: " + Money(line.Deductions - line.Tax - line.Insurance),
            "Total deductions: " + Money(line.Deductions), "NET PAY: " + Money(line.Net) };
        if (line.ComponentsJson is not null)
        {
            using var components = System.Text.Json.JsonDocument.Parse(line.ComponentsJson);
            foreach (var c in components.RootElement.EnumerateArray())
                text.Insert(8, (c.GetProperty("Kind").GetInt32() == 0 ? "Earning: " : "Deduction: ") +
                    c.GetProperty("Name").GetString() + " " + Money(c.GetProperty("Amount").GetDecimal()));
        }
        if (line.TaxDetailJson is not null)
        {
            var snapshot = UsPayrollTax2026.Deserialize<TaxSnapshot>(line.TaxDetailJson);
            text.Remove("Tax: " + Money(line.Tax));
            text.Remove("Insurance: " + Money(line.Insurance));
            text.Insert(8, "Employer-paid tax gross-up: " + Money(snapshot.GrossUp));
            foreach (var item in snapshot.Items)
                text.Insert(9, item.Name + ": employee " + Money(item.Employee) + ", employer " + Money(item.Employer));
        }
        string Escape(string s) => new string(s.Normalize(NormalizationForm.FormD)
            .Where(c => c >= 32 && c <= 126).ToArray()).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        var stream = "BT /F1 11 Tf 50 790 Td 16 TL " + string.Join(" T* ", text.Select(s => "(" + Escape(s) + ") Tj")) + " ET";
        string[] objects = ["<< /Type /Catalog /Pages 2 0 R >>", "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Length " + Encoding.ASCII.GetByteCount(stream) + " >>\nstream\n" + stream + "\nendstream"];
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int> { 0 };
        for (int i = 0; i < objects.Length; i++) { offsets.Add(pdf.Length); pdf.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n"); }
        int xref = pdf.Length;
        pdf.Append("xref\n0 6\n0000000000 65535 f \n");
        foreach (var offset in offsets.Skip(1)) pdf.Append(offset.ToString("D10", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        pdf.Append("trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n").Append(xref).Append("\n%%EOF");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    public static byte[] Csv(IEnumerable<string[]> rows)
    {
        string Cell(string s) => "\"" + (s.Length > 0 && "=+-@\t\r".Contains(s[0]) ? "'" + s : s).Replace("\"", "\"\"") + "\"";
        return Encoding.UTF8.GetBytes("\uFEFF" + string.Join("\r\n", rows.Select(r => string.Join(",", r.Select(Cell)))));
    }

    public static byte[] Excel(IEnumerable<string[]> rows)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            void Put(string path, string content) { using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false)); writer.Write(content); }
            Put("[Content_Types].xml", """<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/></Types>""");
            Put("_rels/.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""");
            Put("xl/workbook.xml", """<workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="Export" sheetId="1" r:id="rId1"/></sheets></workbook>""");
            Put("xl/_rels/workbook.xml.rels", """<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/></Relationships>""");
            var sheet = new StringBuilder("""<worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><sheetData>""");
            foreach (var row in rows) { sheet.Append("<row>"); foreach (var cell in row) sheet.Append("<c t=\"inlineStr\"><is><t xml:space=\"preserve\">").Append(SecurityElement.Escape(cell)).Append("</t></is></c>"); sheet.Append("</row>"); }
            Put("xl/worksheets/sheet1.xml", sheet.Append("</sheetData></worksheet>").ToString());
        }
        return output.ToArray();
    }
}
