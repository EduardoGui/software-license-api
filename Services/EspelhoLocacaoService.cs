using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Exceptions;

namespace SoftwareLicense.Api.Services;

// Espelho de medição da locação de equipamentos (o relatório mensal enviado ao fornecedor).
// Regras: cobra do início da locação (romaneio) até o fim; deixa de cobrar nos períodos em Backup;
// proporcional pelo método do contrato (padrão: mês comercial de 30 dias).
public partial class EspelhoLocacaoService : IEspelhoLocacaoService
{
    private static readonly string[] MesesAbreviados = ["jan", "fev", "mar", "abr", "mai", "jun", "jul", "ago", "set", "out", "nov", "dez"];

    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;

    public EspelhoLocacaoService(AppDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<EspelhoLocacaoDto> GerarAsync(EspelhoLocacaoFiltroDto filtro)
    {
        if (filtro.Mes < 1 || filtro.Mes > 12)
        {
            throw new BusinessRuleException("Mês deve estar entre 1 e 12.");
        }

        if (filtro.Ano < 2000 || filtro.Ano > 2100)
        {
            throw new BusinessRuleException("Ano inválido.");
        }

        var metodo = string.IsNullOrWhiteSpace(filtro.Metodo) ? MetodoProRata.MesComercial30 : filtro.Metodo.Trim();
        if (metodo != MetodoProRata.MesComercial30 && metodo != MetodoProRata.DiasCorridos)
        {
            throw new BusinessRuleException("Método deve ser 'MesComercial30' ou 'DiasCorridos'.");
        }

        var inicioMes = new DateOnly(filtro.Ano, filtro.Mes, 1);
        var diasNoMes = DateTime.DaysInMonth(filtro.Ano, filtro.Mes);
        var fimMes = inicioMes.AddDays(diasNoMes - 1);
        var comercial = metodo == MetodoProRata.MesComercial30;
        var diasBase = comercial ? 30 : diasNoMes;
        // No mês comercial o período do espelho termina no dia 30 (em meses de 31 dias).
        var periodoFim = comercial && diasNoMes > 30 ? inicioMes.AddDays(29) : fimMes;
        var fornecedorFiltro = filtro.FornecedorNome?.Trim();

        var avisos = new List<string>();

        var baseQuery = _context.Equipamentos
            .Where(e => e.Origem == EquipamentoOrigem.Locado && e.ValorMensal != null && e.ValorMensal > 0m);
        if (!string.IsNullOrWhiteSpace(fornecedorFiltro))
        {
            var minusculo = fornecedorFiltro.ToLower();
            baseQuery = baseQuery.Where(e => e.FornecedorNome != null && e.FornecedorNome.ToLower().Contains(minusculo));
        }

        var semInicio = await baseQuery
            .Where(e => e.DataInicioContrato == null && e.Status != EquipamentoStatus.Baixado)
            .Include(e => e.TipoEquipamento)
            .ToListAsync();
        foreach (var e in semInicio)
        {
            avisos.Add($"{Rotulo(e)} está sem data de envio (início da locação) e ficou fora do espelho.");
        }

        var equipamentos = await baseQuery
            .Where(e => e.DataInicioContrato != null && e.DataInicioContrato <= fimMes)
            .Where(e => e.DataFimContrato == null || e.DataFimContrato >= inicioMes)
            .Include(e => e.TipoEquipamento)
            .Include(e => e.GrupoLocacao)
            .ToListAsync();

        var ids = equipamentos.Select(e => e.Id).ToList();
        var alocacoes = await _context.EquipamentoAlocacoes
            .Include(a => a.Usuario)
            .Where(a => ids.Contains(a.EquipamentoId) && a.DataInicio <= fimMes && (a.DataFim == null || a.DataFim >= inicioMes))
            .ToListAsync();
        var alocacoesPorEquipamento = alocacoes.ToLookup(a => a.EquipamentoId);

        var rascunhos = new List<Rascunho>();
        var backups = new List<(Equipamento Equipamento, DateOnly Inicio, DateOnly Fim)>();

        foreach (var equipamento in equipamentos)
        {
            var inicioJanela = equipamento.DataInicioContrato!.Value > inicioMes ? equipamento.DataInicioContrato.Value : inicioMes;
            var fimJanela = equipamento.DataFimContrato is not null && equipamento.DataFimContrato.Value < fimMes
                ? equipamento.DataFimContrato.Value
                : fimMes;
            if (inicioJanela > fimJanela)
            {
                continue;
            }

            foreach (var segmento in LocacaoPeriodos.Segmentar(inicioJanela, fimJanela, alocacoesPorEquipamento[equipamento.Id]))
            {
                if (!segmento.Cobrado)
                {
                    backups.Add((equipamento, segmento.Inicio, segmento.Fim));
                    continue;
                }

                if (segmento.Tipo == LocacaoSegmentoTipo.SemAlocacao)
                {
                    avisos.Add($"{Rotulo(equipamento)} está sem usuário e fora do Backup de {segmento.Inicio:dd/MM} a {segmento.Fim:dd/MM}: está sendo cobrado.");
                }

                rascunhos.Add(new Rascunho(equipamento, segmento));
            }
        }

        var nomesCurtos = MontarNomesCurtos(rascunhos.Where(r => r.Segmento.UsuarioId is not null)
            .Select(r => (r.Segmento.UsuarioId!.Value, r.Segmento.UsuarioNome ?? string.Empty)));

        // Cada grupo é subdividido por valor mensal (ex.: notebooks de 365 separados dos de 400).
        // O valor só entra no título quando o grupo tem mais de um valor.
        var valoresPorGrupo = rascunhos
            .GroupBy(r => ChaveGrupo(r.Equipamento))
            .ToDictionary(g => g.Key, g => g.Select(r => r.Equipamento.ValorMensal ?? 0m).Distinct().Count());

        var gruposDto = new List<(int Ordem, EspelhoLocacaoGrupoDto Grupo)>();
        foreach (var porGrupo in rascunhos
            .GroupBy(r => (Chave: ChaveGrupo(r.Equipamento), Valor: r.Equipamento.ValorMensal ?? 0m))
            .OrderBy(g => g.Key.Chave.Ordem).ThenBy(g => g.Key.Chave.Titulo).ThenBy(g => g.Key.Valor))
        {
            var titulo = valoresPorGrupo[porGrupo.Key.Chave] > 1
                ? $"{porGrupo.Key.Chave.Titulo} — R$ {porGrupo.Key.Valor.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"))}/mês"
                : porGrupo.Key.Chave.Titulo;
            var grupo = new EspelhoLocacaoGrupoDto { Titulo = titulo };
            var item = 1;
            foreach (var r in porGrupo
                .OrderBy(r => r.Equipamento.DataInicioContrato)
                .ThenBy(r => NumeroOrdenavel(r.Equipamento.Patrimonio))
                .ThenBy(r => r.Segmento.Inicio))
            {
                var dias = comercial
                    ? LocacaoPeriodos.DiasComerciais(r.Segmento.Inicio, r.Segmento.Fim)
                    : LocacaoPeriodos.DiasCorridos(r.Segmento.Inicio, r.Segmento.Fim);
                dias = Math.Min(dias, diasBase);
                var valorMensal = r.Equipamento.ValorMensal ?? 0m;
                var total = dias == diasBase
                    ? valorMensal
                    : Math.Round(valorMensal * dias / diasBase, 2, MidpointRounding.AwayFromZero);

                grupo.Linhas.Add(new EspelhoLocacaoLinhaDto
                {
                    Item = item++,
                    EquipamentoId = r.Equipamento.Id,
                    Descricao = porGrupo.Key.Chave.DescricaoLinha,
                    Equipamento = DescreverEquipamento(r.Equipamento),
                    Responsavel = r.Segmento.UsuarioId is { } uid ? nomesCurtos[uid] : "-",
                    ResponsavelNome = r.Segmento.UsuarioNome,
                    SemUsuario = r.Segmento.UsuarioId is null,
                    Patrimonio = FormatarPatrimonio(r.Equipamento.Patrimonio),
                    Mobilizacao = r.Equipamento.DataInicioContrato,
                    Desmobilizacao = r.Equipamento.DataFimContrato,
                    Inicio = r.Segmento.Inicio > periodoFim ? periodoFim : r.Segmento.Inicio,
                    Fim = r.Segmento.Fim > periodoFim ? periodoFim : r.Segmento.Fim,
                    Quantidade = dias,
                    ValorMensal = valorMensal,
                    ValorUnitario = Math.Round(valorMensal / diasBase, 2, MidpointRounding.AwayFromZero),
                    Total = total,
                });
            }

