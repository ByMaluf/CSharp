using PdfSharp.Fonts;

namespace BarberBillingApi.Reports;

// Sem distribuir arquivos de fontes de terceiros. Usa fonte TrueType instalada
// ou caminhos fornecidos na configuração. Todos os nomes solicitados são
// mapeados à família selecionada, inclusive fontes internas do MigraDoc.
public sealed class LocalFontResolver(string? regularPath, string? boldPath) : IFontResolver
{
    public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? "Billing-Bold" : "Billing-Regular");

    public byte[] GetFont(string faceName)
    {
        bool bold = faceName == "Billing-Bold";
        var configured = bold ? boldPath : regularPath;
        if (!string.IsNullOrWhiteSpace(configured))
            return File.ReadAllBytes(configured);
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
        var candidates = new[]
        {
            Path.Combine(windows, bold ? "arialbd.ttf" : "arial.ttf"),
            "/usr/share/fonts/truetype/dejavu/" + (bold ? "DejaVuSans-Bold.ttf" : "DejaVuSans.ttf"),
            "/usr/share/fonts/truetype/liberation2/" + (bold ? "LiberationSans-Bold.ttf" : "LiberationSans-Regular.ttf"),
            "/System/Library/Fonts/Supplemental/" + (bold ? "Arial Bold.ttf" : "Arial.ttf")
        };
        var found = candidates.FirstOrDefault(File.Exists)
            ?? throw new InvalidOperationException("Configure Reports:RegularFont e Reports:BoldFont com fontes TrueType.");
        return File.ReadAllBytes(found);
    }
}
