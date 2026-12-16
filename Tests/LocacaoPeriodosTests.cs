using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Services;
using Xunit;

namespace SoftwareLicense.Api.Tests;

public class LocacaoPeriodosTests
{
    private static EquipamentoAlocacao A(int id, DateOnly ini, DateOnly? fim, bool reserva = false) =>
        new() { Id = id, DataInicio = ini, DataFim = fim, Reserva = reserva, UsuarioId = reserva ? null : id };

    [Theory]
    [InlineData("2026-11-01", "2026-11-30", 30)]
    [InlineData("2026-10-01", "2026-10-31", 30)]
    [InlineData("2026-02-01", "2026-02-28", 30)]
    [InlineData("2026-11-24", "2026-11-30", 7)]
    [InlineData("2026-11-18", "2026-11-30", 13)]
    [InlineData("2026-11-10", "2026-11-30", 21)]
    [InlineData("2026-10-22", "2026-10-31", 9)]
    public void DiasComerciais(string ini, string fim, int esperado) =>
        Assert.Equal(esperado, LocacaoPeriodos.DiasComerciais(DateOnly.Parse(ini), DateOnly.Parse(fim)));

    [Fact]
    public void LacunaViraSemAlocacao_ReservaViraBackup()
    {
        var ini = new DateOnly(2026, 11, 1);
        var fim = new DateOnly(2026, 11, 30);
        var seg = LocacaoPeriodos.Segmentar(ini, fim, [
            A(1, new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 10)),
            A(2, new DateOnly(2026, 11, 20), null, reserva: true)]);

        Assert.Collection(seg,
            s => Assert.Equal(LocacaoSegmentoTipo.SemAlocacao, s.Tipo),
            s => Assert.Equal(LocacaoSegmentoTipo.Usuario, s.Tipo),
            s => Assert.Equal(LocacaoSegmentoTipo.SemAlocacao, s.Tipo),
            s => { Assert.Equal(LocacaoSegmentoTipo.Backup, s.Tipo); Assert.False(s.Cobrado); });
    }

    [Fact]
    public void SobreposicaoNoMesmoDia_AMaisRecenteVence()
    {
        var seg = LocacaoPeriodos.Segmentar(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), [
            A(1, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 10)),
            A(2, new DateOnly(2026, 11, 10), null)]);

        Assert.Equal(2, seg.Count);
        Assert.Equal(new DateOnly(2026, 11, 9), seg[0].Fim);
        Assert.Equal(new DateOnly(2026, 11, 10), seg[1].Inicio);
    }
}
