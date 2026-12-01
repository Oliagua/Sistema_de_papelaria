using System.Diagnostics;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PapelariaApp.Util;

/// <summary>
/// Exporta o conteúdo de qualquer DataGridView para Excel (.xlsx - ClosedXML)
/// ou PDF (QuestPDF), respeitando as colunas visíveis e a formatação.
/// </summary>
public static class Exportador
{
    /// <summary>Pergunta onde salvar e exporta o grid para Excel.</summary>
    public static void ParaExcel(DataGridView grid, string titulo, string? subtitulo = null)
    {
        var caminho = EscolherArquivo(titulo, "Planilha do Excel|*.xlsx", ".xlsx");
        if (caminho == null) return;

        Mensagem.Executar(() =>
        {
            GerarExcel(grid, titulo, subtitulo, caminho);
            OferecerAbrir(caminho);
        });
    }

    /// <summary>Pergunta onde salvar e exporta o grid para PDF.</summary>
    public static void ParaPdf(DataGridView grid, string titulo, string? subtitulo = null, IEnumerable<string>? resumo = null)
    {
        var caminho = EscolherArquivo(titulo, "Documento PDF|*.pdf", ".pdf");
        if (caminho == null) return;

        Mensagem.Executar(() =>
        {
            GerarPdf(grid, titulo, subtitulo, resumo, caminho);
            OferecerAbrir(caminho);
        });
    }

    public static void GerarExcel(DataGridView grid, string titulo, string? subtitulo, string caminho)
    {
        var colunas = ColunasVisiveis(grid);
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(titulo.Length > 31 ? titulo[..31] : titulo);

        ws.Cell(1, 1).Value = titulo;
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = subtitulo ?? $"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm}";
        ws.Cell(2, 1).Style.Font.SetItalic();

        const int linhaCab = 4;
        for (int c = 0; c < colunas.Count; c++)
        {
            var cel = ws.Cell(linhaCab, c + 1);
            cel.Value = colunas[c].HeaderText;
            cel.Style.Font.SetBold().Font.SetFontColor(XLColor.White)
                .Fill.SetBackgroundColor(XLColor.FromColor(Tema.Primaria));
        }

        int linha = linhaCab + 1;
        foreach (DataGridViewRow row in grid.Rows)
        {
            for (int c = 0; c < colunas.Count; c++)
            {
                var valor = row.Cells[colunas[c].Index].Value;
                var cel = ws.Cell(linha, c + 1);
                switch (valor)
                {
                    case decimal d:
                        cel.Value = d;
                        cel.Style.NumberFormat.Format = colunas[c].HeaderText.Contains('%') ? "0.00" : "R$ #,##0.00";
                        break;
                    case int i: cel.Value = i; break;
                    case long l: cel.Value = l; break;
                    case DateTime dt:
                        cel.Value = dt;
                        cel.Style.DateFormat.Format = "dd/MM/yyyy HH:mm";
                        break;
                    case bool b: cel.Value = b ? "Sim" : "Não"; break;
                    default: cel.Value = valor?.ToString() ?? string.Empty; break;
                }
            }
            linha++;
        }

        var tabela = ws.Range(linhaCab, 1, Math.Max(linha - 1, linhaCab), colunas.Count);
        tabela.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetInsideBorder(XLBorderStyleValues.Hair);
        ws.Columns().AdjustToContents();
        wb.SaveAs(caminho);
    }

    public static void GerarPdf(DataGridView grid, string titulo, string? subtitulo, IEnumerable<string>? resumo, string caminho)
    {
        var colunas = ColunasVisiveis(grid);
        var linhas = grid.Rows.Cast<DataGridViewRow>()
            .Select(r => colunas.Select(c => r.Cells[c.Index].FormattedValue?.ToString() ?? string.Empty).ToList())
            .ToList();
        var corPrimaria = $"#{Tema.Primaria.R:X2}{Tema.Primaria.G:X2}{Tema.Primaria.B:X2}";

        Document.Create(doc =>
        {
            doc.Page(page =>
            {
                page.Size(colunas.Count > 6 ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(28);
                // Lato vem embutida no QuestPDF (desde a versão 2026.9 fontes do sistema não são usadas)
                page.DefaultTextStyle(t => t.FontSize(8.5f).FontFamily("Lato"));

                page.Header().PaddingBottom(8).Column(col =>
                {
                    col.Item().Text("Papelaria - Sistema de Gerenciamento").FontSize(9).FontColor(Colors.Grey.Darken1);
                    col.Item().Text(titulo).FontSize(16).Bold().FontColor(corPrimaria);
                    col.Item().Text(subtitulo ?? $"Gerado em {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(9);
                    if (Sessao.UsuarioAtual != null)
                        col.Item().Text($"Emitido por: {Sessao.UsuarioAtual.Nome} em {DateTime.Now:dd/MM/yyyy HH:mm}")
                           .FontSize(8).FontColor(Colors.Grey.Darken1);
                });

                page.Content().Column(col =>
                {
                    if (resumo != null)
                    {
                        col.Item().PaddingBottom(8).Background(Colors.Grey.Lighten4).Padding(6).Column(r =>
                        {
                            foreach (var linhaResumo in resumo) r.Item().Text(linhaResumo).FontSize(9);
                        });
                    }

                    col.Item().Table(tabela =>
                    {
                        tabela.ColumnsDefinition(def =>
                        {
                            foreach (var _ in colunas) def.RelativeColumn();
                        });
                        tabela.Header(cab =>
                        {
                            foreach (var c in colunas)
                                cab.Cell().Background(corPrimaria).Padding(4).Text(c.HeaderText).FontColor(Colors.White).Bold();
                        });
                        for (int i = 0; i < linhas.Count; i++)
                        {
                            var fundo = i % 2 == 0 ? Colors.White : Colors.Grey.Lighten5;
                            foreach (var valor in linhas[i])
                                tabela.Cell().Background(fundo).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2)
                                      .Padding(3).Text(valor);
                        }
                    });
                    col.Item().PaddingTop(6).Text($"Total de registros: {linhas.Count}").FontSize(8).Italic();
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.Span("Página ");
                    t.CurrentPageNumber();
                    t.Span(" de ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf(caminho);
    }

    private static List<DataGridViewColumn> ColunasVisiveis(DataGridView grid)
        => grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible).OrderBy(c => c.DisplayIndex).ToList();

    private static string? EscolherArquivo(string titulo, string filtro, string extensao)
    {
        using var dlg = new SaveFileDialog
        {
            Filter = filtro,
            FileName = $"{string.Concat(titulo.Split(Path.GetInvalidFileNameChars()))}_{DateTime.Now:yyyyMMdd_HHmm}{extensao}",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        return dlg.ShowDialog() == DialogResult.OK ? dlg.FileName : null;
    }

    private static void OferecerAbrir(string caminho)
    {
        if (Mensagem.Confirmar($"Arquivo gerado com sucesso:\n{caminho}\n\nDeseja abri-lo agora?"))
            Process.Start(new ProcessStartInfo(caminho) { UseShellExecute = true });
    }
}
