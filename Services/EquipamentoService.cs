using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Exceptions;

namespace SoftwareLicense.Api.Services;

public class EquipamentoService : IEquipamentoService
{
    private static readonly HashSet<string> StatusEditaveis = [EquipamentoStatus.Disponivel, EquipamentoStatus.Manutencao];

    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<EquipamentoService> _logger;

    public EquipamentoService(AppDbContext context, TimeProvider timeProvider, ILogger<EquipamentoService> logger)
    {
        _context = context;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<List<EquipamentoDto>> GetAllAsync(EquipamentoFiltroDto filtro)
    {
        var query = _context.Equipamentos
            .Include(e => e.TipoEquipamento)
            .Include(e => e.GrupoLocacao)
            .Include(e => e.NotaFiscalItem)
            .ThenInclude(i => i!.NotaFiscalEntrada)
            .AsQueryable();

        if (filtro.TipoEquipamentoId is not null)
        {
            query = query.Where(e => e.TipoEquipamentoId == filtro.TipoEquipamentoId);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Origem))
        {
            query = query.Where(e => e.Origem == filtro.Origem);
        }

        if (filtro.NotaFiscalEntradaId is not null)
        {
            query = query.Where(e => e.NotaFiscalItem != null && e.NotaFiscalItem.NotaFiscalEntradaId == filtro.NotaFiscalEntradaId);
        }

        if (filtro.DataChegadaInicio is not null)
        {
            query = query.Where(e => e.NotaFiscalItem != null && e.NotaFiscalItem.NotaFiscalEntrada.DataEntrada >= filtro.DataChegadaInicio);
        }

        if (filtro.DataChegadaFim is not null)
        {
            query = query.Where(e => e.NotaFiscalItem != null && e.NotaFiscalItem.NotaFiscalEntrada.DataEntrada <= filtro.DataChegadaFim);
        }

        var equipamentos = await query.OrderBy(e => e.TipoEquipamento.Nome).ThenBy(e => e.Id).ToListAsync();
        var alocacaoAtivaPorEquipamento = await BuscarAlocacoesAtivasAsync(equipamentos.Select(e => e.Id));

        var dtos = equipamentos.Select(e => ParaDto(e, alocacaoAtivaPorEquipamento.GetValueOrDefault(e.Id))).AsEnumerable();

        if (!string.IsNullOrWhiteSpace(filtro.Status))
        {
            dtos = dtos.Where(d => string.Equals(d.Status, filtro.Status, StringComparison.OrdinalIgnoreCase));
        }

        if (filtro.UsuarioId is not null)
        {
            dtos = dtos.Where(d => d.UsuarioAtualId == filtro.UsuarioId);
        }

        return dtos.ToList();
    }

    public async Task<EquipamentoDto> GetByIdAsync(int id)
    {
        var equipamento = await BuscarOuFalhar(id);
        var alocacaoAtiva = (await BuscarAlocacoesAtivasAsync([id])).GetValueOrDefault(id);
        return ParaDto(equipamento, alocacaoAtiva);
    }

    public async Task<EquipamentoDto> UpdateAsync(int id, UpdateEquipamentoDto dto)
    {
        var equipamento = await BuscarOuFalhar(id);

        var status = dto.Status.Trim();
        if (!StatusEditaveis.Contains(status))
        {
            throw new BusinessRuleException("Status deve ser 'Disponivel' ou 'Manutencao'.");
        }

        equipamento.Marca = dto.Marca;
        equipamento.Modelo = dto.Modelo;
        equipamento.NumeroSerie = dto.NumeroSerie;
        equipamento.Patrimonio = dto.Patrimonio;
        equipamento.FornecedorNome = dto.FornecedorNome;
        // Locado sempre grava um número, nunca null - ver NotaFiscalEntradaService.AdicionarItemAsync.
        equipamento.ValorMensal = equipamento.Origem == EquipamentoOrigem.Locado ? dto.ValorMensal ?? 0m : null;
        if (equipamento.Origem == EquipamentoOrigem.Locado)
        {
            if (dto.DataInicioContrato is not null && dto.DataFimContrato is not null && dto.DataFimContrato < dto.DataInicioContrato)
            {
                throw new BusinessRuleException("O fim da locação não pode ser anterior ao início.");
            }

            // Início da locação = data de envio do romaneio do fornecedor (é daqui que a cobrança começa).
            equipamento.DataInicioContrato = dto.DataInicioContrato ?? equipamento.DataInicioContrato;
            equipamento.NumeroRomaneio = string.IsNullOrWhiteSpace(dto.NumeroRomaneio) ? null : dto.NumeroRomaneio.Trim();
            if (dto.GrupoLocacaoId is not null && !await _context.GruposLocacao.AnyAsync(g => g.Id == dto.GrupoLocacaoId))
            {
                throw new BusinessRuleException("Grupo de locação não encontrado.");
            }

            equipamento.GrupoLocacaoId = dto.GrupoLocacaoId;
        }

        equipamento.DataFimContrato = dto.DataFimContrato;
        equipamento.Status = status;
        equipamento.Observacao = dto.Observacao;
        equipamento.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Equipamento {EquipamentoId} atualizado", equipamento.Id);

        var alocacaoAtiva = (await BuscarAlocacoesAtivasAsync([id])).GetValueOrDefault(id);
        return ParaDto(equipamento, alocacaoAtiva);
    }

