using System.Globalization;
using BarberBillingApi.Contracts;
using BarberBillingApi.Domain;
using ClosedXML.Excel;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace BarberBillingApi.Reports;

public sealed class ReportService(IConfiguration configuration)
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Color Dark = Color.Parse("#182C2D");
    private static readonly Color Teal = Color.Parse("#205557");
    private static readonly Color Light = Color.Parse("#D5DFDF");
    private static readonly Color Pale = Color.Parse("#EAF1F1");
    private string ShopName => configuration["Reports:ShopName"] ?? "Barbearia do João";

    public byte[] Pdf(WeeklyReport data)
    {
        var document = new Document();
        document.Info.Title = "Faturamento semanal";
        document.Info.Author = ShopName;
        document.Styles["Normal"]!.Font.Name = "Billing";
        document.Styles["Normal"]!.Font.Size = 10;
        var page = document.AddSection();
        page.PageSetup.PageFormat = PageFormat.A4;
        page.PageSetup.LeftMargin = 36;
        page.PageSetup.RightMargin = 36;
        page.PageSetup.TopMargin = 48;
        page.PageSetup.BottomMargin = 48;

        var header = page.AddParagraph(ShopName.ToUpper(PtBr));
        header.Format.Font.Size = 19;
        header.Format.Font.Bold = true;
        header.Format.SpaceAfter = 28;

        var title = page.AddParagraph("Faturamento da semana");
        title.Format.Font.Size = 15;
        var period = page.AddParagraph($"{data.StartDate:dd/MM/yyyy} a {data.EndDate:dd/MM/yyyy}");
        period.Format.SpaceAfter = 8;
        var total = page.AddParagraph(data.TotalPaid.ToString("C2", PtBr));
        total.Format.Font.Size = 34;
        total.Format.Font.Bold = true;
        total.Format.SpaceAfter = 24;

        if (data.Items.Count == 0)
            page.AddParagraph("Nenhum faturamento no período.");

        foreach (var billing in data.Items)
        {
            var table = page.AddTable();
            table.AddColumn(158);
            table.AddColumn(125);
            table.AddColumn(125);
            table.AddColumn(105);
            table.Borders.Visible = false;
            table.Format.Font.Size = 9;

            var head = table.AddRow();
            head.Height = 24;
            head.HeadingFormat = true;
            head.KeepWith = 1;
            head.Cells[0].MergeRight = 2;
            head.Cells[0].Shading.Color = Dark;
            head.Cells[0].Format.Font.Color = Colors.White;
            head.Cells[0].Format.Font.Bold = true;
            head.Cells[0].AddParagraph(billing.ServiceName.ToUpper(PtBr));
            head.Cells[3].Shading.Color = Teal;
            head.Cells[3].Format.Font.Color = Colors.White;
            head.Cells[3].Format.Font.Bold = true;
            head.Cells[3].Format.Alignment = ParagraphAlignment.Right;
            head.Cells[3].AddParagraph("Valor");

            var row = table.AddRow();
            row.Height = 24;
            for (int i = 0; i < 3; i++) row.Cells[i].Shading.Color = Light;
            row.Cells[0].AddParagraph(billing.Date.ToString("D", PtBr));
            row.Cells[1].AddParagraph(PaymentLabel(billing.PaymentMethod));
            row.Cells[2].AddParagraph(StatusLabel(billing.Status));
            row.Cells[3].Format.Alignment = ParagraphAlignment.Right;
            row.Cells[3].AddParagraph(billing.Amount.ToString("C2", PtBr));

            // O modelo do enunciado tem DateOnly, sem horário do atendimento.
            var details = table.AddRow();
            details.Cells[0].MergeRight = 3;
            details.Cells[0].Shading.Color = Pale;
            details.Cells[0].AddParagraph($"Barbeiro: {billing.BarberName} | Cliente: {billing.ClientName}");
            if (!string.IsNullOrWhiteSpace(billing.Notes))
            {
                var notes = table.AddRow();
                notes.Cells[0].MergeRight = 3;
                notes.Cells[0].Shading.Color = Pale;
                notes.Cells[0].AddParagraph(billing.Notes);
            }
            var spacer = page.AddParagraph();
            spacer.Format.SpaceAfter = 12;
        }

        var renderer = new PdfDocumentRenderer { Document = document };
        renderer.RenderDocument();
        using var stream = new MemoryStream();
        renderer.PdfDocument.Save(stream);
        return stream.ToArray();
    }

    public byte[] Excel(WeeklyReport data)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Faturamento semanal");
        sheet.Cell(1, 1).Value = ShopName;
        var heading = sheet.Range("A1:H1").Merge();
        heading.Style.Font.Bold = true;
        heading.Style.Font.FontSize = 16;
        sheet.Cell(2, 1).Value = $"{data.StartDate:dd/MM/yyyy} a {data.EndDate:dd/MM/yyyy}";
        sheet.Cell(3, 1).Value = "Total pago";
        sheet.Cell(3, 2).Value = data.TotalPaid;
        sheet.Cell(3, 2).Style.NumberFormat.Format = "\"R$\" #,##0.00";
        string[] titles = ["Data", "Barbeiro", "Cliente", "Serviço", "Valor", "Pagamento", "Status", "Observações"];
        for (int i = 0; i < titles.Length; i++) sheet.Cell(5, i + 1).Value = titles[i];
        var header = sheet.Range("A5:H5");
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#182C2D");
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Font.Bold = true;
        int row = 6;
        foreach (var item in data.Items)
        {
            sheet.Cell(row, 1).Value = item.Date.ToDateTime(TimeOnly.MinValue);
            sheet.Cell(row, 1).Style.DateFormat.Format = "dd/MM/yyyy";
            sheet.Cell(row, 2).Value = item.BarberName;
            sheet.Cell(row, 3).Value = item.ClientName;
            sheet.Cell(row, 4).Value = item.ServiceName;
            sheet.Cell(row, 5).Value = item.Amount;
            sheet.Cell(row, 5).Style.NumberFormat.Format = "\"R$\" #,##0.00";
            sheet.Cell(row, 6).Value = PaymentLabel(item.PaymentMethod);
            sheet.Cell(row, 7).Value = StatusLabel(item.Status);
            sheet.Cell(row, 8).Value = item.Notes ?? "";
            row++;
        }
        sheet.Columns(1, 7).AdjustToContents();
        sheet.Column(8).Width = 45;
        sheet.Column(8).Style.Alignment.WrapText = true;
        sheet.SheetView.FreezeRows(5);
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static string PaymentLabel(PaymentMethod method) => method switch
    {
        PaymentMethod.Cartao => "Cartão", PaymentMethod.Dinheiro => "Dinheiro",
        PaymentMethod.Pix => "Pix", _ => "Outro"
    };
    private static string StatusLabel(BillingStatus status) =>
        status == BillingStatus.Pago ? "Pago" : "Cancelado";
}
