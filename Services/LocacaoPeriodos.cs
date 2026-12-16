using SoftwareLicense.Api.Entities;

namespace SoftwareLicense.Api.Services;

public enum LocacaoSegmentoTipo
{
    // Com um usuário: cobrado.
    Usuario,
    // Sem alocação nenhuma: cobrado, mas sinalizado (precisa de usuário ou de Backup).
    SemAlocacao,
    // Reserva ("Backup"): não cobrado.
    Backup,
}

public record LocacaoSegmento(DateOnly Inicio, DateOnly Fim, LocacaoSegmentoTipo Tipo, int? UsuarioId, string? UsuarioNome)
{
    public bool Cobrado => Tipo != LocacaoSegmentoTipo.Backup;
}

public static class LocacaoPeriodos
{
    // Divide a janela [inicio, fim] do equipamento em trechos: com usuário, sem alocação e em Backup.
    // Quando duas alocações se sobrepõem (ex.: encerrou uma e alocou outra no mesmo dia), a mais recente vence o dia.
    public static List<LocacaoSegmento> Segmentar(DateOnly inicio, DateOnly fim, IEnumerable<EquipamentoAlocacao> alocacoes)
    {
        var ordenadas = alocacoes.OrderBy(a => a.DataInicio).ThenBy(a => a.Id).ToList();
        var resultado = new List<LocacaoSegmento>();
        var cursor = inicio;

        for (var i = 0; i < ordenadas.Count; i++)
        {
            var alocacao = ordenadas[i];
            var fimEfetivo = alocacao.DataFim ?? DateOnly.MaxValue;
            if (i + 1 < ordenadas.Count)
            {
                var proximoInicio = ordenadas[i + 1].DataInicio;
                if (proximoInicio <= fimEfetivo)
                {
                    fimEfetivo = proximoInicio.AddDays(-1);
                }
            }

            var de = alocacao.DataInicio > cursor ? alocacao.DataInicio : cursor;
            var ate = fimEfetivo < fim ? fimEfetivo : fim;
            if (de > ate)
            {
                continue;
            }

            if (de > cursor)
            {
                resultado.Add(new LocacaoSegmento(cursor, de.AddDays(-1), LocacaoSegmentoTipo.SemAlocacao, null, null));
            }

            resultado.Add(alocacao.Reserva
                ? new LocacaoSegmento(de, ate, LocacaoSegmentoTipo.Backup, null, null)
                : new LocacaoSegmento(de, ate, LocacaoSegmentoTipo.Usuario, alocacao.UsuarioId, alocacao.Usuario?.Nome));
            cursor = ate.AddDays(1);
        }

        if (cursor <= fim)
        {
            resultado.Add(new LocacaoSegmento(cursor, fim, LocacaoSegmentoTipo.SemAlocacao, null, null));
        }

        return resultado;
    }

    // Dia do mês no calendário comercial de 30 dias: o último dia do mês (28, 29, 30 ou 31) vale 30.
    private static int DiaComercial(DateOnly data)
    {
        var ultimoDia = DateTime.DaysInMonth(data.Year, data.Month);
        return data.Day == ultimoDia ? 30 : Math.Min(data.Day, 30);
    }

    public static int DiasComerciais(DateOnly inicio, DateOnly fim)
    {
        return Math.Max(0, DiaComercial(fim) - DiaComercial(inicio) + 1);
    }

    public static int DiasCorridos(DateOnly inicio, DateOnly fim) => Math.Max(0, fim.DayNumber - inicio.DayNumber + 1);
}
