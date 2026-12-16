using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Exceptions;

namespace SoftwareLicense.Api.Services;

// Cadastros de apoio do espelho de medição de locação: grupos de cobrança e lançamentos avulsos (frete etc.).
public class LocacaoCadastrosService : ILocacaoCadastrosService
{
    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;

    public LocacaoCadastrosService(AppDbContext context, TimeProvider timeProvider)
    {
        _context = context;
        _timeProvider = timeProvider;
    }

    public async Task<List<GrupoLocacaoDto>> ListarGruposAsync()
    {
        var grupos = await _context.GruposLocacao.OrderBy(g => g.Ordem).ThenBy(g => g.Id).ToListAsync();
        var contagem = await _context.Equipamentos
            .Where(e => e.GrupoLocacaoId != null)
            .GroupBy(e => e.GrupoLocacaoId!.Value)
            .Select(g => new { Id = g.Key, Quantidade = g.Count() })
            .ToDictionaryAsync(g => g.Id, g => g.Quantidade);

        return grupos.Select(g => ParaDto(g, contagem.GetValueOrDefault(g.Id))).ToList();
    }

    public async Task<GrupoLocacaoDto> CriarGrupoAsync(SalvarGrupoLocacaoDto dto)
    {
        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var grupo = new GrupoLocacao
        {
            Titulo = dto.Titulo.Trim(),
            DescricaoLinha = dto.DescricaoLinha.Trim(),
            Ordem = dto.Ordem,
            DataCriacao = agora,
            DataAtualizacao = agora,
        };
        _context.GruposLocacao.Add(grupo);
        await _context.SaveChangesAsync();
        return ParaDto(grupo, 0);
    }

    public async Task<GrupoLocacaoDto> AtualizarGrupoAsync(int id, SalvarGrupoLocacaoDto dto)
    {
        var grupo = await _context.GruposLocacao.FindAsync(id) ?? throw new NotFoundException($"Grupo {id} não encontrado.");
        grupo.Titulo = dto.Titulo.Trim();
        grupo.DescricaoLinha = dto.DescricaoLinha.Trim();
        grupo.Ordem = dto.Ordem;
        grupo.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;
        await _context.SaveChangesAsync();
        var quantidade = await _context.Equipamentos.CountAsync(e => e.GrupoLocacaoId == id);
        return ParaDto(grupo, quantidade);
    }

    public async Task ExcluirGrupoAsync(int id)
    {
        var grupo = await _context.GruposLocacao.FindAsync(id) ?? throw new NotFoundException($"Grupo {id} não encontrado.");
        if (await _context.Equipamentos.AnyAsync(e => e.GrupoLocacaoId == id))
        {
            throw new BusinessRuleException("Há equipamentos neste grupo. Mude o grupo deles antes de excluir.");
        }

        _context.GruposLocacao.Remove(grupo);
        await _context.SaveChangesAsync();
    }

    public async Task<List<LocacaoLancamentoAvulsoDto>> ListarLancamentosAsync(int ano, int mes, string? fornecedorNome)
    {
        if (mes < 1 || mes > 12 || ano < 2000 || ano > 2100)
        {
            throw new BusinessRuleException("Mês ou ano inválido.");
        }

        var inicio = new DateOnly(ano, mes, 1);
        var fim = inicio.AddDays(DateTime.DaysInMonth(ano, mes) - 1);
        var query = _context.LocacaoLancamentosAvulsos.Where(l => l.Data >= inicio && l.Data <= fim);
        if (!string.IsNullOrWhiteSpace(fornecedorNome))
        {
            var minusculo = fornecedorNome.Trim().ToLower();
            query = query.Where(l => l.FornecedorNome.ToLower().Contains(minusculo));
        }

        return (await query.OrderBy(l => l.Data).ThenBy(l => l.Id).ToListAsync()).Select(ParaDto).ToList();
    }

    public async Task<LocacaoLancamentoAvulsoDto> CriarLancamentoAsync(SalvarLocacaoLancamentoAvulsoDto dto)
    {
        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var lancamento = new LocacaoLancamentoAvulso { DataCriacao = agora, DataAtualizacao = agora };
        Preencher(lancamento, dto);
        _context.LocacaoLancamentosAvulsos.Add(lancamento);
        await _context.SaveChangesAsync();
        return ParaDto(lancamento);
    }

    public async Task<LocacaoLancamentoAvulsoDto> AtualizarLancamentoAsync(int id, SalvarLocacaoLancamentoAvulsoDto dto)
    {
        var lancamento = await _context.LocacaoLancamentosAvulsos.FindAsync(id) ?? throw new NotFoundException($"Lançamento {id} não encontrado.");
        Preencher(lancamento, dto);
        lancamento.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;
        await _context.SaveChangesAsync();
        return ParaDto(lancamento);
    }

    public async Task ExcluirLancamentoAsync(int id)
    {
        var lancamento = await _context.LocacaoLancamentosAvulsos.FindAsync(id) ?? throw new NotFoundException($"Lançamento {id} não encontrado.");
        _context.LocacaoLancamentosAvulsos.Remove(lancamento);
        await _context.SaveChangesAsync();
    }

    private static void Preencher(LocacaoLancamentoAvulso lancamento, SalvarLocacaoLancamentoAvulsoDto dto)
    {
        lancamento.FornecedorNome = dto.FornecedorNome.Trim();
        lancamento.Data = dto.Data;
        lancamento.Descricao = dto.Descricao.Trim();
        lancamento.Valor = dto.Valor;
    }

    private static GrupoLocacaoDto ParaDto(GrupoLocacao g, int quantidade) => new()
    {
        Id = g.Id,
        Titulo = g.Titulo,
        DescricaoLinha = g.DescricaoLinha,
        Ordem = g.Ordem,
        QuantidadeEquipamentos = quantidade,
    };

    private static LocacaoLancamentoAvulsoDto ParaDto(LocacaoLancamentoAvulso l) => new()
    {
        Id = l.Id,
        FornecedorNome = l.FornecedorNome,
        Data = l.Data,
        Descricao = l.Descricao,
        Valor = l.Valor,
    };
}
