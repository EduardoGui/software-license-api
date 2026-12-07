using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Exceptions;

namespace SoftwareLicense.Api.Services;

public class UnidadeOrcamentariaService : IUnidadeOrcamentariaService
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<UnidadeOrcamentariaService> _logger;

    public UnidadeOrcamentariaService(AppDbContext context, TimeProvider timeProvider, ILogger<UnidadeOrcamentariaService> logger)
    {
        _context = context;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<List<UnidadeOrcamentariaDto>> GetAllAsync(UnidadeOrcamentariaFiltroDto filtro)
    {
        var query = MontarConsultaBase();

        if (filtro.SetorId is not null)
        {
            query = query.Where(u => u.SetorId == filtro.SetorId);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Codigo))
        {
            query = query.Where(u => EF.Functions.ILike(u.Codigo, $"%{filtro.Codigo}%"));
        }

        if (filtro.Ativa is not null)
        {
            query = query.Where(u => u.Ativa == filtro.Ativa);
        }

        var unidades = await query.OrderBy(u => u.Setor.Nome).ThenBy(u => u.Codigo).ToListAsync();

        // Descrição e Apropriação: ignoram maiúsculas/acentos e aceitam * como curinga (ex.: *salário* ou sal*rio).
        // A lista é pequena, então o filtro é feito em memória (o ILIKE do banco é sensível a acento).
        if (!string.IsNullOrWhiteSpace(filtro.Descricao))
        {
            unidades = unidades.Where(u => Corresponde(u.Descricao, filtro.Descricao)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(filtro.Apropriacao))
        {
            unidades = unidades.Where(u => Corresponde(u.Apropriacao, filtro.Apropriacao)).ToList();
        }

        if (!string.IsNullOrWhiteSpace(filtro.Tipo))
        {
            var tipo = Normalizar(filtro.Tipo.Trim());
            unidades = unidades.Where(u => u.Tipo is not null && Normalizar(u.Tipo) == tipo).ToList();
        }

        if (!string.IsNullOrWhiteSpace(filtro.Uau))
        {
            unidades = unidades.Where(u => Corresponde(u.InsumoUau, filtro.Uau) || Corresponde(u.ObraUau, filtro.Uau)).ToList();
        }

        return unidades.Select(ParaDto).ToList();
    }

    private static bool Corresponde(string? valor, string busca)
    {
        if (valor is null)
        {
            return false;
        }

        var texto = Normalizar(valor);
        var posicao = 0;

        foreach (var parte in busca.Split('*', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var indice = texto.IndexOf(Normalizar(parte), posicao, StringComparison.Ordinal);
            if (indice < 0)
            {
                return false;
            }

            posicao = indice + parte.Length;
        }

        return true;
    }

    private static string Normalizar(string valor) => new string(valor
        .Normalize(System.Text.NormalizationForm.FormD)
        .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
        .ToArray()).ToUpperInvariant();

    // UAs ativas já usadas em rateios com o fornecedor (BM do contrato dele, OC, despesa avulsa e NF de entrada),
    // das mais usadas / recentes para as menos, para facilitar a escolha da UA.
    public async Task<List<UnidadeOrcamentariaUsadaDto>> ListarUsadasPorFornecedorAsync(int fornecedorId)
    {
        var usos = new List<(int UaId, DateTime Data)>();

        usos.AddRange((await _context.MedicaoBmItemRateiosUa
                .Where(r => r.MedicaoBmItem.MedicaoBm.Contrato.FornecedorId == fornecedorId)
                .Select(r => new { r.UnidadeOrcamentariaId, r.DataCriacao }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.DataCriacao)));

        usos.AddRange((await _context.OrdemCompraItemRateiosUa
                .Where(r => r.OrdemCompraItem.OrdemCompra.FornecedorId == fornecedorId)
                .Select(r => new { r.UnidadeOrcamentariaId, r.DataCriacao }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.DataCriacao)));

        usos.AddRange((await _context.DespesaAvulsaRateiosUa
                .Where(r => r.DespesaAvulsa.FornecedorId == fornecedorId)
                .Select(r => new { r.UnidadeOrcamentariaId, r.DataCriacao }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.DataCriacao)));

        usos.AddRange((await _context.NotaFiscalItemRateiosUa
                .Where(r => r.NotaFiscalItem.NotaFiscalEntrada.FornecedorId == fornecedorId)
                .Select(r => new { r.UnidadeOrcamentariaId, r.DataCriacao }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.DataCriacao)));

        var agrupado = usos
            .GroupBy(u => u.UaId)
            .Select(g => new { UaId = g.Key, Usos = g.Count(), Ultimo = g.Max(x => x.Data) })
            .ToList();

        var ids = agrupado.Select(a => a.UaId).ToList();
        var unidades = await _context.UnidadesOrcamentarias
            .Where(u => ids.Contains(u.Id) && u.Ativa)
            .ToDictionaryAsync(u => u.Id);

        return agrupado
            .Where(a => unidades.ContainsKey(a.UaId))
            .OrderByDescending(a => a.Usos).ThenByDescending(a => a.Ultimo)
            .Select(a => new UnidadeOrcamentariaUsadaDto
            {
                Id = a.UaId,
                Codigo = unidades[a.UaId].Codigo,
                Descricao = unidades[a.UaId].Descricao,
                Usos = a.Usos,
                UltimoUso = a.Ultimo,
            })
            .ToList();
    }

    // Descrições já lançadas (item de BM, item de OC e despesa avulsa) com a UA escolhida para cada uma. Alimenta a
    // busca inteligente de UA no front: lançamentos parecidos com o que o usuário descreveu apontam para a UA provável.
    // Só UAs ativas; lançamentos com a mesma descrição e UA viram uma linha com a contagem de usos.
    public async Task<List<UnidadeOrcamentariaHistoricoDto>> ListarHistoricoDescricoesAsync()
    {
        var linhas = new List<(int UaId, string Codigo, string Descricao, string Origem, string? Fornecedor, DateTime Data)>();

        linhas.AddRange((await _context.MedicaoBmItemRateiosUa
                .Where(r => r.UnidadeOrcamentaria.Ativa)
                .Select(r => new
                {
                    r.UnidadeOrcamentariaId,
                    r.UnidadeOrcamentaria.Codigo,
                    Descricao = r.MedicaoBmItem.DescricaoNoMomento,
                    Fornecedor = r.MedicaoBmItem.MedicaoBm.Contrato.Fornecedor.Nome,
                    r.DataCriacao,
                }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.Codigo, x.Descricao, "Medicao", (string?)x.Fornecedor, x.DataCriacao)));

        linhas.AddRange((await _context.OrdemCompraItemRateiosUa
                .Where(r => r.UnidadeOrcamentaria.Ativa)
                .Select(r => new
                {
                    r.UnidadeOrcamentariaId,
                    r.UnidadeOrcamentaria.Codigo,
                    r.OrdemCompraItem.Descricao,
                    Fornecedor = r.OrdemCompraItem.OrdemCompra.Fornecedor.Nome,
                    r.DataCriacao,
                }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.Codigo, x.Descricao, "OrdemCompra", (string?)x.Fornecedor, x.DataCriacao)));

        linhas.AddRange((await _context.DespesaAvulsaRateiosUa
                .Where(r => r.UnidadeOrcamentaria.Ativa)
                .Select(r => new
                {
                    r.UnidadeOrcamentariaId,
                    r.UnidadeOrcamentaria.Codigo,
                    r.DespesaAvulsa.Descricao,
                    Fornecedor = r.DespesaAvulsa.Fornecedor.Nome,
                    r.DataCriacao,
                }).ToListAsync())
            .Select(x => (x.UnidadeOrcamentariaId, x.Codigo, x.Descricao, "DespesaAvulsa", (string?)x.Fornecedor, x.DataCriacao)));

        return linhas
            .Where(l => !string.IsNullOrWhiteSpace(l.Descricao))
            .GroupBy(l => (l.UaId, Chave: Normalizar(l.Descricao.Trim())))
            .Select(g =>
            {
                var maisRecente = g.OrderByDescending(x => x.Data).First();
                return new UnidadeOrcamentariaHistoricoDto
                {
                    UnidadeOrcamentariaId = g.Key.UaId,
                    Codigo = maisRecente.Codigo,
                    Descricao = maisRecente.Descricao.Trim(),
                    Origem = maisRecente.Origem,
                    FornecedorNome = maisRecente.Fornecedor,
                    Usos = g.Count(),
                    UltimoUso = maisRecente.Data,
                };
            })
            .OrderByDescending(h => h.UltimoUso)
            .ToList();
    }

    public async Task<UnidadeOrcamentariaDto> GetByIdAsync(int id)
    {
        var unidade = await BuscarOuFalhar(id);
        return ParaDto(unidade);
    }

    public async Task<UnidadeOrcamentariaDto> CreateAsync(CreateUnidadeOrcamentariaDto dto)
    {
        await ValidarSetorExiste(dto.SetorId);
        await ValidarCodigoUnico(dto.Codigo, unidadeIdAtual: null);
        var tipo = NormalizarTipo(dto.Tipo);

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var unidade = new UnidadeOrcamentaria
        {
            SetorId = dto.SetorId,
            Codigo = dto.Codigo.Trim(),
            Descricao = dto.Descricao.Trim(),
            Apropriacao = string.IsNullOrWhiteSpace(dto.Apropriacao) ? null : dto.Apropriacao.Trim(),
            Tipo = tipo,
            InsumoUau = NormalizarLinhas(dto.InsumoUau),
            ObraUau = NormalizarLinhas(dto.ObraUau),
            Ativa = dto.Ativa,
            DataCriacao = agora,
            DataAtualizacao = agora,
        };

        _context.UnidadesOrcamentarias.Add(unidade);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Unidade Orçamentária {UnidadeOrcamentariaId} criada", unidade.Id);

        return ParaDto(await BuscarOuFalhar(unidade.Id));
    }

    public async Task<UnidadeOrcamentariaDto> UpdateAsync(int id, UpdateUnidadeOrcamentariaDto dto)
    {
        var unidade = await BuscarOuFalhar(id);

        await ValidarSetorExiste(dto.SetorId);
        await ValidarCodigoUnico(dto.Codigo, unidadeIdAtual: id);
        var tipo = NormalizarTipo(dto.Tipo);

        unidade.SetorId = dto.SetorId;
        unidade.Codigo = dto.Codigo.Trim();
        unidade.Descricao = dto.Descricao.Trim();
        unidade.Apropriacao = string.IsNullOrWhiteSpace(dto.Apropriacao) ? null : dto.Apropriacao.Trim();
        unidade.Tipo = tipo;
        unidade.InsumoUau = NormalizarLinhas(dto.InsumoUau);
        unidade.ObraUau = NormalizarLinhas(dto.ObraUau);
        unidade.Ativa = dto.Ativa;
        unidade.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Unidade Orçamentária {UnidadeOrcamentariaId} atualizada", unidade.Id);

        return ParaDto(await BuscarOuFalhar(id));
    }

    private IQueryable<UnidadeOrcamentaria> MontarConsultaBase() => _context.UnidadesOrcamentarias.Include(u => u.Setor).AsQueryable();

    private async Task<UnidadeOrcamentaria> BuscarOuFalhar(int id)
    {
        var unidade = await MontarConsultaBase().FirstOrDefaultAsync(u => u.Id == id);
        if (unidade is null)
        {
            throw new NotFoundException($"Unidade Orçamentária {id} não encontrada.");
        }

        return unidade;
    }

    private async Task ValidarSetorExiste(int setorId)
    {
        var existe = await _context.Setores.AnyAsync(s => s.Id == setorId);
        if (!existe)
        {
            throw new NotFoundException($"Setor {setorId} não encontrado.");
        }
    }

    private async Task ValidarCodigoUnico(string codigo, int? unidadeIdAtual)
    {
        var codigoNormalizado = codigo.Trim();
        var existe = await _context.UnidadesOrcamentarias
            .AnyAsync(u => u.Codigo == codigoNormalizado && u.Id != unidadeIdAtual);

        if (existe)
        {
            throw new BusinessRuleException("Já existe uma Unidade Orçamentária cadastrada com este código.");
        }
    }

    private static readonly string[] TiposValidos = ["INDIRETO", "INSTITUCIONAL"];

    private static string? NormalizarTipo(string? tipo)
    {
        if (string.IsNullOrWhiteSpace(tipo))
        {
            return null;
        }

        var valor = tipo.Trim().ToUpperInvariant();
        if (!TiposValidos.Contains(valor))
        {
            throw new BusinessRuleException("Tipo inválido. Use INDIRETO ou INSTITUCIONAL.");
        }

        return valor;
    }

    // Um código por linha: tira espaços, linhas vazias e converte quebra de linha do Windows (vinda de planilha).
    private static string? NormalizarLinhas(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return null;
        }

        var linhas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return linhas.Length == 0 ? null : string.Join('\n', linhas);
    }

    // "GERÊNCIA DE ENGENHARIA - ENGENHARIA" -> ("GERÊNCIA DE ENGENHARIA", "ENGENHARIA"); sem " - ", Gerência = Setor.
    private static (string Gerencia, string Setor) SepararSetor(string setorNome)
    {
        var indice = setorNome.IndexOf(" - ", StringComparison.Ordinal);
        return indice < 0
            ? (setorNome, setorNome)
            : (setorNome[..indice].Trim(), setorNome[(indice + 3)..].Trim());
    }

    private static UnidadeOrcamentariaDto ParaDto(UnidadeOrcamentaria u)
    {
        var (gerencia, setor) = SepararSetor(u.Setor.Nome);
        return new()
        {
            Id = u.Id,
            SetorId = u.SetorId,
            SetorNome = u.Setor.Nome,
            Gerencia = gerencia,
            Setor = setor,
            Tipo = u.Tipo,
            InsumoUau = u.InsumoUau,
            ObraUau = u.ObraUau,
            Codigo = u.Codigo,
            Descricao = u.Descricao,
            Apropriacao = u.Apropriacao,
            Ativa = u.Ativa,
            DataCriacao = u.DataCriacao,
            DataAtualizacao = u.DataAtualizacao,
        };
    }
}
