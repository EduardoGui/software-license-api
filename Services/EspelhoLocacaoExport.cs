using System.Globalization;
using System.Reflection;
using ClosedXML.Excel;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using SoftwareLicense.Api.DTOs;

namespace SoftwareLicense.Api.Services;

public partial class EspelhoLocacaoService
{
    private static readonly CultureInfo PtBr = new("pt-BR");
    private static readonly string[] Cabecalhos = ["ITEM", "DESCRIÇÃO", "RESPONSÁVEL", "PATRIMÔNIO", "UN.", "MOBILIZAÇÃO", "DESMOBILIZAÇÃO", "INICIO", "FIM", "QUANT. ATUAL", "UNIT.", "TOTAL", "PL", "INSUMO"];
    private const string FormatoMoeda = "#,##0.00;-#,##0.00";
    private const string FormatoMoedaOuTraco = "#,##0.00;-#,##0.00;\"-\"";
    private const string TituloBackup = "Máquinas Backup (Não utilizadas)";
    private const string TituloAvulsos = "Frete e outros lançamentos";

    // ---------------------------------------------------------------- Excel

    public byte[] GerarExcel(EspelhoLocacaoDto espelho)
    {
        var rosa = XLColor.FromHtml("#E49EDD");
        var cinza = XLColor.FromHtml("#D9D9D9");
        var linhaCor = XLColor.FromHtml("#F2F2F2");

        using var workbook = new XLWorkbook();
        var ws = workbook.Worksheets.Add($"{MesesAbreviados[espelho.Mes - 1]}_{espelho.Ano % 100:D2}");
        ws.Style.Font.FontName = "Arial Narrow";
        ws.Style.Font.FontSize = 10;
        double[] larguras = [5, 34, 14, 11, 5, 12, 15, 11, 11, 13, 9, 11, 5, 12];
        for (var c = 0; c < larguras.Length; c++)
        {
            ws.Column(c + 1).Width = larguras[c];
        }

        using (var logo = AbrirLogo())
        {
            ws.AddPicture(logo).MoveTo(ws.Cell("A1")).WithSize(100, 52);
        }
        for (var r = 1; r <= 3; r++)
        {
            ws.Row(r).Height = 18;
        }

        void Faixa(string intervalo, string texto, XLAlignmentHorizontalValues alinhamento = XLAlignmentHorizontalValues.Center)
        {
            var range = ws.Range(intervalo);
            range.Merge();
            range.Value = texto;
            range.Style.Fill.BackgroundColor = rosa;
            range.Style.Font.Bold = true;
            range.Style.Font.FontSize = 11;
            range.Style.Alignment.Horizontal = alinhamento;
            range.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        void Valor(string intervalo, XLCellValue valor, string? formato = null)
        {
            var range = ws.Range(intervalo);
            range.Merge();
            range.Value = valor;
            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            if (formato is not null)
            {
                range.Style.DateFormat.Format = formato;
            }
        }

        Faixa("A5:G6", "SUBCONTRATADO", XLAlignmentHorizontalValues.Left);
        Faixa("H5:H6", "Nº DO BM");
        Faixa("I5:J5", "PERÍODO DE MEDIÇÃO");
        Faixa("I6:I6", "INICIO");
        Faixa("J6:J6", "FIM");
        Faixa("K5:N6", "DATA");
        Valor("A7:G7", espelho.Subcontratado);
        ws.Range("A7:G7").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        Valor("H7:H7", espelho.NumeroBm ?? "");
        Valor("I7:I7", espelho.PeriodoInicio.ToDateTime(TimeOnly.MinValue), "dd/MM/yyyy");
        Valor("J7:J7", espelho.PeriodoFim.ToDateTime(TimeOnly.MinValue), "dd/MM/yyyy");
        Valor("K7:N7", espelho.DataEmissao.ToDateTime(TimeOnly.MinValue), "dd/MM/yyyy");

        var linha = 8;
        var cabecalhoEscrito = false;

        void TituloSecao(string titulo)
        {
            Faixa($"A{linha}:N{linha}", titulo);
            linha++;
            if (cabecalhoEscrito)
            {
                return;
            }

            cabecalhoEscrito = true;
            string[] simples = ["ITEM", "DESCRIÇÃO", "RESPONSÁVEL", "PATRIMÔNIO", "UN.", "MOBILIZAÇÃO", "DESMOBILIZAÇÃO"];
            for (var c = 0; c < simples.Length; c++)
            {
                var range = ws.Range(linha, c + 1, linha + 1, c + 1);
                range.Merge();
                range.Value = simples[c];
            }
            ws.Range(linha, 8, linha, 9).Merge().Value = "PERÍODO DE MEDIÇÃO";
            ws.Cell(linha + 1, 8).Value = "INICIO";
            ws.Cell(linha + 1, 9).Value = "FIM";
            ws.Range(linha, 10, linha + 1, 10).Merge().Value = "QUANT. ATUAL";
            ws.Range(linha, 11, linha, 12).Merge().Value = "VALOR DA MEDIÇÃO";
            ws.Cell(linha + 1, 11).Value = "UNIT.";
            ws.Cell(linha + 1, 12).Value = "TOTAL";
            ws.Range(linha, 13, linha, 14).Merge().Value = "APLICAÇÃO DE CUSTO";
            ws.Cell(linha + 1, 13).Value = "PL";
            ws.Cell(linha + 1, 14).Value = "INSUMO";
            var cab = ws.Range(linha, 1, linha + 1, 14);
            cab.Style.Fill.BackgroundColor = cinza;
            cab.Style.Font.Bold = true;
            cab.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cab.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cab.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            cab.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            linha += 2;
        }

        void EstiloLinhas(int primeira, int ultima)
        {
            if (ultima < primeira)
            {
                return;
            }

            var range = ws.Range(primeira, 1, ultima, 14);
            range.Style.Fill.BackgroundColor = linhaCor;
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            ws.Range(primeira, 1, ultima, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Range(primeira, 3, ultima, 14).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Range(primeira, 12, ultima, 12).Style.Font.Bold = true;
            ws.Range(primeira, 12, ultima, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }

        void Subtotal(string rotulo, decimal valor)
        {
            var rotuloRange = ws.Range(linha, 1, linha, 11);
            rotuloRange.Merge();
            rotuloRange.Value = rotulo;
            rotuloRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            ws.Cell(linha, 12).Value = valor;
            ws.Cell(linha, 12).Style.NumberFormat.Format = FormatoMoeda;
            ws.Cell(linha, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            var range = ws.Range(linha, 1, linha, 14);
            range.Style.Fill.BackgroundColor = cinza;
            range.Style.Font.Bold = true;
            range.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            range.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            linha++;
        }

        if (espelho.Grupos.Count == 0 && espelho.Avulsos.Count == 0)
        {
            TituloSecao("LOCAÇÃO DE EQUIPAMENTOS");
        }

        foreach (var grupo in espelho.Grupos)
        {
            TituloSecao(grupo.Titulo);
            var primeira = linha;
            foreach (var l in grupo.Linhas)
            {
                ws.Cell(linha, 1).Value = l.Item;
                ws.Cell(linha, 2).Value = l.Descricao;
                ws.Cell(linha, 3).Value = l.Responsavel;
                ws.Cell(linha, 4).Value = l.Patrimonio ?? "-";
                ws.Cell(linha, 5).Value = l.Unidade;
                ws.Cell(linha, 6).Value = FormatarMobilizacao(l.Mobilizacao, espelho.Ano);
                ws.Cell(linha, 7).Value = l.Desmobilizacao is null ? "N/A" : l.Desmobilizacao.Value.ToString("dd/MM/yyyy", PtBr);
                ws.Cell(linha, 8).Value = l.Inicio.ToDateTime(TimeOnly.MinValue);
                ws.Cell(linha, 8).Style.DateFormat.Format = "dd/MM/yyyy";
                ws.Cell(linha, 9).Value = l.Fim.ToDateTime(TimeOnly.MinValue);
                ws.Cell(linha, 9).Style.DateFormat.Format = "dd/MM/yyyy";
                ws.Cell(linha, 10).Value = l.Quantidade;
                ws.Cell(linha, 10).Style.NumberFormat.Format = "#,##0.0000";
                ws.Cell(linha, 11).Value = l.ValorUnitario;
                ws.Cell(linha, 11).Style.NumberFormat.Format = FormatoMoeda;
                ws.Cell(linha, 12).Value = l.Total;
                ws.Cell(linha, 12).Style.NumberFormat.Format = FormatoMoeda;
                linha++;
            }
            EstiloLinhas(primeira, linha - 1);
            Subtotal("Subtotal", grupo.Subtotal);
        }

        if (espelho.Avulsos.Count > 0)
        {
            TituloSecao(TituloAvulsos);
            var primeira = linha;
            foreach (var a in espelho.Avulsos)
            {
                ws.Cell(linha, 1).Value = a.Item;
                ws.Cell(linha, 2).Value = a.Descricao;
                ws.Cell(linha, 6).Value = FormatarMobilizacao(a.Data, espelho.Ano);
                ws.Cell(linha, 12).Value = a.Valor;
                ws.Cell(linha, 12).Style.NumberFormat.Format = FormatoMoeda;
                linha++;
            }
            EstiloLinhas(primeira, linha - 1);
            Subtotal("Subtotal", espelho.TotalAvulsos);
        }

        var total = ws.Range(linha, 1, linha, 11);
        total.Merge();
        total.Value = "TOTAL BRUTO:";
        total.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Cell(linha, 12).Value = espelho.TotalBruto;
        ws.Cell(linha, 12).Style.NumberFormat.Format = FormatoMoeda;
        ws.Cell(linha, 12).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        var totalLinha = ws.Range(linha, 1, linha, 14);
        totalLinha.Style.Fill.BackgroundColor = cinza;
        totalLinha.Style.Font.Bold = true;
        totalLinha.Style.Font.FontSize = 11;
        totalLinha.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        totalLinha.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        linha += 2;

        if (espelho.Backups.Count > 0)
        {
            Faixa($"A{linha}:N{linha}", TituloBackup);
            linha++;
            var primeira = linha;
            var verde = XLColor.FromHtml("#D1FAE5");
            var cinzaDevolvida = XLColor.FromHtml("#D4D4D8");
            foreach (var b in espelho.Backups)
            {
                ws.Cell(linha, 1).Value = b.Item;
                ws.Cell(linha, 2).Value = b.Descricao;
                ws.Cell(linha, 3).Value = b.EmAberto ? "Em Backup" : "Saiu do Backup";
                ws.Cell(linha, 4).Value = b.Patrimonio ?? "-";
                ws.Cell(linha, 5).Value = "mês";
                ws.Cell(linha, 8).Value = b.Inicio.ToDateTime(TimeOnly.MinValue);
                ws.Cell(linha, 8).Style.DateFormat.Format = "dd/MM/yyyy";
                ws.Cell(linha, 9).Value = b.Fim.ToDateTime(TimeOnly.MinValue);
                ws.Cell(linha, 9).Style.DateFormat.Format = "dd/MM/yyyy";
                ws.Cell(linha, 12).Value = 0m;
                ws.Cell(linha, 12).Style.NumberFormat.Format = FormatoMoedaOuTraco;
                linha++;
            }
            EstiloLinhas(primeira, linha - 1);
            for (var i = 0; i < espelho.Backups.Count; i++)
            {
                ws.Range(primeira + i, 1, primeira + i, 14).Style.Fill.BackgroundColor = espelho.Backups[i].EmAberto ? verde : cinzaDevolvida;
            }
        }

        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A4Paper;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.Margins.Left = ws.PageSetup.Margins.Right = 0.3;
        ws.PageSetup.Margins.Top = ws.PageSetup.Margins.Bottom = 0.4;

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static Stream AbrirLogo()
    {
        return typeof(EspelhoLocacaoService).Assembly.GetManifestResourceStream("Assets.logo-hope.png")
            ?? throw new InvalidOperationException("Logo embutido 'Assets.logo-hope.png' não encontrado.");
    }

    // ------------------------------------------------------------------ PDF

    public byte[] GerarPdf(EspelhoLocacaoDto espelho)
    {
        GlobalFontSettings.FontResolver ??= new PdfFontResolver();

        var document = new PdfDocument();
        document.Info.Title = $"Espelho de Medição {espelho.Subcontratado} {espelho.Mes:D2}/{espelho.Ano}";
        var desenhista = new DesenhistaEspelho(document, espelho);
        desenhista.Desenhar();
        using var stream = new MemoryStream();
        document.Save(stream);
        return stream.ToArray();
    }

    private sealed class DesenhistaEspelho
    {
        private static readonly XColor Rosa = XColor.FromArgb(0xE4, 0x9E, 0xDD);
        private static readonly XColor Cinza = XColor.FromArgb(0xD9, 0xD9, 0xD9);
        private static readonly XColor BackupAberto = XColor.FromArgb(0xD1, 0xFA, 0xE5);
        private static readonly XColor BackupEncerrado = XColor.FromArgb(0xD4, 0xD4, 0xD8);
        private static readonly XColor LinhaCor = XColor.FromArgb(0xF2, 0xF2, 0xF2);
        private static readonly XPen Borda = new(XColor.FromArgb(0x40, 0x40, 0x40), 0.4);
        private static readonly XFont Normal = new("DejaVuSans", 6.6);
        private static readonly XFont Negrito = new("DejaVuSans", 6.6, XFontStyleEx.Bold);
        private static readonly XFont NegritoGrande = new("DejaVuSans", 7.6, XFontStyleEx.Bold);

        private const double Margem = 22;
        private const double AlturaLinha = 11.2;
        private static readonly double[] PesosColunas = [24, 150, 70, 50, 26, 50, 58, 52, 52, 52, 40, 52, 22, 47];

        private readonly PdfDocument _documento;
        private readonly EspelhoLocacaoDto _espelho;
        private readonly double[] _larguras;
        private PdfPage _pagina = null!;
        private XGraphics _gfx = null!;
        private double _y;
        private bool _cabecalhoColunasDesenhado;

        public DesenhistaEspelho(PdfDocument documento, EspelhoLocacaoDto espelho)
        {
            _documento = documento;
            _espelho = espelho;
            const double larguraPagina = 841.89;
            var escala = (larguraPagina - 2 * Margem) / PesosColunas.Sum();
            _larguras = PesosColunas.Select(p => p * escala).ToArray();
        }

        private double Largura => _larguras.Sum();

        public void Desenhar()
        {
            NovaPagina(primeira: true);

            if (_espelho.Grupos.Count == 0 && _espelho.Avulsos.Count == 0)
            {
                Titulo("LOCAÇÃO DE EQUIPAMENTOS");
            }

            foreach (var grupo in _espelho.Grupos)
            {
                Titulo(grupo.Titulo);
                foreach (var l in grupo.Linhas)
                {
                    Linha(
                        [l.Item.ToString(PtBr), l.Descricao, l.Responsavel, l.Patrimonio ?? "-", l.Unidade,
                         FormatarMobilizacao(l.Mobilizacao, _espelho.Ano), l.Desmobilizacao is null ? "N/A" : l.Desmobilizacao.Value.ToString("dd/MM/yyyy", PtBr),
                         l.Inicio.ToString("dd/MM/yyyy", PtBr), l.Fim.ToString("dd/MM/yyyy", PtBr), l.Quantidade.ToString("N4", PtBr),
                         l.ValorUnitario.ToString("N2", PtBr), l.Total.ToString("N2", PtBr), "", ""]);
                }
                Subtotal(grupo.Subtotal);
            }

            if (_espelho.Avulsos.Count > 0)
            {
                Titulo(TituloAvulsos);
                foreach (var a in _espelho.Avulsos)
                {
                    Linha([a.Item.ToString(PtBr), a.Descricao, "", "", "", FormatarMobilizacao(a.Data, _espelho.Ano), "", "", "", "", "", a.Valor.ToString("N2", PtBr), "", ""]);
                }
                Subtotal(_espelho.TotalAvulsos);
            }

            Garantir(AlturaLinha + 2);
            Retangulo(Margem, _y, Largura, AlturaLinha + 1, Cinza);
            Texto("TOTAL BRUTO:", Margem, _y, Largura - _larguras[11] - _larguras[12] - _larguras[13] - 4, AlturaLinha + 1, NegritoGrande, XStringFormats.CenterRight);
            Texto(_espelho.TotalBruto.ToString("N2", PtBr), Margem + Largura - _larguras[11] - _larguras[12] - _larguras[13], _y, _larguras[11] - 4, AlturaLinha + 1, NegritoGrande, XStringFormats.CenterRight);
            _y += AlturaLinha + 8;

            if (_espelho.Backups.Count > 0)
            {
                Garantir(AlturaLinha * 3);
                Retangulo(Margem, _y, Largura, AlturaLinha + 1, Rosa);
                Texto(TituloBackup, Margem, _y, Largura, AlturaLinha + 1, Negrito, XStringFormats.Center);
                _y += AlturaLinha + 1;
                foreach (var b in _espelho.Backups)
                {
                    Linha([b.Item.ToString(PtBr), b.Descricao, b.EmAberto ? "Em Backup" : "Saiu do Backup", b.Patrimonio ?? "-", "mês", "", "", b.Inicio.ToString("dd/MM/yyyy", PtBr), b.Fim.ToString("dd/MM/yyyy", PtBr), "", "", "-", "", ""], b.EmAberto ? BackupAberto : BackupEncerrado);
                }
            }

            _gfx.Dispose();
        }

        private void NovaPagina(bool primeira = false)
        {
            if (!primeira)
            {
                _gfx.Dispose();
            }

            _pagina = _documento.AddPage();
            _pagina.Size = PdfSharp.PageSize.A4;
            _pagina.Orientation = PdfSharp.PageOrientation.Landscape;
            _gfx = XGraphics.FromPdfPage(_pagina);
            _y = Margem;

            if (primeira)
            {
                using (var logo = AbrirLogo())
                {
                    var imagem = XImage.FromStream(logo);
                    _gfx.DrawImage(imagem, Margem, _y, 62, 33);
                }
                _y += 40;
                Cabecalho();
            }
            else if (_cabecalhoColunasDesenhado)
            {
                CabecalhoColunas();
            }
        }

        private void Cabecalho()
        {
            var w = _larguras;
            var x0 = Margem;
            var ate = (int i) => w.Take(i).Sum();
            var h = AlturaLinha;

            Retangulo(x0, _y, ate(7), 2 * h, Rosa);
            Texto("SUBCONTRATADO", x0 + 3, _y, ate(7), 2 * h, NegritoGrande, XStringFormats.CenterLeft);
            Retangulo(x0 + ate(7), _y, w[7], 2 * h, Rosa);
            Texto("Nº DO BM", x0 + ate(7), _y, w[7], 2 * h, Negrito, XStringFormats.Center);
            Retangulo(x0 + ate(8), _y, w[8] + w[9], h, Rosa);
            Texto("PERÍODO DE MEDIÇÃO", x0 + ate(8), _y, w[8] + w[9], h, Negrito, XStringFormats.Center);
            Retangulo(x0 + ate(8), _y + h, w[8], h, Rosa);
            Texto("INICIO", x0 + ate(8), _y + h, w[8], h, Negrito, XStringFormats.Center);
            Retangulo(x0 + ate(9), _y + h, w[9], h, Rosa);
            Texto("FIM", x0 + ate(9), _y + h, w[9], h, Negrito, XStringFormats.Center);
            Retangulo(x0 + ate(10), _y, w.Skip(10).Sum(), 2 * h, Rosa);
            Texto("DATA", x0 + ate(10), _y, w.Skip(10).Sum(), 2 * h, Negrito, XStringFormats.Center);
            _y += 2 * h;

            Retangulo(x0, _y, ate(7), h + 2, XColors.White);
            Texto(_espelho.Subcontratado, x0 + 3, _y, ate(7), h + 2, Normal, XStringFormats.CenterLeft);
            Retangulo(x0 + ate(7), _y, w[7], h + 2, XColors.White);
            Texto(_espelho.NumeroBm ?? "", x0 + ate(7), _y, w[7], h + 2, Normal, XStringFormats.Center);
            Retangulo(x0 + ate(8), _y, w[8], h + 2, XColors.White);
            Texto(_espelho.PeriodoInicio.ToString("dd/MM/yyyy", PtBr), x0 + ate(8), _y, w[8], h + 2, Normal, XStringFormats.Center);
            Retangulo(x0 + ate(9), _y, w[9], h + 2, XColors.White);
            Texto(_espelho.PeriodoFim.ToString("dd/MM/yyyy", PtBr), x0 + ate(9), _y, w[9], h + 2, Normal, XStringFormats.Center);
            Retangulo(x0 + ate(10), _y, w.Skip(10).Sum(), h + 2, XColors.White);
            Texto(_espelho.DataEmissao.ToString("dd/MM/yyyy", PtBr), x0 + ate(10), _y, w.Skip(10).Sum(), h + 2, Normal, XStringFormats.Center);
            _y += h + 2;
        }

        private void CabecalhoColunas()
        {
            var w = _larguras;
            var h = AlturaLinha;
            var x = Margem;
            Retangulo(Margem, _y, Largura, 2 * h, Cinza);
            for (var c = 0; c < Cabecalhos.Length; c++)
            {
                var texto = Cabecalhos[c];
                var larguraCelula = w[c];
                if (c is 7 or 8 or 10 or 11 or 12 or 13)
                {
                    // sub-cabeçalhos (período, valor, aplicação de custo) ficam na segunda linha
                    Texto(texto, x, _y + h, larguraCelula, h, Negrito, XStringFormats.Center);
                }
                else
                {
                    Texto(texto, x, _y, larguraCelula, 2 * h, Negrito, XStringFormats.Center);
                }

                x += larguraCelula;
            }

            Texto("PERÍODO DE MEDIÇÃO", Margem + w.Take(7).Sum(), _y, w[7] + w[8], h, Negrito, XStringFormats.Center);
            Texto("VALOR DA MEDIÇÃO", Margem + w.Take(10).Sum(), _y, w[10] + w[11], h, Negrito, XStringFormats.Center);
            Texto("APLICAÇÃO DE CUSTO", Margem + w.Take(12).Sum(), _y, w[12] + w[13], h, Negrito, XStringFormats.Center);
            var xc = Margem;
            foreach (var largura in w)
            {
                _gfx.DrawLine(Borda, xc, _y + h, xc + largura, _y + h);
                xc += largura;
            }
            ContornoCelulas(_y, 2 * h);
            _y += 2 * h;
            _cabecalhoColunasDesenhado = true;
        }

        private void ContornoCelulas(double y, double altura)
        {
            var x = Margem;
            foreach (var largura in _larguras)
            {
                _gfx.DrawRectangle(Borda, x, y, largura, altura);
                x += largura;
            }
        }

        private void Garantir(double altura)
        {
            if (_y + altura > 595.28 - Margem)
            {
                NovaPagina();
            }
        }

        private void Titulo(string texto)
        {
            Garantir(AlturaLinha * 4);
            Retangulo(Margem, _y, Largura, AlturaLinha + 1, Rosa);
            Texto(texto, Margem, _y, Largura, AlturaLinha + 1, Negrito, XStringFormats.Center);
            _y += AlturaLinha + 1;
            if (!_cabecalhoColunasDesenhado)
            {
                CabecalhoColunas();
            }
        }

        private void Linha(string[] valores, XColor? fundo = null)
        {
            Garantir(AlturaLinha);
            Retangulo(Margem, _y, Largura, AlturaLinha, fundo ?? LinhaCor);
            var x = Margem;
            for (var c = 0; c < valores.Length; c++)
            {
                var formato = c is 1 ? XStringFormats.CenterLeft : c is 9 or 10 or 11 ? XStringFormats.CenterRight : XStringFormats.Center;
                var fonte = c == 11 ? Negrito : Normal;
                Texto(valores[c], x + (c is 1 ? 2 : 0), _y, _larguras[c] - (c is 9 or 10 or 11 ? 3 : 0), AlturaLinha, fonte, formato);
                x += _larguras[c];
            }
            ContornoCelulas(_y, AlturaLinha);
            _y += AlturaLinha;
        }

        private void Subtotal(decimal valor)
        {
            Garantir(AlturaLinha);
            Retangulo(Margem, _y, Largura, AlturaLinha, Cinza);
            var xTotal = Margem + _larguras.Take(11).Sum();
            Texto("Subtotal", Margem, _y, _larguras.Take(11).Sum() - 3, AlturaLinha, Negrito, XStringFormats.CenterRight);
            Texto(valor.ToString("N2", PtBr), xTotal, _y, _larguras[11] - 3, AlturaLinha, Negrito, XStringFormats.CenterRight);
            ContornoCelulas(_y, AlturaLinha);
            _y += AlturaLinha;
        }

        private void Retangulo(double x, double y, double largura, double altura, XColor cor)
        {
            _gfx.DrawRectangle(new XSolidBrush(cor), x, y, largura, altura);
            _gfx.DrawRectangle(Borda, x, y, largura, altura);
        }

        private void Texto(string texto, double x, double y, double largura, double altura, XFont fonte, XStringFormat formato)
        {
            if (string.IsNullOrEmpty(texto))
            {
                return;
            }

            var visivel = texto;
            while (visivel.Length > 1 && _gfx.MeasureString(visivel, fonte).Width > largura - 2)
            {
                visivel = visivel[..^1];
            }

            if (visivel.Length < texto.Length && visivel.Length > 1)
            {
                visivel = visivel[..^1] + "…";
            }

            _gfx.DrawString(visivel, fonte, XBrushes.Black, new XRect(x, y, largura, altura), formato);
        }
    }
}
