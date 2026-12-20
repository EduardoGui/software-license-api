using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Data;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Exceptions;

namespace SoftwareLicense.Api.Services;

public class ContratoService : IContratoService
{
    private static readonly HashSet<string> TiposMedicaoValidos =
    [
        TipoMedicao.MensalFixo, TipoMedicao.MensalVariavel, TipoMedicao.QuantidadeXPrecoUnitario,
        TipoMedicao.EtapasPercentuais, TipoMedicao.ParcelaUnica, TipoMedicao.Outro,
    ];

    private static readonly HashSet<string> MetodosProRataValidos =
    [
        MetodoProRata.DiasCorridos, MetodoProRata.MesComercial30, MetodoProRata.DiasUteis,
        MetodoProRata.FracaoManual, MetodoProRata.ValorManual,
    ];

    private static readonly HashSet<string> StatusValidos = [ContratoStatus.Ativo, ContratoStatus.Encerrado, ContratoStatus.Suspenso];

    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ContratoService> _logger;

    public ContratoService(AppDbContext context, TimeProvider timeProvider, ILogger<ContratoService> logger)
    {
        _context = context;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<List<ContratoDto>> GetAllAsync(ContratoFiltroDto filtro)
    {
        var query = _context.Contratos.Include(c => c.Fornecedor).Include(c => c.Itens).AsQueryable();

        if (!string.IsNullOrWhiteSpace(filtro.Numero))
        {
            query = query.Where(c => EF.Functions.ILike(c.Numero, $"%{filtro.Numero}%"));
        }

        if (filtro.FornecedorId is not null)
        {
            query = query.Where(c => c.FornecedorId == filtro.FornecedorId);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Status))
        {
            query = query.Where(c => c.Status == filtro.Status);
        }

        var contratos = await query.OrderBy(c => c.Numero).ToListAsync();
        var aditivosPorContrato = await ObterAditivosFormalizadosPorContratoAsync(contratos.Select(c => c.Id));

        if (filtro.VigenciaFimAte is not null)
        {
            contratos = contratos
                .Where(c => CalcularVigenciaFimAtual(c, aditivosPorContrato.GetValueOrDefault(c.Id)) <= filtro.VigenciaFimAte)
                .ToList();
        }

        return contratos.Select(c => ParaDto(c, aditivosPorContrato.GetValueOrDefault(c.Id))).ToList();
    }

    public async Task<ContratoDetalheDto> GetByIdAsync(int id)
    {
        var contrato = await BuscarComItensOuFalhar(id);
        var medicaoConfig = await _context.ContratoMedicaoConfigs.FirstOrDefaultAsync(m => m.ContratoId == id);
        var faturamentoConfig = await _context.ContratoFaturamentoConfigs.FirstOrDefaultAsync(f => f.ContratoId == id);
        var aditivosFormalizados = await _context.Aditivos
            .Where(a => a.ContratoId == id && a.Status == AditivoStatus.Formalizado)
            .ToListAsync();

        return new ContratoDetalheDto
        {
            Id = contrato.Id,
            Numero = contrato.Numero,
            FornecedorId = contrato.FornecedorId,
            FornecedorNome = contrato.Fornecedor.Nome,
            Objeto = contrato.Objeto,
            Natureza = contrato.Natureza,
            DataAssinatura = contrato.DataAssinatura,
            DataInicioVigencia = contrato.DataInicioVigencia,
            DataFimVigenciaOriginal = contrato.DataFimVigenciaOriginal,
            DataFimVigenciaAtual = CalcularVigenciaFimAtual(contrato, aditivosFormalizados),
            ValorOriginal = contrato.ValorOriginal,
            ValorAtual = CalcularValorAtual(contrato, aditivosFormalizados),
            Status = contrato.Status,
            Observacoes = contrato.Observacoes,
            ContatoAprovacaoNome = contrato.ContatoAprovacaoNome,
            ContatoAprovacaoEmail = contrato.ContatoAprovacaoEmail,
            PrazoPagamento = contrato.PrazoPagamento,
            DataCriacao = contrato.DataCriacao,
            DataAtualizacao = contrato.DataAtualizacao,
            Itens = contrato.Itens.OrderBy(i => i.Id).Select(ParaItemDto).ToList(),
            MedicaoConfig = medicaoConfig is null ? null : ParaMedicaoConfigDto(medicaoConfig),
            FaturamentoConfig = faturamentoConfig is null ? null : ParaFaturamentoConfigDto(faturamentoConfig),
        };
    }

    public async Task<ContratoDto> CreateAsync(CreateContratoDto dto)
    {
        var fornecedor = await _context.Fornecedores.FindAsync(dto.FornecedorId)
            ?? throw new NotFoundException($"Fornecedor {dto.FornecedorId} não encontrado.");

        if (await _context.Contratos.AnyAsync(c => c.Numero == dto.Numero.Trim()))
        {
            throw new BusinessRuleException("Já existe um contrato cadastrado com este número.");
        }

        if (dto.DataFimVigenciaOriginal <= dto.DataInicioVigencia)
        {
            throw new BusinessRuleException("Fim de vigência deve ser posterior ao início de vigência.");
        }

        if (dto.Itens.Count == 0)
        {
            throw new BusinessRuleException("Contrato deve ter ao menos um item.");
        }

        ValidarMedicaoConfig(dto.MedicaoConfig.TipoMedicao, dto.MedicaoConfig.MetodoProRata);

        if (dto.FaturamentoConfig.DiaFinalJanelaNf < dto.FaturamentoConfig.DiaInicialJanelaNf)
        {
            throw new BusinessRuleException("Dia final da janela de NF deve ser maior ou igual ao dia inicial.");
        }

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var contrato = new Contrato
        {
            Numero = dto.Numero.Trim(),
            FornecedorId = dto.FornecedorId,
            Objeto = dto.Objeto.Trim(),
            Natureza = dto.Natureza?.Trim(),
            DataAssinatura = dto.DataAssinatura,
            DataInicioVigencia = dto.DataInicioVigencia,
            DataFimVigenciaOriginal = dto.DataFimVigenciaOriginal,
            ValorOriginal = dto.ValorOriginal,
            Status = ContratoStatus.Ativo,
            Observacoes = dto.Observacoes,
            ContatoAprovacaoNome = dto.ContatoAprovacaoNome?.Trim(),
            ContatoAprovacaoEmail = dto.ContatoAprovacaoEmail?.Trim(),
            PrazoPagamento = dto.PrazoPagamento?.Trim(),
            DataCriacao = agora,
            DataAtualizacao = agora,
            Itens = dto.Itens.Select(i => new ContratoItem
            {
                Codigo = i.Codigo?.Trim(),
                Descricao = i.Descricao.Trim(),
                Unidade = i.Unidade.Trim(),
                QuantidadeContratada = i.QuantidadeContratada,
                ValorUnitario = i.ValorUnitario,
                DataCriacao = agora,
                DataAtualizacao = agora,
            }).ToList(),
        };

        _context.Contratos.Add(contrato);
        await _context.SaveChangesAsync();

        _context.ContratoMedicaoConfigs.Add(new ContratoMedicaoConfig
        {
            ContratoId = contrato.Id,
            TipoMedicao = dto.MedicaoConfig.TipoMedicao,
            DiaInicioPeriodo = dto.MedicaoConfig.DiaInicioPeriodo,
            DiaFimPeriodo = dto.MedicaoConfig.DiaFimPeriodo,
            ExigeBm = dto.MedicaoConfig.ExigeBm,
            ExigeAprovacao = dto.MedicaoConfig.ExigeAprovacao,
            ExigeAssinatura = dto.MedicaoConfig.ExigeAssinatura,
            PermiteProRata = dto.MedicaoConfig.PermiteProRata,
            MetodoProRata = dto.MedicaoConfig.MetodoProRata,
            DiasAntecedenciaAlerta = dto.MedicaoConfig.DiasAntecedenciaAlerta,
        });

        _context.ContratoFaturamentoConfigs.Add(new ContratoFaturamentoConfig
        {
            ContratoId = contrato.Id,
            DiaInicialJanelaNf = dto.FaturamentoConfig.DiaInicialJanelaNf,
            DiaFinalJanelaNf = dto.FaturamentoConfig.DiaFinalJanelaNf,
            ExigeBmAprovado = dto.FaturamentoConfig.ExigeBmAprovado,
            ExigeBmAssinado = dto.FaturamentoConfig.ExigeBmAssinado,
            PrazoPagamentoDias = dto.FaturamentoConfig.PrazoPagamentoDias,
        });

        await _context.SaveChangesAsync();

        _logger.LogInformation("Contrato {ContratoId} criado", contrato.Id);

        contrato.Fornecedor = fornecedor;
        return ParaDto(contrato, null);
    }

