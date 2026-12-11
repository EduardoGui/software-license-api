using SoftwareLicense.Api.DTOs;

namespace SoftwareLicense.Api.Services;

public interface IContratoService
{
    Task<List<ContratoDto>> GetAllAsync(ContratoFiltroDto filtro);
    Task<ContratoDetalheDto> GetByIdAsync(int id);
    Task<ContratoDto> CreateAsync(CreateContratoDto dto);
    Task<ContratoDto> UpdateAsync(int id, UpdateContratoDto dto);
    Task<ContratoItemDto> AtualizarDescricaoItemAsync(int contratoId, int itemId, AtualizarDescricaoContratoItemDto dto);
    Task<ContratoItemDto> AdicionarItemAsync(int contratoId, CreateContratoItemDto dto);
    Task<ContratoItemDto> AtualizarItemAsync(int contratoId, int itemId, UpdateContratoItemDto dto);
    Task ExcluirItemAsync(int contratoId, int itemId);
    Task<ContratoMedicaoConfigDto> AtualizarMedicaoConfigAsync(int id, UpdateContratoMedicaoConfigDto dto);
    Task<ContratoFaturamentoConfigDto> AtualizarFaturamentoConfigAsync(int id, UpdateContratoFaturamentoConfigDto dto);
    Task<List<AnexoDto>> ListarAnexosAsync(int contratoId);
    Task<AnexoDto> AdicionarAnexoAsync(int contratoId, AdicionarAnexoDto dto);
    Task<AnexoArquivoDto> ObterAnexoAsync(int contratoId, int anexoId);
    Task ExcluirAnexoAsync(int contratoId, int anexoId);
    Task<List<AditivoDto>> ListarAditivosAsync(int contratoId);
    Task<AditivoDto> CriarAditivoAsync(int contratoId, CreateAditivoDto dto);
    Task<AditivoDto> FormalizarAditivoAsync(int contratoId, int aditivoId);
    Task<FaturamentoDiretoDto> CriarFaturamentoDiretoAsync(int contratoId, CreateFaturamentoDiretoDto dto);
    Task<FaturamentoDiretoDto> AtualizarFaturamentoDiretoAsync(int contratoId, int faturamentoId, UpdateFaturamentoDiretoDto dto);
    Task ExcluirFaturamentoDiretoAsync(int contratoId, int faturamentoId);
    Task<List<MedicaoBmDto>> ListarMedicoesAsync(int contratoId);
    Task<MedicaoBmDto> ObterMedicaoAsync(int contratoId, int medicaoId);
    Task<MedicaoBmDto> CriarMedicaoBmAsync(int contratoId, CreateMedicaoBmDto dto);
    Task<MedicaoBmDto> AtualizarMedicaoBmAsync(int contratoId, int medicaoId, UpdateMedicaoBmDto dto);
    Task<MedicaoBmItemDto> DefinirRateioUaAsync(int contratoId, int medicaoId, int itemId, DefinirRateioUaDto dto);
    Task ExcluirMedicaoBmAsync(int contratoId, int medicaoId);
    Task<MedicaoBmDto> AprovarMedicaoBmAsync(int contratoId, int medicaoId, int? aprovadorUsuarioId);
    Task<MedicaoBmDto> ReverterAprovacaoMedicaoBmAsync(int contratoId, int medicaoId);
    Task<MedicaoBmDto> ReprovarMedicaoBmAsync(int contratoId, int medicaoId, int? aprovadorUsuarioId, ReprovarMedicaoBmDto dto);
    Task<List<ContratoSaldoItemDto>> ObterSaldoAsync(int contratoId);
    Task<List<AnexoDto>> ListarAnexosMedicaoAsync(int contratoId, int medicaoId);
    Task<AnexoDto> AdicionarAnexoMedicaoAsync(int contratoId, int medicaoId, AdicionarAnexoDto dto);
    Task<AnexoArquivoDto> ObterAnexoMedicaoAsync(int contratoId, int medicaoId, int anexoId);
    Task ExcluirAnexoMedicaoAsync(int contratoId, int medicaoId, int anexoId);
}
