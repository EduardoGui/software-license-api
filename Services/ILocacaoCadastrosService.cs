using SoftwareLicense.Api.DTOs;

namespace SoftwareLicense.Api.Services;

public interface ILocacaoCadastrosService
{
    Task<List<GrupoLocacaoDto>> ListarGruposAsync();
    Task<GrupoLocacaoDto> CriarGrupoAsync(SalvarGrupoLocacaoDto dto);
    Task<GrupoLocacaoDto> AtualizarGrupoAsync(int id, SalvarGrupoLocacaoDto dto);
    Task ExcluirGrupoAsync(int id);

    Task<List<LocacaoLancamentoAvulsoDto>> ListarLancamentosAsync(int ano, int mes, string? fornecedorNome);
    Task<LocacaoLancamentoAvulsoDto> CriarLancamentoAsync(SalvarLocacaoLancamentoAvulsoDto dto);
    Task<LocacaoLancamentoAvulsoDto> AtualizarLancamentoAsync(int id, SalvarLocacaoLancamentoAvulsoDto dto);
    Task ExcluirLancamentoAsync(int id);
}