    public async Task<ContratoDto> UpdateAsync(int id, UpdateContratoDto dto)
    {
        var contrato = await BuscarComItensOuFalhar(id);

        if (!StatusValidos.Contains(dto.Status))
        {
            throw new BusinessRuleException("Status deve ser 'Ativo', 'Encerrado' ou 'Suspenso'.");
        }

        contrato.Objeto = dto.Objeto.Trim();
        contrato.Natureza = dto.Natureza?.Trim();
        contrato.Status = dto.Status;
        contrato.Observacoes = dto.Observacoes;
        contrato.ContatoAprovacaoNome = dto.ContatoAprovacaoNome?.Trim();
        contrato.ContatoAprovacaoEmail = dto.ContatoAprovacaoEmail?.Trim();
        contrato.PrazoPagamento = dto.PrazoPagamento?.Trim();
        contrato.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Contrato {ContratoId} atualizado", contrato.Id);

        var aditivosFormalizados = await _context.Aditivos
            .Where(a => a.ContratoId == contrato.Id && a.Status == AditivoStatus.Formalizado)
            .ToListAsync();

        return ParaDto(contrato, aditivosFormalizados);
    }

    public async Task<ContratoItemDto> AtualizarDescricaoItemAsync(int contratoId, int itemId, AtualizarDescricaoContratoItemDto dto)
    {
        var contrato = await BuscarComItensOuFalhar(contratoId);
        var item = contrato.Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Item {itemId} não encontrado neste contrato.");

        item.Descricao = dto.Descricao.Trim();
        item.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Descrição do item {ItemId} do contrato {ContratoId} atualizada", itemId, contratoId);

        return ParaItemDto(item);
    }