    public async Task<EquipamentoDto> BaixarAsync(int id, string? numeroNotaSaida)
    {
        var equipamento = await BuscarOuFalhar(id);

        var alocacaoAtiva = (await BuscarAlocacoesAtivasAsync([id])).GetValueOrDefault(id);
        if (alocacaoAtiva is not null && !alocacaoAtiva.Reserva)
        {
            throw new BusinessRuleException("Não é possível dar baixa em um equipamento alocado a um usuário. Encerre a alocação antes.");
        }

        var hoje = Hoje();

        if (alocacaoAtiva is not null)
        {
            // Equipamento em Backup: o período de reserva termina na baixa.
            var reserva = await _context.EquipamentoAlocacoes.FirstAsync(a => a.EquipamentoId == id && a.DataFim == null);
            reserva.DataFim = hoje < reserva.DataInicio ? reserva.DataInicio : hoje;
            reserva.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;
        }

        equipamento.Status = EquipamentoStatus.Baixado;
        equipamento.DataBaixa = hoje;
        equipamento.NumeroNotaSaida = string.IsNullOrWhiteSpace(numeroNotaSaida) ? null : numeroNotaSaida.Trim();
        if (equipamento.Origem == EquipamentoOrigem.Locado && equipamento.DataFimContrato is null)
        {
            // Encerra o contrato de locação na baixa, para não continuar sendo cobrado no relatório mensal.
            equipamento.DataFimContrato = hoje;
        }
        equipamento.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Equipamento {EquipamentoId} baixado", equipamento.Id);

        return ParaDto(equipamento, alocacaoAtivaAtual: null);
    }

    public async Task<InventarioDto> GetInventarioAsync(EquipamentoFiltroDto filtro)
    {
        var equipamentos = await GetAllAsync(filtro);

        var grupos = equipamentos
            .GroupBy(e => new { e.TipoEquipamentoId, e.TipoEquipamentoNome })
            .Select(g => new InventarioGrupoDto
            {
                TipoEquipamentoId = g.Key.TipoEquipamentoId,
                TipoEquipamentoNome = g.Key.TipoEquipamentoNome,
                Itens = g.OrderBy(i => i.Patrimonio ?? i.NumeroSerie ?? string.Empty).ToList(),
                TotalDisponivel = g.Count(i => i.Status == EquipamentoStatus.Disponivel),
                TotalEmUso = g.Count(i => i.Status == EquipamentoStatus.EmUso),
                TotalManutencao = g.Count(i => i.Status == EquipamentoStatus.Manutencao),
                TotalBaixado = g.Count(i => i.Status == EquipamentoStatus.Baixado),
            })
            .OrderBy(g => g.TipoEquipamentoNome)
            .ToList();

        return new InventarioDto
        {
            Grupos = grupos,
            TotalGeral = equipamentos.Count,
        };
    }

    public async Task<List<AnexoDto>> ListarAnexosAsync(int equipamentoId)
    {
        await BuscarOuFalhar(equipamentoId);

        return await _context.EquipamentoAnexos
            .Where(a => a.EquipamentoId == equipamentoId)
            .OrderByDescending(a => a.DataUpload)
            .Select(a => new AnexoDto
            {
                Id = a.Id,
                NomeArquivo = a.NomeArquivo,
                TipoConteudo = a.TipoConteudo,
                Tamanho = a.Tamanho,
                DataUpload = a.DataUpload,
            })
            .ToListAsync();
    }

