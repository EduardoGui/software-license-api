using SoftwareLicense.Api.DTOs;

namespace SoftwareLicense.Api.Services;

public interface INotaFiscalEntradaService
{
    Task<List<NotaFiscalEntradaDto>> GetAllAsync(NotaFiscalEntradaFiltroDto filtro);
    Task<NotaFiscalEntradaDetalheDto> GetByIdAsync(int id);
    Task<NotaFiscalEntradaDto> CreateAsync(CreateNotaFiscalEntradaDto dto);
    Task<NotaFiscalItemDto> AdicionarItemAsync(int notaFiscalEntradaId, CreateNotaFiscalItemDto dto);
    Task<NotaFiscalItemDto> DefinirRateioUaAsync(int notaFiscalEntradaId, int itemId, DefinirRateioUaDto dto);
    Task<NotaFiscalItemDto> DefinirValorUnitarioAsync(int notaFiscalEntradaId, int itemId, DefinirValorUnitarioDto dto);
    Task<List<AnexoDto>> ListarAnexosAsync(int notaFiscalEntradaId);
    Task<AnexoDto> AdicionarAnexoAsync(int notaFiscalEntradaId, AdicionarAnexoDto dto);
    Task<AnexoArquivoDto> ObterAnexoAsync(int notaFiscalEntradaId, int anexoId);
    Task ExcluirAnexoAsync(int notaFiscalEntradaId, int anexoId);
}