    // Acrescenta um item a contrato já cadastrado (ex.: novo evento de pagamento). O saldo é derivado
    // de itens x medições, então um item novo nasce com saldo cheio e não afeta BMs existentes.
    public async Task<ContratoItemDto> AdicionarItemAsync(int contratoId, CreateContratoItemDto dto)
    {
        var contrato = await BuscarComItensOuFalhar(contratoId);

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var item = new ContratoItem
        {
            ContratoId = contrato.Id,
            Codigo = string.IsNullOrWhiteSpace(dto.Codigo) ? null : dto.Codigo.Trim(),
            Descricao = dto.Descricao.Trim(),
            Unidade = dto.Unidade.Trim(),
            QuantidadeContratada = dto.QuantidadeContratada,
            ValorUnitario = dto.ValorUnitario,
            DataCriacao = agora,
            DataAtualizacao = agora,
        };

        _context.ContratoItens.Add(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Item {ItemId} adicionado ao contrato {ContratoId}", item.Id, contratoId);

        return ParaItemDto(item);
    }

    // Edição completa (quantidade/valor incluídos) — diferente de AtualizarDescricaoItemAsync,
    // aqui a mudança tem efeito real em saldo/medições, então bloqueia reduzir a quantidade abaixo
    // do que já foi medido em BM Aprovado (mesma base de cálculo usada em CriarMedicaoBmAsync).
    public async Task<ContratoItemDto> AtualizarItemAsync(int contratoId, int itemId, UpdateContratoItemDto dto)
    {
        var contrato = await BuscarComItensOuFalhar(contratoId);
        var item = contrato.Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Item {itemId} não encontrado neste contrato.");

        var (_, _, itensDeMedicoesAprovadas, _) = await ObterContextoSaldoAsync(contratoId);
        var jaMedido = itensDeMedicoesAprovadas
            .Where(i => i.ContratoItemId == itemId && i.AditivoItemId == null)
            .Sum(i => i.QuantidadeMedidaNestaBm);

        if (dto.QuantidadeContratada < jaMedido)
        {
            throw new BusinessRuleException(
                $"Quantidade contratada ({dto.QuantidadeContratada}) não pode ser menor que o que já foi medido em BM aprovado ({jaMedido}).");
        }

        item.Codigo = string.IsNullOrWhiteSpace(dto.Codigo) ? null : dto.Codigo.Trim();
        item.Descricao = dto.Descricao.Trim();
        item.Unidade = dto.Unidade.Trim();
        item.QuantidadeContratada = dto.QuantidadeContratada;
        item.ValorUnitario = dto.ValorUnitario;
        item.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Item {ItemId} do contrato {ContratoId} atualizado", itemId, contratoId);

        return ParaItemDto(item);
    }

    public async Task ExcluirItemAsync(int contratoId, int itemId)
    {
        var contrato = await BuscarComItensOuFalhar(contratoId);
        var item = contrato.Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new NotFoundException($"Item {itemId} não encontrado neste contrato.");

        if (contrato.Itens.Count <= 1)
        {
            throw new BusinessRuleException("O contrato precisa ter ao menos um item.");
        }

        var temMedicao = await _context.MedicaoBmItens.AnyAsync(i => i.ContratoItemId == itemId);
        if (temMedicao)
        {
            throw new BusinessRuleException("Este item não pode ser excluído porque já tem medição (BM) registrada contra ele.");
        }

        var temAditivo = await _context.AditivoItens.AnyAsync(i => i.ContratoItemId == itemId);
        if (temAditivo)
        {
            throw new BusinessRuleException("Este item não pode ser excluído porque já tem Aditivo registrado contra ele.");
        }

        var temFaturamentoDireto = await _context.FaturamentosDiretos.AnyAsync(f => f.ContratoItemId == itemId);
        if (temFaturamentoDireto)
        {
            throw new BusinessRuleException("Este item não pode ser excluído porque tem faturamento direto lançado contra ele.");
        }

        _context.ContratoItens.Remove(item);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Item {ItemId} do contrato {ContratoId} excluído", itemId, contratoId);
    }

    public async Task<ContratoMedicaoConfigDto> AtualizarMedicaoConfigAsync(int id, UpdateContratoMedicaoConfigDto dto)
    {
        await BuscarOuFalhar(id);
        var config = await _context.ContratoMedicaoConfigs.FirstOrDefaultAsync(m => m.ContratoId == id)
            ?? throw new NotFoundException($"Configuração de medição do contrato {id} não encontrada.");

        ValidarMedicaoConfig(dto.TipoMedicao, dto.MetodoProRata);

        config.TipoMedicao = dto.TipoMedicao;
        config.DiaInicioPeriodo = dto.DiaInicioPeriodo;
        config.DiaFimPeriodo = dto.DiaFimPeriodo;
        config.ExigeBm = dto.ExigeBm;
        config.ExigeAprovacao = dto.ExigeAprovacao;
        config.ExigeAssinatura = dto.ExigeAssinatura;
        config.PermiteProRata = dto.PermiteProRata;
        config.MetodoProRata = dto.MetodoProRata;
        config.DiasAntecedenciaAlerta = dto.DiasAntecedenciaAlerta;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Configuração de medição do contrato {ContratoId} atualizada", id);

        return ParaMedicaoConfigDto(config);
    }

    public async Task<ContratoFaturamentoConfigDto> AtualizarFaturamentoConfigAsync(int id, UpdateContratoFaturamentoConfigDto dto)
    {
        await BuscarOuFalhar(id);
        var config = await _context.ContratoFaturamentoConfigs.FirstOrDefaultAsync(f => f.ContratoId == id)
            ?? throw new NotFoundException($"Configuração de faturamento do contrato {id} não encontrada.");

        if (dto.DiaFinalJanelaNf < dto.DiaInicialJanelaNf)
        {
            throw new BusinessRuleException("Dia final da janela de NF deve ser maior ou igual ao dia inicial.");
        }

        config.DiaInicialJanelaNf = dto.DiaInicialJanelaNf;
        config.DiaFinalJanelaNf = dto.DiaFinalJanelaNf;
        config.ExigeBmAprovado = dto.ExigeBmAprovado;
        config.ExigeBmAssinado = dto.ExigeBmAssinado;
        config.PrazoPagamentoDias = dto.PrazoPagamentoDias;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Configuração de faturamento do contrato {ContratoId} atualizada", id);

        return ParaFaturamentoConfigDto(config);
    }

    public async Task<List<AnexoDto>> ListarAnexosAsync(int contratoId)
    {
        await BuscarOuFalhar(contratoId);

        return await _context.ContratoAnexos
            .Where(a => a.ContratoId == contratoId)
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

    public async Task<AnexoDto> AdicionarAnexoAsync(int contratoId, AdicionarAnexoDto dto)
    {
        await BuscarOuFalhar(contratoId);
        AnexoValidator.Validar(dto.TipoConteudo, dto.Conteudo.Length);

        var anexo = new ContratoAnexo
        {
            ContratoId = contratoId,
            NomeArquivo = dto.NomeArquivo,
            TipoConteudo = dto.TipoConteudo,
            Tamanho = dto.Conteudo.Length,
            Conteudo = dto.Conteudo,
            DataUpload = _timeProvider.GetUtcNow().UtcDateTime,
        };

        _context.ContratoAnexos.Add(anexo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Anexo {AnexoId} adicionado ao contrato {ContratoId}", anexo.Id, contratoId);

        return new AnexoDto
        {
            Id = anexo.Id,
            NomeArquivo = anexo.NomeArquivo,
            TipoConteudo = anexo.TipoConteudo,
            Tamanho = anexo.Tamanho,
            DataUpload = anexo.DataUpload,
        };
    }

    public async Task<AnexoArquivoDto> ObterAnexoAsync(int contratoId, int anexoId)
    {
        var anexo = await _context.ContratoAnexos
            .FirstOrDefaultAsync(a => a.Id == anexoId && a.ContratoId == contratoId)
            ?? throw new NotFoundException($"Anexo {anexoId} não encontrado.");

        return new AnexoArquivoDto
        {
            NomeArquivo = anexo.NomeArquivo,
            TipoConteudo = anexo.TipoConteudo,
            Conteudo = anexo.Conteudo,
        };
    }

    public async Task ExcluirAnexoAsync(int contratoId, int anexoId)
    {
        var anexo = await _context.ContratoAnexos
            .FirstOrDefaultAsync(a => a.Id == anexoId && a.ContratoId == contratoId)
            ?? throw new NotFoundException($"Anexo {anexoId} não encontrado.");

        _context.ContratoAnexos.Remove(anexo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Anexo {AnexoId} excluído do contrato {ContratoId}", anexoId, contratoId);
    }

    public async Task<List<AditivoDto>> ListarAditivosAsync(int contratoId)
    {
        await BuscarOuFalhar(contratoId);

        var aditivos = await _context.Aditivos
            .Include(a => a.Itens).ThenInclude(i => i.ContratoItem)
            .Include(a => a.Itens).ThenInclude(i => i.AditivoItemOrigem)
            .Where(a => a.ContratoId == contratoId)
            .OrderBy(a => a.Numero)
            .ToListAsync();

        return aditivos.Select(ParaAditivoDto).ToList();
    }

    public async Task<AditivoDto> CriarAditivoAsync(int contratoId, CreateAditivoDto dto)
    {
        var contrato = await BuscarOuFalhar(contratoId);

        if (dto.NovaDataFimVigencia is not null && dto.NovaDataFimVigencia <= contrato.DataInicioVigencia)
        {
            throw new BusinessRuleException("Nova data de fim de vigência deve ser posterior ao início de vigência do contrato.");
        }

        var itensValidados = new List<AditivoItem>();
        foreach (var itemDto in dto.Itens)
        {
            ContratoItem? contratoItem = null;
            if (itemDto.ContratoItemId is not null)
            {
                contratoItem = await _context.ContratoItens.FirstOrDefaultAsync(i => i.Id == itemDto.ContratoItemId && i.ContratoId == contratoId);
                if (contratoItem is null)
                {
                    throw new BusinessRuleException($"Item {itemDto.ContratoItemId} não pertence a este contrato.");
                }
            }

            AditivoItem? itemOrigem = null;
            if (itemDto.AditivoItemOrigemId is not null)
            {
                if (itemDto.ContratoItemId is not null)
                {
                    throw new BusinessRuleException("Uma alteração de item não pode referenciar ao mesmo tempo um item do contrato e um item de aditivo anterior.");
                }

                itemOrigem = await _context.AditivoItens
                    .Include(i => i.Aditivo)
                    .FirstOrDefaultAsync(i => i.Id == itemDto.AditivoItemOrigemId && i.Aditivo.ContratoId == contratoId)
                    ?? throw new BusinessRuleException($"Item de aditivo {itemDto.AditivoItemOrigemId} não pertence a este contrato.");

                if (itemOrigem.ContratoItemId is not null || itemOrigem.AditivoItemOrigemId is not null)
                {
                    throw new BusinessRuleException("Só é possível aumentar a quantidade de um item novo criado por aditivo anterior, não de uma linha que apenas altera outro item.");
                }
            }

            if (contratoItem is null && itemOrigem is null
                && (string.IsNullOrWhiteSpace(itemDto.DescricaoNovoItem) || string.IsNullOrWhiteSpace(itemDto.UnidadeNovoItem) || itemDto.NovoValorUnitario is null))
            {
                throw new BusinessRuleException("Um item novo do aditivo precisa de descrição, unidade e valor unitário.");
            }

            itensValidados.Add(new AditivoItem
            {
                ContratoItem = contratoItem,
                AditivoItemOrigem = itemOrigem,
                DescricaoNovoItem = itemOrigem is null ? itemDto.DescricaoNovoItem?.Trim() : null,
                CodigoNovoItem = itemOrigem is null ? itemDto.CodigoNovoItem?.Trim() : null,
                UnidadeNovoItem = itemOrigem is null ? itemDto.UnidadeNovoItem?.Trim() : null,
                DeltaQuantidade = itemDto.DeltaQuantidade,
                NovoValorUnitario = itemDto.NovoValorUnitario,
            });
        }

        var proximoNumero = 1 + await _context.Aditivos
            .Where(a => a.ContratoId == contratoId)
            .Select(a => (int?)a.Numero)
            .MaxAsync() ?? 1;

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var aditivo = new Aditivo
        {
            ContratoId = contratoId,
            Numero = proximoNumero,
            Descricao = dto.Descricao.Trim(),
            DataAssinatura = dto.DataAssinatura,
            DataEfeito = dto.DataEfeito,
            DeltaValor = dto.DeltaValor,
            NovaDataFimVigencia = dto.NovaDataFimVigencia,
            PercentualReajuste = dto.PercentualReajuste,
            Status = AditivoStatus.Previsto,
            Observacao = dto.Observacao,
            DataCriacao = agora,
            DataAtualizacao = agora,
            Itens = itensValidados,
        };

        _context.Aditivos.Add(aditivo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Aditivo {AditivoId} (nº {Numero}) criado para o contrato {ContratoId}", aditivo.Id, aditivo.Numero, contratoId);

        return ParaAditivoDto(aditivo);
    }

    public async Task<AditivoDto> FormalizarAditivoAsync(int contratoId, int aditivoId)
    {
        await BuscarOuFalhar(contratoId);

        var aditivo = await _context.Aditivos
            .Include(a => a.Itens).ThenInclude(i => i.ContratoItem)
            .Include(a => a.Itens).ThenInclude(i => i.AditivoItemOrigem)
            .FirstOrDefaultAsync(a => a.Id == aditivoId && a.ContratoId == contratoId)
            ?? throw new NotFoundException($"Aditivo {aditivoId} não encontrado.");

        if (aditivo.Status == AditivoStatus.Formalizado)
        {
            throw new BusinessRuleException("Este aditivo já está formalizado.");
        }

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        aditivo.Status = AditivoStatus.Formalizado;
        aditivo.DataFormalizacao = agora;
        aditivo.DataAtualizacao = agora;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Aditivo {AditivoId} do contrato {ContratoId} formalizado", aditivoId, contratoId);

        return ParaAditivoDto(aditivo);
    }

    public async Task<List<MedicaoBmDto>> ListarMedicoesAsync(int contratoId)
    {
        await BuscarOuFalhar(contratoId);

        var medicoes = await _context.MedicaoBms
            .Include(m => m.Itens).ThenInclude(i => i.RateiosUa).ThenInclude(r => r.UnidadeOrcamentaria)
            .Include(m => m.Acertos)
            .Include(m => m.Impostos)
            .Include(m => m.Aprovador)
            .Where(m => m.ContratoId == contratoId)
            .OrderBy(m => m.Numero)
            .ToListAsync();

        return medicoes.Select(ParaMedicaoBmDto).ToList();
    }

    public async Task<MedicaoBmDto> ObterMedicaoAsync(int contratoId, int medicaoId)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);
        return ParaMedicaoBmDto(medicao);
    }

    public async Task<MedicaoBmDto> CriarMedicaoBmAsync(int contratoId, CreateMedicaoBmDto dto)
    {
        var contrato = await BuscarComItensOuFalhar(contratoId);

        if (dto.PeriodoFim <= dto.PeriodoInicio)
        {
            throw new BusinessRuleException("Fim do período deve ser posterior ao início do período.");
        }

        var (deltasPorContratoItem, itensNovosDeAditivo, itensDeMedicoesAprovadas, deltasPorAditivoItem) = await ObterContextoSaldoAsync(contratoId);

        decimal JaMedido(int? contratoItemId, int? aditivoItemId) => itensDeMedicoesAprovadas
            .Where(i => i.ContratoItemId == contratoItemId && i.AditivoItemId == aditivoItemId)
            .Sum(i => i.QuantidadeMedidaNestaBm);

        // Saldo de valor é um saldo corrido (nunca recalculado do zero como quantidade×preço) — a
        // base é o SaldoValorDepois do BM aprovado mais recente deste item. Se, desde esse BM, um
        // Aditivo aumentou a quantidade contratada do item, a diferença de quantidade (× valor
        // unitário atual) é somada ao saldo corrido — senão o valor da quantidade nova nunca entraria
        // no saldo (ficaria "esquecido" fora do saldo valor, podendo até deixá-lo negativo).
        decimal SaldoValorAntesDe(int? contratoItemId, int? aditivoItemId, decimal quantidadeAtual, decimal valorUnitario)
        {
            var anterior = itensDeMedicoesAprovadas
                .Where(i => i.ContratoItemId == contratoItemId && i.AditivoItemId == aditivoItemId)
                .OrderByDescending(i => i.MedicaoBm.Numero)
                .FirstOrDefault();

            return anterior is null
                ? quantidadeAtual * valorUnitario
                : anterior.SaldoValorDepois + (quantidadeAtual - anterior.QuantidadeContratadaNoMomento) * valorUnitario;
        }

        var itensSnapshot = new List<MedicaoBmItem>();

        foreach (var item in contrato.Itens.OrderBy(i => i.Id))
        {
            var quantidadeAtual = item.QuantidadeContratada + deltasPorContratoItem.GetValueOrDefault(item.Id, 0m);
            var jaMedido = JaMedido(item.Id, null);
            var saldoValorAntes = SaldoValorAntesDe(item.Id, null, quantidadeAtual, item.ValorUnitario);

            itensSnapshot.Add(new MedicaoBmItem
            {
                ContratoItemId = item.Id,
                DescricaoNoMomento = item.Descricao,
                UnidadeNoMomento = item.Unidade,
                QuantidadeContratadaNoMomento = quantidadeAtual,
                QuantidadeJaMedidaAntes = jaMedido,
                SaldoAntes = quantidadeAtual - jaMedido,
                QuantidadeMedidaNestaBm = 0,
                SaldoDepois = quantidadeAtual - jaMedido,
                ValorUnitarioNoMomento = item.ValorUnitario,
                ValorTotalItem = 0,
                SaldoValorAntes = saldoValorAntes,
                SaldoValorDepois = saldoValorAntes,
            });
        }

        foreach (var novoItem in itensNovosDeAditivo)
        {
            var quantidadeAtual = novoItem.DeltaQuantidade + deltasPorAditivoItem.GetValueOrDefault(novoItem.Id, 0m);
            var jaMedido = JaMedido(null, novoItem.Id);
            var valorUnitario = novoItem.NovoValorUnitario ?? 0m;
            var saldoValorAntes = SaldoValorAntesDe(null, novoItem.Id, quantidadeAtual, valorUnitario);

            itensSnapshot.Add(new MedicaoBmItem
            {
                AditivoItemId = novoItem.Id,
                DescricaoNoMomento = novoItem.DescricaoNovoItem ?? string.Empty,
                UnidadeNoMomento = novoItem.UnidadeNovoItem ?? string.Empty,
                QuantidadeContratadaNoMomento = quantidadeAtual,
                QuantidadeJaMedidaAntes = jaMedido,
                SaldoAntes = quantidadeAtual - jaMedido,
                QuantidadeMedidaNestaBm = 0,
                SaldoDepois = quantidadeAtual - jaMedido,
                ValorUnitarioNoMomento = valorUnitario,
                ValorTotalItem = 0,
                SaldoValorAntes = saldoValorAntes,
                SaldoValorDepois = saldoValorAntes,
            });
        }

        var proximoNumero = 1 + await _context.MedicaoBms
            .Where(m => m.ContratoId == contratoId)
            .Select(m => (int?)m.Numero)
            .MaxAsync() ?? 1;

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var medicao = new MedicaoBm
        {
            ContratoId = contratoId,
            Numero = proximoNumero,
            PeriodoInicio = dto.PeriodoInicio,
            PeriodoFim = dto.PeriodoFim,
            DataEnvio = dto.DataEnvio,
            Status = MedicaoBmStatus.Rascunho,
            Observacao = dto.Observacao,
            ValorTotalMedido = 0,
            DataCriacao = agora,
            DataAtualizacao = agora,
            Itens = itensSnapshot,
        };

        _context.MedicaoBms.Add(medicao);
        await _context.SaveChangesAsync();

        _context.Obrigacoes.Add(new Obrigacao
        {
            TipoMovimento = ObrigacaoTipoMovimento.Medicao,
            MedicaoBmId = medicao.Id,
            FornecedorId = contrato.FornecedorId,
            Competencia = new DateOnly(medicao.PeriodoInicio.Year, medicao.PeriodoInicio.Month, 1),
            ValorPrevisto = 0,
            DataCriacao = agora,
            DataAtualizacao = agora,
        });

        // O BM foi iniciado — o lembrete de "iniciar medição" (se existir pra esse período) já cumpriu o papel dele.
        var mesReferenciaMedicao = new DateOnly(medicao.PeriodoFim.Year, medicao.PeriodoFim.Month, 1);
        var tarefaMedicao = await _context.TarefaOcorrencias
            .FirstOrDefaultAsync(t => t.ContratoId == contratoId && t.MesReferencia == mesReferenciaMedicao && t.Status == TarefaOcorrenciaStatus.Pendente);
        if (tarefaMedicao is not null)
        {
            tarefaMedicao.Status = TarefaOcorrenciaStatus.Concluida;
            tarefaMedicao.DataConclusao = agora;
            tarefaMedicao.DataAtualizacao = agora;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("BM {MedicaoId} (nº {Numero}) criado para o contrato {ContratoId}", medicao.Id, medicao.Numero, contratoId);

        return ParaMedicaoBmDto(medicao);
    }

    public async Task<MedicaoBmDto> AtualizarMedicaoBmAsync(int contratoId, int medicaoId, UpdateMedicaoBmDto dto)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        if (medicao.Status != MedicaoBmStatus.Rascunho)
        {
            throw new BusinessRuleException("Só é possível editar um BM enquanto estiver em Rascunho.");
        }

        var medicaoConfig = await _context.ContratoMedicaoConfigs.FirstOrDefaultAsync(c => c.ContratoId == contratoId);

        foreach (var itemDto in dto.Itens)
        {
            var item = medicao.Itens.FirstOrDefault(i => i.Id == itemDto.ItemId)
                ?? throw new BusinessRuleException($"Item {itemDto.ItemId} não pertence a este BM.");

            if (itemDto.QuantidadeMedidaNestaBm > item.SaldoAntes)
            {
                throw new BusinessRuleException(
                    $"Quantidade medida do item '{item.DescricaoNoMomento}' ({itemDto.QuantidadeMedidaNestaBm}) não pode ultrapassar o saldo disponível ({item.SaldoAntes}).");
            }

            item.QuantidadeMedidaNestaBm = itemDto.QuantidadeMedidaNestaBm;
            item.SaldoDepois = item.SaldoAntes - itemDto.QuantidadeMedidaNestaBm;
            item.InicioEfetivo = itemDto.InicioEfetivo;
            item.FimEfetivo = itemDto.FimEfetivo;
            item.PercentualProRata = itemDto.PercentualProRata;
            item.AjusteManual = itemDto.AjusteManual;
            item.JustificativaAjuste = itemDto.JustificativaAjuste;

            CalcularProRataEValorTotal(item, medicao, medicaoConfig);

            item.SaldoValorDepois = item.SaldoValorAntes - item.ValorTotalItem;
        }

        // Acertos/Impostos são substituídos por completo a cada salvamento — mesmo espírito de
        // "planilha única salva inteira" já usado pra itens, só é editável em Rascunho.
        _context.MedicaoBmAcertos.RemoveRange(medicao.Acertos);
        medicao.Acertos = dto.Acertos.Select(a => new MedicaoBmAcerto
        {
            MedicaoBmItemId = a.MedicaoBmItemId,
            Descricao = a.Descricao.Trim(),
            Unidade = a.Unidade?.Trim(),
            Quantidade = a.Quantidade,
            PrecoUnitario = a.PrecoUnitario,
            PrecoTotal = a.PrecoTotal,
        }).ToList();

        _context.MedicaoBmImpostos.RemoveRange(medicao.Impostos);
        medicao.Impostos = dto.Impostos.Select(i => new MedicaoBmImposto
        {
            MedicaoBmItemId = i.MedicaoBmItemId,
            Descricao = i.Descricao.Trim(),
            Aliquota = i.Aliquota,
            Base = i.Base,
            ValorTotal = i.ValorTotal,
        }).ToList();

        medicao.DataEnvio = dto.DataEnvio ?? medicao.DataEnvio;
        medicao.Observacao = dto.Observacao;
        medicao.NumeroReferencia = dto.NumeroReferencia?.Trim();
        medicao.ValorTotalMedido = medicao.Itens.Sum(i => i.ValorTotalItem);
        medicao.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        var obrigacao = await _context.Obrigacoes.FirstOrDefaultAsync(o => o.MedicaoBmId == medicaoId);
        if (obrigacao is not null)
        {
            obrigacao.ValorPrevisto = medicao.ValorTotalMedido + medicao.Acertos.Sum(a => a.PrecoTotal) - medicao.Impostos.Sum(i => i.ValorTotal);
            obrigacao.DataAtualizacao = medicao.DataAtualizacao;
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("BM {MedicaoId} do contrato {ContratoId} atualizado", medicaoId, contratoId);

        return ParaMedicaoBmDto(medicao);
    }

    public async Task<MedicaoBmItemDto> DefinirRateioUaAsync(int contratoId, int medicaoId, int itemId, DefinirRateioUaDto dto)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        if (medicao.Status != MedicaoBmStatus.Rascunho)
        {
            throw new BusinessRuleException("Só é possível definir o rateio de UA enquanto o BM estiver em Rascunho.");
        }

        var item = medicao.Itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new BusinessRuleException($"Item {itemId} não pertence a este BM.");

        await RateioUaValidador.ValidarPorQuantidadeAsync(_context, dto.Itens, item.QuantidadeMedidaNestaBm, "quantidade medida do item");

        _context.MedicaoBmItemRateiosUa.RemoveRange(item.RateiosUa);
        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        item.MetodoRateioUa = MetodoRateioUa.Quantidade;
        item.RateiosUa = dto.Itens.Select(i => new MedicaoBmItemRateioUa
        {
            UnidadeOrcamentariaId = i.UnidadeOrcamentariaId,
            Quantidade = i.Quantidade,
            DataCriacao = agora,
        }).ToList();

        await _context.SaveChangesAsync();

        _logger.LogInformation("Rateio de UA do item {ItemId} do BM {MedicaoId} do contrato {ContratoId} definido", itemId, medicaoId, contratoId);

        // Recarrega com o nome/código das UAs recém-vinculadas (o item em memória não tem a navegação populada
        // pras linhas que acabaram de ser criadas, já que foram atribuídas direto, sem passar pelo change tracker com Include).
        var itemAtualizado = await _context.MedicaoBmItens
            .Include(i => i.RateiosUa).ThenInclude(r => r.UnidadeOrcamentaria)
            .FirstAsync(i => i.Id == itemId);

        return ParaMedicaoBmItemDto(itemAtualizado);
    }

    public async Task ExcluirMedicaoBmAsync(int contratoId, int medicaoId)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        if (medicao.Status != MedicaoBmStatus.Rascunho)
        {
            throw new BusinessRuleException("Só é possível excluir um BM enquanto estiver em Rascunho.");
        }

        var anexos = await _context.MedicaoBmAnexos.Where(a => a.MedicaoBmId == medicaoId).ToListAsync();
        _context.MedicaoBmAnexos.RemoveRange(anexos);
        var obrigacao = await _context.Obrigacoes.FirstOrDefaultAsync(o => o.MedicaoBmId == medicaoId);
        if (obrigacao is not null)
        {
            _context.Obrigacoes.Remove(obrigacao);
        }

        _context.MedicaoBmImpostos.RemoveRange(medicao.Impostos);
        _context.MedicaoBmAcertos.RemoveRange(medicao.Acertos);
        _context.MedicaoBmItens.RemoveRange(medicao.Itens);
        _context.MedicaoBms.Remove(medicao);

        await ReabrirTarefaMedicaoAsync(contratoId, medicao.PeriodoFim, _timeProvider.GetUtcNow().UtcDateTime);

        await _context.SaveChangesAsync();

        _logger.LogInformation("BM {MedicaoId} do contrato {ContratoId} excluído", medicaoId, contratoId);
    }

    // O período ainda precisa de medição (BM reprovado ou excluído) — se o lembrete de "iniciar
    // medição" já tinha sido concluído (por ter sido criado este BM), reabre pra não ficar "resolvido"
    // indevidamente. Não recria a tarefa se ela nunca existiu (ex.: medição fora da janela de alerta).
    private async Task ReabrirTarefaMedicaoAsync(int contratoId, DateOnly periodoFim, DateTime agora)
    {
        var mesReferenciaMedicao = new DateOnly(periodoFim.Year, periodoFim.Month, 1);
        var tarefaMedicao = await _context.TarefaOcorrencias
            .FirstOrDefaultAsync(t => t.ContratoId == contratoId && t.MesReferencia == mesReferenciaMedicao && t.Status == TarefaOcorrenciaStatus.Concluida);

        if (tarefaMedicao is not null)
        {
            tarefaMedicao.Status = TarefaOcorrenciaStatus.Pendente;
            tarefaMedicao.DataConclusao = null;
            tarefaMedicao.DataAtualizacao = agora;
        }
    }

    // Prioridade: AjusteManual sempre sobrepuja (equivale ao método ValorManual, mas serve como
    // escape hatch geral); senão, se o contrato permite pró-rata e o item tem período efetivo mais
    // curto que o período do BM, calcula o percentual conforme o método configurado; caso contrário,
    // considera o período cheio (100%).
    private static void CalcularProRataEValorTotal(MedicaoBmItem item, MedicaoBm medicao, ContratoMedicaoConfig? config)
    {
        item.PeriodoOriginalInicio = medicao.PeriodoInicio;
        item.PeriodoOriginalFim = medicao.PeriodoFim;

        if (item.AjusteManual is not null)
        {
            item.ValorTotalItem = item.AjusteManual.Value;
            item.DiasBase = null;
            item.DiasMedidos = null;
            item.PercentualProRata = null;
            return;
        }

        var permiteProRata = config?.PermiteProRata ?? false;
        var metodo = config?.MetodoProRata;

        if (permiteProRata && metodo == MetodoProRata.FracaoManual)
        {
            // Usuário já informou o percentual diretamente (item.PercentualProRata) — sem cálculo por dias.
            item.DiasBase = null;
            item.DiasMedidos = null;
            var percentualManual = item.PercentualProRata ?? 100m;
            item.ValorTotalItem = Math.Round(item.QuantidadeMedidaNestaBm * item.ValorUnitarioNoMomento * (percentualManual / 100m), 2);
            return;
        }

        if (!permiteProRata || metodo is null || item.InicioEfetivo is null || item.FimEfetivo is null)
        {
            item.DiasBase = null;
            item.DiasMedidos = null;
            item.PercentualProRata = null;
            item.ValorTotalItem = Math.Round(item.QuantidadeMedidaNestaBm * item.ValorUnitarioNoMomento, 2);
            return;
        }

        int diasBase;
        int diasMedidos;

        if (metodo == MetodoProRata.MesComercial30)
        {
            diasBase = 30;
            diasMedidos = Math.Min(30, DiasCorridos(item.InicioEfetivo.Value, item.FimEfetivo.Value));
        }
        else if (metodo == MetodoProRata.DiasUteis)
        {
            diasBase = DiasUteis(medicao.PeriodoInicio, medicao.PeriodoFim);
            diasMedidos = DiasUteis(item.InicioEfetivo.Value, item.FimEfetivo.Value);
        }
        else
        {
            diasBase = DiasCorridos(medicao.PeriodoInicio, medicao.PeriodoFim);
            diasMedidos = DiasCorridos(item.InicioEfetivo.Value, item.FimEfetivo.Value);
        }

        var percentual = diasBase == 0 ? 0m : Math.Round(diasMedidos * 100m / diasBase, 4);

        item.DiasBase = diasBase;
        item.DiasMedidos = diasMedidos;
        item.PercentualProRata = percentual;
        item.ValorTotalItem = Math.Round(item.QuantidadeMedidaNestaBm * item.ValorUnitarioNoMomento * (percentual / 100m), 2);
    }

    private static int DiasCorridos(DateOnly inicio, DateOnly fim) => fim.DayNumber - inicio.DayNumber + 1;

    private static int DiasUteis(DateOnly inicio, DateOnly fim)
    {
        var contagem = 0;
        for (var dia = inicio; dia <= fim; dia = dia.AddDays(1))
        {
            if (dia.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
            {
                contagem++;
            }
        }

        return contagem;
    }

    public async Task<MedicaoBmDto> AprovarMedicaoBmAsync(int contratoId, int medicaoId, int? aprovadorUsuarioId)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        if (medicao.Status != MedicaoBmStatus.Rascunho)
        {
            throw new BusinessRuleException("Só é possível aprovar um BM em Rascunho.");
        }

        var itensSemRateioUa = medicao.Itens.Where(i => i.QuantidadeMedidaNestaBm > 0 && i.RateiosUa.Count == 0).ToList();
        if (itensSemRateioUa.Count > 0)
        {
            throw new BusinessRuleException(
                $"Defina o rateio de UA antes de aprovar. Item(ns) pendente(s): {string.Join(", ", itensSemRateioUa.Select(i => i.DescricaoNoMomento))}");
        }

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        medicao.Status = MedicaoBmStatus.Aprovado;
        medicao.AprovadorId = aprovadorUsuarioId;
        medicao.ObservacaoAprovador = null;
        medicao.DataDecisao = agora;
        medicao.DataAtualizacao = agora;

        await _context.SaveChangesAsync();

        _logger.LogInformation("BM {MedicaoId} do contrato {ContratoId} aprovado pelo usuário {AprovadorId}", medicaoId, contratoId, aprovadorUsuarioId);

        return await ObterMedicaoAsync(contratoId, medicaoId);
    }

    // Reverte um BM já Aprovado de volta pra Rascunho - existe só como via de escape administrativa
    // pra corrigir um BM aprovado por engano/incompleto (ex.: estrutura de itens errada); todas as
    // outras transições (Aprovar/Reprovar/Excluir) continuam exigindo Rascunho, mantendo Aprovado
    // como estado "final" pro fluxo normal.
    public async Task<MedicaoBmDto> ReverterAprovacaoMedicaoBmAsync(int contratoId, int medicaoId)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        if (medicao.Status != MedicaoBmStatus.Aprovado)
        {
            throw new BusinessRuleException("Só é possível reverter a aprovação de um BM que esteja Aprovado.");
        }

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        medicao.Status = MedicaoBmStatus.Rascunho;
        medicao.AprovadorId = null;
        medicao.ObservacaoAprovador = null;
        medicao.DataDecisao = null;
        medicao.DataAtualizacao = agora;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Aprovação do BM {MedicaoId} do contrato {ContratoId} revertida", medicaoId, contratoId);

        return await ObterMedicaoAsync(contratoId, medicaoId);
    }

    public async Task<MedicaoBmDto> ReprovarMedicaoBmAsync(int contratoId, int medicaoId, int? aprovadorUsuarioId, ReprovarMedicaoBmDto dto)
    {
        var medicao = await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        if (medicao.Status != MedicaoBmStatus.Rascunho)
        {
            throw new BusinessRuleException("Só é possível reprovar um BM em Rascunho.");
        }

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        medicao.Status = MedicaoBmStatus.Reprovado;
        medicao.AprovadorId = aprovadorUsuarioId;
        medicao.ObservacaoAprovador = dto.ObservacaoAprovador?.Trim();
        medicao.DataDecisao = agora;
        medicao.DataAtualizacao = agora;

        var obrigacao = await _context.Obrigacoes.FirstOrDefaultAsync(o => o.MedicaoBmId == medicaoId);
        if (obrigacao is not null)
        {
            obrigacao.Cancelada = true;
            obrigacao.DataAtualizacao = agora;
        }

        await ReabrirTarefaMedicaoAsync(contratoId, medicao.PeriodoFim, agora);

        await _context.SaveChangesAsync();

        _logger.LogInformation("BM {MedicaoId} do contrato {ContratoId} reprovado pelo usuário {AprovadorId}", medicaoId, contratoId, aprovadorUsuarioId);

        return await ObterMedicaoAsync(contratoId, medicaoId);
    }

    public async Task<List<ContratoSaldoItemDto>> ObterSaldoAsync(int contratoId)
    {
        var contrato = await BuscarComItensOuFalhar(contratoId);
        var (deltasPorContratoItem, itensNovosDeAditivo, itensDeMedicoesAprovadas, deltasPorAditivoItem) = await ObterContextoSaldoAsync(contratoId);

        decimal JaMedido(int? contratoItemId, int? aditivoItemId) => itensDeMedicoesAprovadas
            .Where(i => i.ContratoItemId == contratoItemId && i.AditivoItemId == aditivoItemId)
            .Sum(i => i.QuantidadeMedidaNestaBm);

        // Mesma lógica de CriarMedicaoBmAsync: soma ao saldo corrido a diferença de quantidade
        // contratada desde o último BM aprovado (× valor unitário atual), pra não "esquecer" fora do
        // saldo o valor de uma quantidade nova trazida por Aditivo.
        decimal SaldoValorAntesDe(int? contratoItemId, int? aditivoItemId, decimal quantidadeAtual, decimal valorUnitario)
        {
            var anterior = itensDeMedicoesAprovadas
                .Where(i => i.ContratoItemId == contratoItemId && i.AditivoItemId == aditivoItemId)
                .OrderByDescending(i => i.MedicaoBm.Numero)
                .FirstOrDefault();

            return anterior is null
                ? quantidadeAtual * valorUnitario
                : anterior.SaldoValorDepois + (quantidadeAtual - anterior.QuantidadeContratadaNoMomento) * valorUnitario;
        }

        var faturamentosDiretos = await _context.FaturamentosDiretos
            .Where(f => f.ContratoId == contratoId)
            .OrderBy(f => f.DataEmissao).ThenBy(f => f.Id)
            .ToListAsync();

        List<FaturamentoDiretoDto> FaturamentosDoItem(int? contratoItemId, int? aditivoItemId) => faturamentosDiretos
            .Where(f => f.ContratoItemId == contratoItemId && f.AditivoItemId == aditivoItemId)
            .Select(ParaFaturamentoDiretoDto)
            .ToList();

        var resultado = new List<ContratoSaldoItemDto>();

        foreach (var item in contrato.Itens.OrderBy(i => i.Id))
        {
            var quantidadeAtual = item.QuantidadeContratada + deltasPorContratoItem.GetValueOrDefault(item.Id, 0m);
            var jaMedido = JaMedido(item.Id, null);
            var fatDiretos = FaturamentosDoItem(item.Id, null);
            var faturadoDireto = fatDiretos.Sum(f => f.Valor);

            resultado.Add(new ContratoSaldoItemDto
            {
                ContratoItemId = item.Id,
                AditivoItemId = null,
                Descricao = item.Descricao,
                Unidade = item.Unidade,
                QuantidadeContratadaAtual = quantidadeAtual,
                QuantidadeJaMedida = jaMedido,
                SaldoQuantidade = quantidadeAtual - jaMedido,
                ValorUnitario = item.ValorUnitario,
                ValorContratadoAtual = quantidadeAtual * item.ValorUnitario,
                FaturadoDireto = faturadoDireto,
                SaldoValor = SaldoValorAntesDe(item.Id, null, quantidadeAtual, item.ValorUnitario) - faturadoDireto,
                FaturamentosDiretos = fatDiretos,
            });
        }

        foreach (var novoItem in itensNovosDeAditivo)
        {
            var quantidadeAtual = novoItem.DeltaQuantidade + deltasPorAditivoItem.GetValueOrDefault(novoItem.Id, 0m);
            var valorUnitario = novoItem.NovoValorUnitario ?? 0m;
            var jaMedido = JaMedido(null, novoItem.Id);
            var fatDiretos = FaturamentosDoItem(null, novoItem.Id);
            var faturadoDireto = fatDiretos.Sum(f => f.Valor);

            resultado.Add(new ContratoSaldoItemDto
            {
                ContratoItemId = null,
                AditivoItemId = novoItem.Id,
                Descricao = novoItem.DescricaoNovoItem ?? string.Empty,
                Unidade = novoItem.UnidadeNovoItem ?? string.Empty,
                QuantidadeContratadaAtual = quantidadeAtual,
                QuantidadeJaMedida = jaMedido,
                SaldoQuantidade = quantidadeAtual - jaMedido,
                ValorUnitario = valorUnitario,
                ValorContratadoAtual = quantidadeAtual * valorUnitario,
                FaturadoDireto = faturadoDireto,
                SaldoValor = SaldoValorAntesDe(null, novoItem.Id, quantidadeAtual, valorUnitario) - faturadoDireto,
                FaturamentosDiretos = fatDiretos,
            });
        }

        return resultado;
    }

    public async Task<FaturamentoDiretoDto> CriarFaturamentoDiretoAsync(int contratoId, CreateFaturamentoDiretoDto dto)
    {
        await BuscarOuFalhar(contratoId);

        if ((dto.ContratoItemId is null) == (dto.AditivoItemId is null))
        {
            throw new BusinessRuleException("Informe o item do contrato ou o item de aditivo (apenas um).");
        }

        ValidarFaturamentoDireto(dto.FornecedorNome, dto.Valor, dto.NumeroNota, dto.DataEmissao);

        if (dto.ContratoItemId is not null)
        {
            var itemDoContrato = await _context.ContratoItens.AnyAsync(i => i.Id == dto.ContratoItemId && i.ContratoId == contratoId);
            if (!itemDoContrato)
            {
                throw new NotFoundException($"Item {dto.ContratoItemId} não encontrado neste contrato.");
            }
        }
        else
        {
            // Só item NOVO criado por aditivo Formalizado deste contrato (linhas que apenas somam quantidade a um item existente não são itens).
            var itemDeAditivo = await _context.AditivoItens.AnyAsync(i =>
                i.Id == dto.AditivoItemId
                && i.ContratoItemId == null
                && i.AditivoItemOrigemId == null
                && i.Aditivo.ContratoId == contratoId
                && i.Aditivo.Status == AditivoStatus.Formalizado);
            if (!itemDeAditivo)
            {
                throw new NotFoundException($"Item de aditivo {dto.AditivoItemId} não encontrado neste contrato (o aditivo precisa estar Formalizado).");
            }
        }

        var agora = _timeProvider.GetUtcNow().UtcDateTime;
        var faturamento = new FaturamentoDireto
        {
            ContratoId = contratoId,
            ContratoItemId = dto.ContratoItemId,
            AditivoItemId = dto.AditivoItemId,
            FornecedorNome = dto.FornecedorNome.Trim(),
            Valor = dto.Valor,
            NumeroNota = dto.NumeroNota.Trim(),
            DataEmissao = dto.DataEmissao,
            DataCriacao = agora,
            DataAtualizacao = agora,
        };

        _context.FaturamentosDiretos.Add(faturamento);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Faturamento direto {FaturamentoId} lançado no contrato {ContratoId}", faturamento.Id, contratoId);

        return ParaFaturamentoDiretoDto(faturamento);
    }

    public async Task<FaturamentoDiretoDto> AtualizarFaturamentoDiretoAsync(int contratoId, int faturamentoId, UpdateFaturamentoDiretoDto dto)
    {
        var faturamento = await BuscarFaturamentoDiretoOuFalhar(contratoId, faturamentoId);

        ValidarFaturamentoDireto(dto.FornecedorNome, dto.Valor, dto.NumeroNota, dto.DataEmissao);

        faturamento.FornecedorNome = dto.FornecedorNome.Trim();
        faturamento.Valor = dto.Valor;
        faturamento.NumeroNota = dto.NumeroNota.Trim();
        faturamento.DataEmissao = dto.DataEmissao;
        faturamento.DataAtualizacao = _timeProvider.GetUtcNow().UtcDateTime;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Faturamento direto {FaturamentoId} do contrato {ContratoId} atualizado", faturamentoId, contratoId);

        return ParaFaturamentoDiretoDto(faturamento);
    }

    public async Task ExcluirFaturamentoDiretoAsync(int contratoId, int faturamentoId)
    {
        var faturamento = await BuscarFaturamentoDiretoOuFalhar(contratoId, faturamentoId);

        _context.FaturamentosDiretos.Remove(faturamento);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Faturamento direto {FaturamentoId} do contrato {ContratoId} excluído", faturamentoId, contratoId);
    }

    private async Task<FaturamentoDireto> BuscarFaturamentoDiretoOuFalhar(int contratoId, int faturamentoId)
    {
        return await _context.FaturamentosDiretos.FirstOrDefaultAsync(f => f.Id == faturamentoId && f.ContratoId == contratoId)
            ?? throw new NotFoundException($"Faturamento direto {faturamentoId} não encontrado neste contrato.");
    }

    private static void ValidarFaturamentoDireto(string fornecedorNome, decimal valor, string numeroNota, DateOnly dataEmissao)
    {
        if (string.IsNullOrWhiteSpace(fornecedorNome))
        {
            throw new BusinessRuleException("Informe o fornecedor.");
        }

        if (string.IsNullOrWhiteSpace(numeroNota))
        {
            throw new BusinessRuleException("Informe o número da nota.");
        }

        if (valor <= 0)
        {
            throw new BusinessRuleException("O valor deve ser maior que zero.");
        }

        if (dataEmissao == default)
        {
            throw new BusinessRuleException("Informe a data de emissão.");
        }
    }

    private static FaturamentoDiretoDto ParaFaturamentoDiretoDto(FaturamentoDireto f) => new()
    {
        Id = f.Id,
        ContratoItemId = f.ContratoItemId,
        AditivoItemId = f.AditivoItemId,
        FornecedorNome = f.FornecedorNome,
        Valor = f.Valor,
        NumeroNota = f.NumeroNota,
        DataEmissao = f.DataEmissao,
    };

    // Contexto compartilhado por CriarMedicaoBmAsync e ObterSaldoAsync: deltas de quantidade por
    // item (só Aditivos Formalizados), itens novos criados por Aditivo, e o histórico de itens de
    // BMs já Aprovados (base pra "já medido" e pro saldo de valor corrido).
    private async Task<(Dictionary<int, decimal> DeltasPorContratoItem, List<AditivoItem> ItensNovosDeAditivo, List<MedicaoBmItem> ItensDeMedicoesAprovadas, Dictionary<int, decimal> DeltasPorAditivoItem)> ObterContextoSaldoAsync(int contratoId)
    {
        var aditivosFormalizados = await _context.Aditivos
            .Include(a => a.Itens)
            .Where(a => a.ContratoId == contratoId && a.Status == AditivoStatus.Formalizado)
            .ToListAsync();

        var deltasPorContratoItem = aditivosFormalizados
            .SelectMany(a => a.Itens)
            .Where(i => i.ContratoItemId != null)
            .GroupBy(i => i.ContratoItemId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.DeltaQuantidade));

        var itensNovosDeAditivo = aditivosFormalizados
            .SelectMany(a => a.Itens)
            .Where(i => i.ContratoItemId == null && i.AditivoItemOrigemId == null)
            .ToList();

        // Quantidade somada por aditivos posteriores a itens novos criados por aditivo anterior.
        var deltasPorAditivoItem = aditivosFormalizados
            .SelectMany(a => a.Itens)
            .Where(i => i.AditivoItemOrigemId != null)
            .GroupBy(i => i.AditivoItemOrigemId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(i => i.DeltaQuantidade));

        var itensDeMedicoesAprovadas = await _context.MedicaoBmItens
            .Include(i => i.MedicaoBm)
            .Where(i => i.MedicaoBm.ContratoId == contratoId && i.MedicaoBm.Status == MedicaoBmStatus.Aprovado)
            .ToListAsync();

        return (deltasPorContratoItem, itensNovosDeAditivo, itensDeMedicoesAprovadas, deltasPorAditivoItem);
    }