    public async Task<AnexoDto> AdicionarAnexoAsync(int equipamentoId, AdicionarAnexoDto dto)
    {
        await BuscarOuFalhar(equipamentoId);
        AnexoValidator.Validar(dto.TipoConteudo, dto.Conteudo.Length);

        var anexo = new EquipamentoAnexo
        {
            EquipamentoId = equipamentoId,
            NomeArquivo = dto.NomeArquivo,
            TipoConteudo = dto.TipoConteudo,
            Tamanho = dto.Conteudo.Length,
            Conteudo = dto.Conteudo,
            DataUpload = _timeProvider.GetUtcNow().UtcDateTime,
        };

        _context.EquipamentoAnexos.Add(anexo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Anexo {AnexoId} adicionado ao equipamento {EquipamentoId}", anexo.Id, equipamentoId);

        return new AnexoDto
        {
            Id = anexo.Id,
            NomeArquivo = anexo.NomeArquivo,
            TipoConteudo = anexo.TipoConteudo,
            Tamanho = anexo.Tamanho,
            DataUpload = anexo.DataUpload,
        };
    }

    public async Task<AnexoArquivoDto> ObterAnexoAsync(int equipamentoId, int anexoId)
    {
        var anexo = await _context.EquipamentoAnexos
            .FirstOrDefaultAsync(a => a.Id == anexoId && a.EquipamentoId == equipamentoId)
            ?? throw new NotFoundException($"Anexo {anexoId} não encontrado.");

        return new AnexoArquivoDto
        {
            NomeArquivo = anexo.NomeArquivo,
            TipoConteudo = anexo.TipoConteudo,
            Conteudo = anexo.Conteudo,
        };
    }

    public async Task ExcluirAnexoAsync(int equipamentoId, int anexoId)
    {
        var anexo = await _context.EquipamentoAnexos
            .FirstOrDefaultAsync(a => a.Id == anexoId && a.EquipamentoId == equipamentoId)
            ?? throw new NotFoundException($"Anexo {anexoId} não encontrado.");

        _context.EquipamentoAnexos.Remove(anexo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Anexo {AnexoId} excluído do equipamento {EquipamentoId}", anexoId, equipamentoId);
    }

    private DateOnly Hoje() => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

    private async Task<Equipamento> BuscarOuFalhar(int id)
    {
        var equipamento = await _context.Equipamentos
            .Include(e => e.TipoEquipamento)
            .Include(e => e.GrupoLocacao)
            .Include(e => e.NotaFiscalItem)
            .ThenInclude(i => i!.NotaFiscalEntrada)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (equipamento is null)
        {
            throw new NotFoundException($"Equipamento {id} não encontrado.");
        }

        return equipamento;
    }

    private sealed record AlocacaoAtiva(int? UsuarioId, string UsuarioNome, bool Reserva);

    private async Task<Dictionary<int, AlocacaoAtiva?>> BuscarAlocacoesAtivasAsync(IEnumerable<int> equipamentoIds)
    {
        var alocacoes = await _context.EquipamentoAlocacoes
            .Where(a => a.DataFim == null && equipamentoIds.Contains(a.EquipamentoId))
            .Include(a => a.Usuario)
            .ToListAsync();

        return alocacoes.ToDictionary(
            a => a.EquipamentoId,
            AlocacaoAtiva? (a) => new AlocacaoAtiva(a.UsuarioId, a.Reserva ? "Backup" : a.Usuario?.Nome ?? string.Empty, a.Reserva));
    }

    private static EquipamentoDto ParaDto(Equipamento e, AlocacaoAtiva? alocacaoAtivaAtual)
    {
        // Backup não é uso: o equipamento segue Disponível, só que sinalizado como reserva.
        var status = e.Status == EquipamentoStatus.Baixado
            ? EquipamentoStatus.Baixado
            : alocacaoAtivaAtual is { Reserva: false }
                ? EquipamentoStatus.EmUso
                : e.Status;

        return new EquipamentoDto
        {
            Id = e.Id,
            TipoEquipamentoId = e.TipoEquipamentoId,
            TipoEquipamentoNome = e.TipoEquipamento.Nome,
            NotaFiscalItemId = e.NotaFiscalItemId,
            NotaFiscalEntradaId = e.NotaFiscalItem?.NotaFiscalEntradaId,
            NumeroNotaFiscal = e.NotaFiscalItem?.NotaFiscalEntrada.Numero,
            Marca = e.Marca,
            Modelo = e.Modelo,
            NumeroSerie = e.NumeroSerie,
            Patrimonio = e.Patrimonio,
            Origem = e.Origem,
            FornecedorNome = e.FornecedorNome,
            DataChegada = e.NotaFiscalItem?.NotaFiscalEntrada.DataEntrada,
            ValorMensal = e.ValorMensal,
            DataInicioContrato = e.DataInicioContrato,
            NumeroRomaneio = e.NumeroRomaneio,
            GrupoLocacaoId = e.GrupoLocacaoId,
            GrupoLocacaoTitulo = e.GrupoLocacao?.Titulo,
            DataFimContrato = e.DataFimContrato,
            Status = status,
            DataBaixa = e.DataBaixa,
            NumeroNotaSaida = e.NumeroNotaSaida,
            Observacao = e.Observacao,
            UsuarioAtualId = alocacaoAtivaAtual?.UsuarioId,
            UsuarioAtualNome = alocacaoAtivaAtual?.UsuarioNome,
            EmBackup = alocacaoAtivaAtual is { Reserva: true },
            DataCriacao = e.DataCriacao,
            DataAtualizacao = e.DataAtualizacao,
        };
    }
}
