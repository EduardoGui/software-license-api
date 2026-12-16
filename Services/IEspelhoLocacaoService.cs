using SoftwareLicense.Api.DTOs;

namespace SoftwareLicense.Api.Services;

public interface IEspelhoLocacaoService
{
    Task<EspelhoLocacaoDto> GerarAsync(EspelhoLocacaoFiltroDto filtro);
    byte[] GerarExcel(EspelhoLocacaoDto espelho);
    byte[] GerarPdf(EspelhoLocacaoDto espelho);
}
