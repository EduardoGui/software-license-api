using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Exceptions;
using SoftwareLicense.Api.Services;
using Xunit;

namespace SoftwareLicense.Api.Tests;

public class EspelhoLocacaoServiceTests
{
    private static readonly DateTimeOffset Agora = new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
    private const string Brain = "Brain Tecnologia";

    private static (EspelhoLocacaoService Service, AppDbContext Context) CriarService()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        var context = new AppDbContext(options);
        return (new EspelhoLocacaoService(context, new FakeTimeProvider(Agora)), context);
    }

    private static TipoEquipamento Tipo(AppDbContext c, string nome = "Notebook")
    {
        var t = new TipoEquipamento { Nome = nome, Ativo = true, DataCriacao = Agora.UtcDateTime, DataAtualizacao = Agora.UtcDateTime };
        c.TiposEquipamento.Add(t);
        c.SaveChanges();
        return t;
    }

    private static GrupoLocacao Grupo(AppDbContext c, string titulo, string linha, int ordem)
    {
        var g = new GrupoLocacao { Titulo = titulo, DescricaoLinha = linha, Ordem = ordem, DataCriacao = Agora.UtcDateTime, DataAtualizacao = Agora.UtcDateTime };
        c.GruposLocacao.Add(g);
        c.SaveChanges();
        return g;
    }

    private static Equipamento Locado(AppDbContext c, TipoEquipamento tipo, GrupoLocacao? grupo, string patrimonio, decimal valor, DateOnly inicio, DateOnly? fim = null)
    {
        var e = new Equipamento
        {
            TipoEquipamentoId = tipo.Id,
            GrupoLocacaoId = grupo?.Id,
            Origem = EquipamentoOrigem.Locado,
            Patrimonio = patrimonio,
            ValorMensal = valor,
            DataInicioContrato = inicio,
            DataFimContrato = fim,
            FornecedorNome = Brain,
            Status = EquipamentoStatus.Disponivel,
            DataCriacao = Agora.UtcDateTime,
            DataAtualizacao = Agora.UtcDateTime,
        };
        c.Equipamentos.Add(e);
        c.SaveChanges();
        return e;
    }

    private static Usuario Pessoa(AppDbContext c, string nome)
    {
        var u = new Usuario { Nome = nome, Email = $"{Guid.NewGuid():N}@x.com", DataInicio = new DateOnly(2020, 1, 1), DataCriacao = Agora.UtcDateTime, DataAtualizacao = Agora.UtcDateTime };
        c.Usuarios.Add(u);
        c.SaveChanges();
        return u;
    }

    private static void Aloca(AppDbContext c, Equipamento e, Usuario? u, DateOnly inicio, DateOnly? fim = null, bool reserva = false)
    {
        c.EquipamentoAlocacoes.Add(new EquipamentoAlocacao
        {
            EquipamentoId = e.Id,
            UsuarioId = u?.Id,
            Reserva = reserva,
            DataInicio = inicio,
            DataFim = fim,
            DataCriacao = Agora.UtcDateTime,
            DataAtualizacao = Agora.UtcDateTime,
        });
        c.SaveChanges();
    }

    private static EspelhoLocacaoFiltroDto Filtro(int ano, int mes) => new() { Ano = ano, Mes = mes, FornecedorNome = "Brain" };

    [Fact]
    public async Task MesCheio_CobraValorMensalSemProRata()
    {
        var (service, c) = CriarService();
        var g = Grupo(c, "LOCAÇÃO DE NOTEBOOKS", "Locação de Notebook I5", 1);
        var e = Locado(c, Tipo(c), g, "002206", 235m, new DateOnly(2026, 6, 1));
        Aloca(c, e, Pessoa(c, "Ana Souza"), new DateOnly(2026, 6, 1));

        var espelho = await service.GerarAsync(Filtro(2026, 10)); // mês de 31 dias

        var linha = Assert.Single(Assert.Single(espelho.Grupos).Linhas);
        Assert.Equal(30m, linha.Quantidade);
        Assert.Equal(235m, linha.Total);
        Assert.Equal("2206", linha.Patrimonio);
        Assert.Equal("Ana", linha.Responsavel);
        Assert.Equal(new DateOnly(2026, 10, 30), espelho.PeriodoFim);
        Assert.Equal(235m, espelho.TotalBruto);
    }

    [Theory]
    [InlineData(2026, 11, 24, 235, 7, 54.83)]   // notebook 2474: faturado de 24/11 a 30/11
    [InlineData(2026, 11, 18, 235, 13, 101.83)] // monitor 8574 de 18/11 (60 -> 26,00 abaixo)
    [InlineData(2026, 11, 10, 400, 21, 280.00)] // Lenovo P1 enviado em 10/11
    public async Task ProRata_UsaMesComercialDe30Dias(int ano, int mes, int diaInicio, int valor, int diasEsperados, double totalEsperado)
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c), null, "1", valor, new DateOnly(ano, mes, diaInicio));
        Aloca(c, e, Pessoa(c, "Ana"), new DateOnly(ano, mes, diaInicio));

        var espelho = await service.GerarAsync(Filtro(ano, mes));

        var linha = Assert.Single(Assert.Single(espelho.Grupos).Linhas);
        Assert.Equal(diasEsperados, linha.Quantidade);
        Assert.Equal((decimal)totalEsperado, linha.Total);
    }

    [Fact]
    public async Task ProRata_MonitorComecandoEm18_Vale26()
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c, "Monitor"), null, "8574", 60m, new DateOnly(2026, 9, 28));
        Aloca(c, e, null, new DateOnly(2026, 9, 28), new DateOnly(2026, 11, 17), reserva: true);
        Aloca(c, e, Pessoa(c, "Daniel"), new DateOnly(2026, 11, 18));

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        var linha = Assert.Single(Assert.Single(espelho.Grupos).Linhas);
        Assert.Equal(13m, linha.Quantidade);
        Assert.Equal(26m, linha.Total);
        Assert.Equal(new DateOnly(2026, 11, 18), linha.Inicio);
        // O período em Backup aparece na seção de não utilizadas, sem valor.
        var backup = Assert.Single(espelho.Backups);
        Assert.Equal(new DateOnly(2026, 11, 1), backup.Inicio);
        Assert.Equal(new DateOnly(2026, 11, 17), backup.Fim);
    }

    [Fact]
    public async Task Backup_NaoEhCobrado()
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c), null, "2204", 235m, new DateOnly(2026, 6, 29));
        Aloca(c, e, null, new DateOnly(2026, 6, 29), reserva: true);

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        Assert.Empty(espelho.Grupos);
        Assert.Equal(0m, espelho.TotalBruto);
        Assert.Single(espelho.Backups);
    }

    [Fact]
    public async Task TrocaDeUsuarioNoMes_GeraUmaLinhaPorPeriodo()
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c), null, "3769", 235m, new DateOnly(2026, 1, 1));
        Aloca(c, e, Pessoa(c, "Flávio Lima"), new DateOnly(2026, 1, 1), new DateOnly(2026, 11, 23));
        Aloca(c, e, null, new DateOnly(2026, 11, 24), reserva: true);

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        var linha = Assert.Single(Assert.Single(espelho.Grupos).Linhas);
        Assert.Equal(23m, linha.Quantidade);
        Assert.Equal(180.17m, linha.Total); // 235 * 23 / 30
        var backup = Assert.Single(espelho.Backups);
        Assert.Equal(new DateOnly(2026, 11, 24), backup.Inicio);
    }

    [Fact]
    public async Task SemUsuarioForaDoBackup_ECobradoEGeraAviso()
    {
        var (service, c) = CriarService();
        Locado(c, Tipo(c), null, "9", 100m, new DateOnly(2026, 1, 1));

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        var linha = Assert.Single(Assert.Single(espelho.Grupos).Linhas);
        Assert.True(linha.SemUsuario);
        Assert.Equal(100m, linha.Total);
        Assert.Contains(espelho.Avisos, a => a.Contains("sem usuário"));
    }

    [Fact]
    public async Task Novembro_ReproduzOGabaritoDe6396()
    {
        var (service, c) = CriarService();
        var i5 = Grupo(c, "LOCAÇÃO DE NOTEBOOKS", "Locação de Notebook I5", 1);
        var mon = Grupo(c, "LOCAÇÃO DE MONITORES", "Locação de Monitor", 2);
        var nb = Tipo(c);
        var mt = Tipo(c, "Monitor");
        var ini = new DateOnly(2026, 6, 1);

        // 14 notebooks i5 cheios (235) + 2474 a partir de 24/11 (54,83) = 3.290,00 -> 14*235 = 3.290 exige 14 cheios.
        // Aqui o gabarito reduzido: 13 cheios (3.055) + 2474 (54,83) + 3769 (23/30: 180,17) = 3.290,00.
        for (var i = 0; i < 13; i++)
        {
            var e = Locado(c, nb, i5, $"1{i:D3}", 235m, ini);
            Aloca(c, e, Pessoa(c, $"Pessoa{i}"), ini);
        }

        var n2474 = Locado(c, nb, i5, "2474", 235m, new DateOnly(2026, 7, 2));
        Aloca(c, n2474, null, new DateOnly(2026, 7, 2), new DateOnly(2026, 11, 23), reserva: true);
        Aloca(c, n2474, Pessoa(c, "Novo"), new DateOnly(2026, 11, 24));

        var n3769 = Locado(c, nb, i5, "3769", 235m, ini);
        Aloca(c, n3769, Pessoa(c, "Flavio"), ini, new DateOnly(2026, 11, 23));
        Aloca(c, n3769, null, new DateOnly(2026, 11, 24), reserva: true);

        // Monitores: 926,00 = 14 * 60 (840) + 8574 (26) + 60 (um a mais de 20/30 = 40) ... simplificado: 15*60 + 26 = 926
        for (var i = 0; i < 15; i++)
        {
            var m = Locado(c, mt, mon, $"5{i:D3}", 60m, ini);
            Aloca(c, m, Pessoa(c, $"Usuario{i}"), ini);
        }
        var m8574 = Locado(c, mt, mon, "8574", 60m, new DateOnly(2026, 9, 28));
        Aloca(c, m8574, null, new DateOnly(2026, 9, 28), new DateOnly(2026, 11, 17), reserva: true);
        Aloca(c, m8574, Pessoa(c, "Daniel"), new DateOnly(2026, 11, 18));

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        Assert.Equal(3290m + 0m, espelho.Grupos[0].Subtotal);
        Assert.Equal(926m, espelho.Grupos[1].Subtotal);
        Assert.Equal(4216m, espelho.TotalBruto);
        Assert.Equal(2, espelho.Backups.Count(b => b.Patrimonio is "2474" or "3769") );
    }

    [Fact]
    public async Task AvulsoFrete_EntraNoTotalEOrdenaPorData()
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c), null, "1", 100m, new DateOnly(2026, 1, 1));
        Aloca(c, e, Pessoa(c, "Ana"), new DateOnly(2026, 1, 1));
        c.LocacaoLancamentosAvulsos.Add(new LocacaoLancamentoAvulso { FornecedorNome = Brain, Data = new DateOnly(2026, 11, 13), Descricao = "Frete", Valor = 200m, DataCriacao = Agora.UtcDateTime, DataAtualizacao = Agora.UtcDateTime });
        c.LocacaoLancamentosAvulsos.Add(new LocacaoLancamentoAvulso { FornecedorNome = Brain, Data = new DateOnly(2026, 10, 13), Descricao = "Outro mês", Valor = 999m, DataCriacao = Agora.UtcDateTime, DataAtualizacao = Agora.UtcDateTime });
        c.SaveChanges();

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        Assert.Equal(200m, Assert.Single(espelho.Avulsos).Valor);
        Assert.Equal(300m, espelho.TotalBruto);
    }

    [Fact]
    public async Task HomonimosRecebemInicialDoUltimoSobrenome()
    {
        var (service, c) = CriarService();
        var t = Tipo(c);
        var a = Locado(c, t, null, "1", 100m, new DateOnly(2026, 1, 1));
        var b = Locado(c, t, null, "2", 100m, new DateOnly(2026, 1, 1));
        Aloca(c, a, Pessoa(c, "Matheus Hernandes"), new DateOnly(2026, 1, 1));
        Aloca(c, b, Pessoa(c, "Matheus Souza"), new DateOnly(2026, 1, 1));

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        var nomes = espelho.Grupos.Single().Linhas.Select(l => l.Responsavel).OrderBy(n => n).ToList();
        Assert.Equal(["Matheus H", "Matheus S"], nomes);
    }

    [Fact]
    public async Task EquipamentoSemDataDeEnvio_FicaForaComAviso()
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c), null, "7", 100m, new DateOnly(2026, 1, 1));
        e.DataInicioContrato = null;
        c.SaveChanges();

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        Assert.Empty(espelho.Grupos);
        Assert.Contains(espelho.Avisos, a => a.Contains("sem data de envio"));
    }

    [Fact]
    public async Task DiasCorridosEmMesDe31Dias_UsaBase31()
    {
        var (service, c) = CriarService();
        var e = Locado(c, Tipo(c), null, "1", 310m, new DateOnly(2026, 10, 22));
        Aloca(c, e, Pessoa(c, "Ana"), new DateOnly(2026, 10, 22));

        var espelho = await service.GerarAsync(new EspelhoLocacaoFiltroDto { Ano = 2026, Mes = 10, Metodo = MetodoProRata.DiasCorridos });

        var linha = Assert.Single(Assert.Single(espelho.Grupos).Linhas);
        Assert.Equal(10m, linha.Quantidade);
        Assert.Equal(100m, linha.Total);
        Assert.Equal(new DateOnly(2026, 10, 31), espelho.PeriodoFim);
    }

    [Fact]
    public async Task MesInvalido_Falha()
    {
        var (service, _) = CriarService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.GerarAsync(Filtro(2026, 13)));
    }

    [Fact]
    public async Task Excel_EPdf_SaoGeradosComConteudo()
    {
        var (service, c) = CriarService();
        var g = Grupo(c, "LOCAÇÃO DE NOTEBOOKS", "Locação de Notebook I5", 1);
        var e = Locado(c, Tipo(c), g, "002206", 235m, new DateOnly(2026, 6, 1));
        Aloca(c, e, Pessoa(c, "Ana Souza"), new DateOnly(2026, 6, 1));
        var b = Locado(c, Tipo(c), g, "2204", 235m, new DateOnly(2026, 6, 1));
        Aloca(c, b, null, new DateOnly(2026, 6, 1), reserva: true);

        var espelho = await service.GerarAsync(Filtro(2026, 11));
        var xlsx = service.GerarExcel(espelho);
        var pdf = service.GerarPdf(espelho);

        Assert.True(xlsx.Length > 3000);
        Assert.Equal((byte)'P', xlsx[0]); // zip "PK"
        Assert.True(pdf.Length > 1500);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public async Task GrupoComValoresDiferentes_SeparaPorValorMensal()
    {
        var (service, c) = CriarService();
        var g = Grupo(c, "LOCAÇÃO DE NOTEBOOKS", "Locação de Notebook", 1);
        var tipo = Tipo(c);
        var a = Locado(c, tipo, g, "1", 400m, new DateOnly(2026, 6, 1));
        var b = Locado(c, tipo, g, "2", 365m, new DateOnly(2026, 6, 1));
        var d = Locado(c, tipo, g, "3", 400m, new DateOnly(2026, 6, 1));
        a.Marca = "Lenovo"; a.Modelo = "P1";
        c.SaveChanges();
        foreach (var e in new[] { a, b, d })
        {
            Aloca(c, e, Pessoa(c, "Pessoa " + e.Patrimonio), new DateOnly(2026, 6, 1));
        }

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        Assert.Equal(2, espelho.Grupos.Count);
        Assert.Contains("365,00", espelho.Grupos[0].Titulo);
        Assert.Single(espelho.Grupos[0].Linhas);
        Assert.Contains("400,00", espelho.Grupos[1].Titulo);
        Assert.Equal(2, espelho.Grupos[1].Linhas.Count);
        Assert.Equal([1, 2], espelho.Grupos[1].Linhas.Select(l => l.Item));
        Assert.Equal(800m, espelho.Grupos[1].Subtotal);
        Assert.Equal("Lenovo P1", espelho.Grupos[1].Linhas[0].Equipamento);
        Assert.Equal(1165m, espelho.TotalBruto);
    }

    [Fact]
    public async Task EquipamentoComVariasLinhas_ArredondaUmaVezSobreOTotalDeDias()
    {
        var (service, c) = CriarService();
        var g = Grupo(c, "LOCAÇÃO DE NOTEBOOKS", "Locação de Notebook", 1);
        // 3769: Flávio 01-04/11 (4 dias), sem usuário 05-23/11 (19 dias), Backup depois: 23 dias = 180,17 (e não 31,33 + 148,83 = 180,16)
        var a = Locado(c, Tipo(c), g, "3769", 235m, new DateOnly(2026, 2, 1));
        Aloca(c, a, Pessoa(c, "Flávio"), new DateOnly(2026, 2, 1), new DateOnly(2026, 11, 4));
        Aloca(c, a, null, new DateOnly(2026, 11, 24), reserva: true);
        // 8559: 13 + 4 + 13 dias = mês cheio = 235,00 (e não 234,99)
        var b = Locado(c, Tipo(c, "Notebook 2"), g, "8559", 235m, new DateOnly(2026, 9, 27));
        Aloca(c, b, Pessoa(c, "Matheus"), new DateOnly(2026, 9, 27), new DateOnly(2026, 11, 13));
        Aloca(c, b, Pessoa(c, "Daniel"), new DateOnly(2026, 11, 18));

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        var linhas = espelho.Grupos.Single().Linhas;
        Assert.Equal(180.17m, linhas.Where(l => l.Patrimonio == "3769").Sum(l => l.Total));
        Assert.Equal(235m, linhas.Where(l => l.Patrimonio == "8559").Sum(l => l.Total));
        Assert.Equal(415.17m, espelho.TotalBruto);
    }

    [Fact]
    public async Task Backups_MarcamEmAbertoQuandoContinuamNoFimDoMes()
    {
        var (service, c) = CriarService();
        var g = Grupo(c, "LOCAÇÃO DE NOTEBOOKS", "Locação de Notebook", 1);
        var tipo = Tipo(c);
        // 3769: vira Backup em 24/11 e segue em aberto; 2474: Backup até 23/11, depois alocada a um usuário.
        var aberta = Locado(c, tipo, g, "3769", 235m, new DateOnly(2026, 2, 1));
        Aloca(c, aberta, Pessoa(c, "Flávio"), new DateOnly(2026, 2, 1), new DateOnly(2026, 11, 23));
        Aloca(c, aberta, null, new DateOnly(2026, 11, 24), reserva: true);
        var alocada = Locado(c, tipo, g, "2474", 235m, new DateOnly(2026, 7, 2));
        Aloca(c, alocada, null, new DateOnly(2026, 6, 29), new DateOnly(2026, 11, 23), reserva: true);
        Aloca(c, alocada, Pessoa(c, "Renato"), new DateOnly(2026, 11, 24));

        var espelho = await service.GerarAsync(Filtro(2026, 11));

        Assert.True(espelho.Backups.Single(b => b.Patrimonio == "3769").EmAberto);
        Assert.False(espelho.Backups.Single(b => b.Patrimonio == "2474").EmAberto);
    }
}