    public async Task<List<AnexoDto>> ListarAnexosMedicaoAsync(int contratoId, int medicaoId)
    {
        await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        return await _context.MedicaoBmAnexos
            .Where(a => a.MedicaoBmId == medicaoId)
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

    public async Task<AnexoDto> AdicionarAnexoMedicaoAsync(int contratoId, int medicaoId, AdicionarAnexoDto dto)
    {
        await BuscarMedicaoOuFalhar(contratoId, medicaoId);
        AnexoValidator.Validar(dto.TipoConteudo, dto.Conteudo.Length);

        var anexo = new MedicaoBmAnexo
        {
            MedicaoBmId = medicaoId,
            NomeArquivo = dto.NomeArquivo,
            TipoConteudo = dto.TipoConteudo,
            Tamanho = dto.Conteudo.Length,
            Conteudo = dto.Conteudo,
            DataUpload = _timeProvider.GetUtcNow().UtcDateTime,
        };

        _context.MedicaoBmAnexos.Add(anexo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Anexo {AnexoId} adicionado ao BM {MedicaoId} do contrato {ContratoId}", anexo.Id, medicaoId, contratoId);

        return new AnexoDto
        {
            Id = anexo.Id,
            NomeArquivo = anexo.NomeArquivo,
            TipoConteudo = anexo.TipoConteudo,
            Tamanho = anexo.Tamanho,
            DataUpload = anexo.DataUpload,
        };
    }

    public async Task<AnexoArquivoDto> ObterAnexoMedicaoAsync(int contratoId, int medicaoId, int anexoId)
    {
        await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        var anexo = await _context.MedicaoBmAnexos
            .FirstOrDefaultAsync(a => a.Id == anexoId && a.MedicaoBmId == medicaoId)
            ?? throw new NotFoundException($"Anexo {anexoId} não encontrado.");

        return new AnexoArquivoDto
        {
            NomeArquivo = anexo.NomeArquivo,
            TipoConteudo = anexo.TipoConteudo,
            Conteudo = anexo.Conteudo,
        };
    }

    public async Task ExcluirAnexoMedicaoAsync(int contratoId, int medicaoId, int anexoId)
    {
        await BuscarMedicaoOuFalhar(contratoId, medicaoId);

        var anexo = await _context.MedicaoBmAnexos
            .FirstOrDefaultAsync(a => a.Id == anexoId && a.MedicaoBmId == medicaoId)
            ?? throw new NotFoundException($"Anexo {anexoId} não encontrado.");

        _context.MedicaoBmAnexos.Remove(anexo);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Anexo {AnexoId} excluído do BM {MedicaoId} do contrato {ContratoId}", anexoId, medicaoId, contratoId);
    }

    private async Task<MedicaoBm> BuscarMedicaoOuFalhar(int contratoId, int medicaoId)
    {
        var medicao = await _context.MedicaoBms
            .Include(m => m.Itens).ThenInclude(i => i.RateiosUa).ThenInclude(r => r.UnidadeOrcamentaria)
            .Include(m => m.Acertos)
            .Include(m => m.Impostos)
            .Include(m => m.Aprovador)
            .FirstOrDefaultAsync(m => m.Id == medicaoId && m.ContratoId == contratoId)
            ?? throw new NotFoundException($"BM {medicaoId} não encontrado.");

        return medicao;
    }

    private static void ValidarMedicaoConfig(string tipoMedicao, string? metodoProRata)
    {
        if (!TiposMedicaoValidos.Contains(tipoMedicao))
        {
            throw new BusinessRuleException("Tipo de medição inválido.");
        }

        if (metodoProRata is not null && !MetodosProRataValidos.Contains(metodoProRata))
        {
            throw new BusinessRuleException("Método de pró-rata inválido.");
        }
    }

    // Só os aditivos com Status = Formalizado entram nesta soma — "Previsto" nunca altera
    // oficialmente valor/vigência (só quando formalizado passa a valer).
    private static decimal CalcularValorAtual(Contrato contrato, List<Aditivo>? aditivosFormalizados)
    {
        if (aditivosFormalizados is null || aditivosFormalizados.Count == 0)
        {
            return contrato.ValorOriginal;
        }

        var delta = aditivosFormalizados.Sum(a =>
            (a.DeltaValor ?? 0) + (a.PercentualReajuste is null ? 0 : contrato.ValorOriginal * a.PercentualReajuste.Value / 100));

        return Math.Round(contrato.ValorOriginal + delta, 2);
    }

    private static DateOnly CalcularVigenciaFimAtual(Contrato contrato, List<Aditivo>? aditivosFormalizados)
    {
        var maiorNovaData = aditivosFormalizados?
            .Where(a => a.NovaDataFimVigencia is not null)
            .Select(a => a.NovaDataFimVigencia!.Value)
            .DefaultIfEmpty(contrato.DataFimVigenciaOriginal)
            .Max() ?? contrato.DataFimVigenciaOriginal;

        return maiorNovaData > contrato.DataFimVigenciaOriginal ? maiorNovaData : contrato.DataFimVigenciaOriginal;
    }

    private async Task<Dictionary<int, List<Aditivo>>> ObterAditivosFormalizadosPorContratoAsync(IEnumerable<int> contratoIds)
    {
        var aditivos = await _context.Aditivos
            .Where(a => contratoIds.Contains(a.ContratoId) && a.Status == AditivoStatus.Formalizado)
            .ToListAsync();

        return aditivos.GroupBy(a => a.ContratoId).ToDictionary(g => g.Key, g => g.ToList());
    }

    private async Task<Contrato> BuscarOuFalhar(int id)
    {
        var contrato = await _context.Contratos.FindAsync(id);
        if (contrato is null)
        {
            throw new NotFoundException($"Contrato {id} não encontrado.");
        }

        return contrato;
    }

    private async Task<Contrato> BuscarComItensOuFalhar(int id)
    {
        var contrato = await _context.Contratos
            .Include(c => c.Fornecedor)
            .Include(c => c.Itens)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (contrato is null)
        {
            throw new NotFoundException($"Contrato {id} não encontrado.");
        }

        return contrato;
    }

    private static ContratoDto ParaDto(Contrato c, List<Aditivo>? aditivosFormalizados) => new()
    {
        Id = c.Id,
        Numero = c.Numero,
        FornecedorId = c.FornecedorId,
        FornecedorNome = c.Fornecedor.Nome,
        Objeto = c.Objeto,
        Natureza = c.Natureza,
        DataAssinatura = c.DataAssinatura,
        DataInicioVigencia = c.DataInicioVigencia,
        DataFimVigenciaOriginal = c.DataFimVigenciaOriginal,
        DataFimVigenciaAtual = CalcularVigenciaFimAtual(c, aditivosFormalizados),
        ValorOriginal = c.ValorOriginal,
        ValorAtual = CalcularValorAtual(c, aditivosFormalizados),
        Status = c.Status,
        Observacoes = c.Observacoes,
        ContatoAprovacaoNome = c.ContatoAprovacaoNome,
        ContatoAprovacaoEmail = c.ContatoAprovacaoEmail,
        PrazoPagamento = c.PrazoPagamento,
        QuantidadeItens = c.Itens.Count,
        DataCriacao = c.DataCriacao,
        DataAtualizacao = c.DataAtualizacao,
    };

    private static ContratoItemDto ParaItemDto(ContratoItem i) => new()
    {
        Id = i.Id,
        ContratoId = i.ContratoId,
        Codigo = i.Codigo,
        Descricao = i.Descricao,
        Unidade = i.Unidade,
        QuantidadeContratada = i.QuantidadeContratada,
        ValorUnitario = i.ValorUnitario,
        ValorTotal = i.QuantidadeContratada * i.ValorUnitario,
    };

    private static ContratoMedicaoConfigDto ParaMedicaoConfigDto(ContratoMedicaoConfig m) => new()
    {
        TipoMedicao = m.TipoMedicao,
        DiaInicioPeriodo = m.DiaInicioPeriodo,
        DiaFimPeriodo = m.DiaFimPeriodo,
        ExigeBm = m.ExigeBm,
        ExigeAprovacao = m.ExigeAprovacao,
        ExigeAssinatura = m.ExigeAssinatura,
        PermiteProRata = m.PermiteProRata,
        MetodoProRata = m.MetodoProRata,
        DiasAntecedenciaAlerta = m.DiasAntecedenciaAlerta,
    };

    private static ContratoFaturamentoConfigDto ParaFaturamentoConfigDto(ContratoFaturamentoConfig f) => new()
    {
        DiaInicialJanelaNf = f.DiaInicialJanelaNf,
        DiaFinalJanelaNf = f.DiaFinalJanelaNf,
        ExigeBmAprovado = f.ExigeBmAprovado,
        ExigeBmAssinado = f.ExigeBmAssinado,
        PrazoPagamentoDias = f.PrazoPagamentoDias,
    };

    private static AditivoDto ParaAditivoDto(Aditivo a) => new()
    {
        Id = a.Id,
        ContratoId = a.ContratoId,
        Numero = a.Numero,
        Descricao = a.Descricao,
        DataAssinatura = a.DataAssinatura,
        DataEfeito = a.DataEfeito,
        DeltaValor = a.DeltaValor,
        NovaDataFimVigencia = a.NovaDataFimVigencia,
        PercentualReajuste = a.PercentualReajuste,
        Status = a.Status,
        DataFormalizacao = a.DataFormalizacao,
        Observacao = a.Observacao,
        DataCriacao = a.DataCriacao,
        Itens = a.Itens.Select(ParaAditivoItemDto).ToList(),
    };

    private static AditivoItemDto ParaAditivoItemDto(AditivoItem i) => new()
    {
        Id = i.Id,
        ContratoItemId = i.ContratoItemId,
        DescricaoContratoItem = i.ContratoItem?.Descricao,
        AditivoItemOrigemId = i.AditivoItemOrigemId,
        DescricaoItemOrigem = i.AditivoItemOrigem?.DescricaoNovoItem,
        DescricaoNovoItem = i.DescricaoNovoItem,
        CodigoNovoItem = i.CodigoNovoItem,
        UnidadeNovoItem = i.UnidadeNovoItem,
        DeltaQuantidade = i.DeltaQuantidade,
        NovoValorUnitario = i.NovoValorUnitario,
    };

    private static MedicaoBmDto ParaMedicaoBmDto(MedicaoBm m) => new()
    {
        Id = m.Id,
        ContratoId = m.ContratoId,
        Numero = m.Numero,
        NumeroReferencia = m.NumeroReferencia,
        PeriodoInicio = m.PeriodoInicio,
        PeriodoFim = m.PeriodoFim,
        DataEnvio = m.DataEnvio,
        Status = m.Status,
        AprovadorId = m.AprovadorId,
        AprovadorNome = m.Aprovador?.Nome,
        ObservacaoAprovador = m.ObservacaoAprovador,
        DataDecisao = m.DataDecisao,
        ValorTotalMedido = m.ValorTotalMedido,
        ValorTotalAcertos = m.Acertos.Sum(a => a.PrecoTotal),
        ValorTotalImpostos = m.Impostos.Sum(i => i.ValorTotal),
        ValorLiquido = m.ValorTotalMedido + m.Acertos.Sum(a => a.PrecoTotal) - m.Impostos.Sum(i => i.ValorTotal),
        Observacao = m.Observacao,
        DataCriacao = m.DataCriacao,
        Itens = m.Itens.OrderBy(i => i.ContratoItemId ?? int.MaxValue).ThenBy(i => i.AditivoItemId ?? 0).ThenBy(i => i.Id).Select(ParaMedicaoBmItemDto).ToList(),
        Acertos = m.Acertos.Select(ParaMedicaoBmAcertoDto).ToList(),
        Impostos = m.Impostos.Select(ParaMedicaoBmImpostoDto).ToList(),
    };

    private static MedicaoBmAcertoDto ParaMedicaoBmAcertoDto(MedicaoBmAcerto a) => new()
    {
        Id = a.Id,
        MedicaoBmItemId = a.MedicaoBmItemId,
        Descricao = a.Descricao,
        Unidade = a.Unidade,
        Quantidade = a.Quantidade,
        PrecoUnitario = a.PrecoUnitario,
        PrecoTotal = a.PrecoTotal,
    };

    private static MedicaoBmImpostoDto ParaMedicaoBmImpostoDto(MedicaoBmImposto i) => new()
    {
        Id = i.Id,
        MedicaoBmItemId = i.MedicaoBmItemId,
        Descricao = i.Descricao,
        Aliquota = i.Aliquota,
        Base = i.Base,
        ValorTotal = i.ValorTotal,
    };

    private static MedicaoBmItemDto ParaMedicaoBmItemDto(MedicaoBmItem i) => new()
    {
        Id = i.Id,
        ContratoItemId = i.ContratoItemId,
        AditivoItemId = i.AditivoItemId,
        DescricaoNoMomento = i.DescricaoNoMomento,
        UnidadeNoMomento = i.UnidadeNoMomento,
        QuantidadeContratadaNoMomento = i.QuantidadeContratadaNoMomento,
        QuantidadeJaMedidaAntes = i.QuantidadeJaMedidaAntes,
        SaldoAntes = i.SaldoAntes,
        QuantidadeMedidaNestaBm = i.QuantidadeMedidaNestaBm,
        SaldoDepois = i.SaldoDepois,
        ValorUnitarioNoMomento = i.ValorUnitarioNoMomento,
        ValorTotalItem = i.ValorTotalItem,
        SaldoValorAntes = i.SaldoValorAntes,
        SaldoValorDepois = i.SaldoValorDepois,
        InicioEfetivo = i.InicioEfetivo,
        FimEfetivo = i.FimEfetivo,
        DiasBase = i.DiasBase,
        DiasMedidos = i.DiasMedidos,
        PercentualProRata = i.PercentualProRata,
        AjusteManual = i.AjusteManual,
        JustificativaAjuste = i.JustificativaAjuste,
        MetodoRateioUa = i.MetodoRateioUa,
        RateioUa = i.RateiosUa.Select(r => new MedicaoBmItemRateioUaDto
        {
            UnidadeOrcamentariaId = r.UnidadeOrcamentariaId,
            UnidadeOrcamentariaCodigo = r.UnidadeOrcamentaria.Codigo,
            UnidadeOrcamentariaDescricao = r.UnidadeOrcamentaria.Descricao,
            Quantidade = r.Quantidade,
        }).ToList(),
    };
}