            AjustarArredondamento(grupo.Linhas, diasBase);
            grupo.Subtotal = grupo.Linhas.Sum(l => l.Total);
            gruposDto.Add((porGrupo.Key.Chave.Ordem, grupo));
        }

        var semGrupo = equipamentos.Count(e => e.GrupoLocacaoId is null);
        if (semGrupo > 0)
        {
            avisos.Add($"{semGrupo} equipamento(s) sem grupo de locação: aparecem agrupados só pelo tipo.");
        }

        foreach (var r in rascunhos.Where(r => string.IsNullOrWhiteSpace(r.Equipamento.Patrimonio)).Select(r => r.Equipamento).DistinctBy(e => e.Id))
        {
            avisos.Add($"Equipamento {r.Id} ({r.TipoEquipamento.Nome}) está sem patrimônio.");
        }

        var avulsosQuery = _context.LocacaoLancamentosAvulsos.Where(l => l.Data >= inicioMes && l.Data <= fimMes);
        if (!string.IsNullOrWhiteSpace(fornecedorFiltro))
        {
            var minusculo = fornecedorFiltro.ToLower();
            avulsosQuery = avulsosQuery.Where(l => l.FornecedorNome.ToLower().Contains(minusculo));
        }

        var avulsos = (await avulsosQuery.ToListAsync())
            .OrderBy(l => l.Data).ThenBy(l => l.Id)
            .Select((l, i) => new EspelhoLocacaoAvulsoDto { Item = i + 1, Id = l.Id, Data = l.Data, Descricao = l.Descricao, Valor = l.Valor })
            .ToList();

        var backupsDto = backups
            .OrderBy(b => NumeroOrdenavel(b.Equipamento.Patrimonio)).ThenBy(b => b.Inicio)
            .Select((b, i) => new EspelhoLocacaoBackupDto
            {
                Item = i + 1,
                EquipamentoId = b.Equipamento.Id,
                Descricao = ChaveGrupo(b.Equipamento).DescricaoLinha,
                Patrimonio = FormatarPatrimonio(b.Equipamento.Patrimonio),
                Inicio = b.Inicio > periodoFim ? periodoFim : b.Inicio,
                Fim = b.Fim > periodoFim ? periodoFim : b.Fim,
                EmAberto = b.Fim >= fimMes,
            })
            .ToList();

        var fornecedores = equipamentos.Select(e => e.FornecedorNome).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var subcontratado = !string.IsNullOrWhiteSpace(fornecedorFiltro) ? fornecedorFiltro
            : fornecedores.Count == 1 ? fornecedores[0]! : "TODOS";

        var totalAvulsos = avulsos.Sum(a => a.Valor);
        var gruposOrdenados = gruposDto.Select(g => g.Grupo).ToList();

        return new EspelhoLocacaoDto
        {
            Ano = filtro.Ano,
            Mes = filtro.Mes,
            Subcontratado = subcontratado.ToUpperInvariant(),
            NumeroBm = FormatarNumeroBm(filtro.NumeroBm),
            DataEmissao = filtro.DataEmissao ?? DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime),
            PeriodoInicio = inicioMes,
            PeriodoFim = periodoFim,
            Metodo = metodo,
            DiasBase = diasBase,
            Grupos = gruposOrdenados,
            Avulsos = avulsos,
            TotalAvulsos = totalAvulsos,
            TotalBruto = gruposOrdenados.Sum(g => g.Subtotal) + totalAvulsos,
            Backups = backupsDto,
            Avisos = avisos,
        };
    }

    private record Rascunho(Equipamento Equipamento, LocacaoSegmento Segmento);

    // Equipamento com várias linhas no mês (troca de usuário, lacunas): arredonda uma vez só,
    // sobre o total de dias, e joga a diferença de centavos na última linha — evita 235,00 virar 234,99.
    private static void AjustarArredondamento(List<EspelhoLocacaoLinhaDto> linhas, int diasBase)
    {
        foreach (var porEquipamento in linhas.GroupBy(l => l.EquipamentoId).Where(g => g.Count() > 1))
        {
            var valorMensal = porEquipamento.First().ValorMensal;
            var dias = Math.Min(porEquipamento.Sum(l => l.Quantidade), diasBase);
            var alvo = dias >= diasBase
                ? valorMensal
                : Math.Round(valorMensal * dias / diasBase, 2, MidpointRounding.AwayFromZero);
            var diferenca = alvo - porEquipamento.Sum(l => l.Total);
            if (diferenca != 0m)
            {
                porEquipamento.OrderBy(l => l.Fim).Last().Total += diferenca;
            }
        }
    }

    private static (int Ordem, string Titulo, string DescricaoLinha) ChaveGrupo(Equipamento e)
    {
        if (e.GrupoLocacao is not null)
        {
            return (e.GrupoLocacao.Ordem, e.GrupoLocacao.Titulo, e.GrupoLocacao.DescricaoLinha);
        }

        var tipo = e.TipoEquipamento.Nome;
        return (10_000 + e.TipoEquipamentoId, $"LOCAÇÃO DE {tipo.ToUpperInvariant()}", $"Locação de {tipo}");
    }

    private static string DescreverEquipamento(Equipamento e)
    {
        var partes = new[] { e.Marca, e.Modelo }.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim());
        var texto = string.Join(' ', partes);
        return texto.Length > 0 ? texto : e.TipoEquipamento.Nome;
    }

    private static string Rotulo(Equipamento e)
    {
        var patrimonio = FormatarPatrimonio(e.Patrimonio);
        return patrimonio is null ? $"{e.TipoEquipamento.Nome} (id {e.Id})" : $"{e.TipoEquipamento.Nome} {patrimonio}";
    }

    // "002206" -> "2206": o espelho usa o número sem zeros à esquerda.
    private static string? FormatarPatrimonio(string? patrimonio)
    {
        if (string.IsNullOrWhiteSpace(patrimonio))
        {
            return null;
        }

        var texto = patrimonio.Trim();
        return texto.All(char.IsDigit) ? texto.TrimStart('0').PadLeft(1, '0') : texto;
    }

    private static long NumeroOrdenavel(string? patrimonio)
    {
        var formatado = FormatarPatrimonio(patrimonio);
        return formatado is not null && long.TryParse(formatado, out var n) ? n : long.MaxValue;
    }

    private static string? FormatarNumeroBm(string? numero)
    {
        if (string.IsNullOrWhiteSpace(numero))
        {
            return null;
        }

        return int.TryParse(numero.Trim(), out var n) ? n.ToString("D3", CultureInfo.InvariantCulture) : numero.Trim();
    }

    // Primeiro nome; quando dois usuários têm o mesmo primeiro nome, acrescenta a inicial do último sobrenome.
    private static Dictionary<int, string> MontarNomesCurtos(IEnumerable<(int UsuarioId, string Nome)> usuarios)
    {
        var distintos = usuarios.GroupBy(u => u.UsuarioId).Select(g => g.First()).ToList();
        var primeiroNome = distintos.ToDictionary(u => u.UsuarioId, u => u.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? u.Nome);
        var repetidos = primeiroNome.GroupBy(p => p.Value, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return distintos.ToDictionary(u => u.UsuarioId, u =>
        {
            var primeiro = primeiroNome[u.UsuarioId];
            if (!repetidos.Contains(primeiro))
            {
                return primeiro;
            }

            var partes = u.Nome.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return partes.Length > 1 ? $"{primeiro} {char.ToUpperInvariant(partes[^1][0])}" : primeiro;
        });
    }

    internal static string FormatarMobilizacao(DateOnly? data, int anoReferencia)
    {
        if (data is null)
        {
            return "N/A";
        }

        var texto = $"{data.Value.Day:D2}/{MesesAbreviados[data.Value.Month - 1]}";
        return data.Value.Year == anoReferencia ? texto : $"{texto}/{data.Value.Year % 100:D2}";
    }
}
