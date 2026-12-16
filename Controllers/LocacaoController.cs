using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SoftwareLicense.Api.DTOs;
using SoftwareLicense.Api.Services;

namespace SoftwareLicense.Api.Controllers;

[ApiController]
[Route("api/locacao")]
[Authorize(Roles = Roles.Administrador)]
public class LocacaoController : ControllerBase
{
    private readonly IEspelhoLocacaoService _espelhoService;
    private readonly ILocacaoCadastrosService _cadastrosService;

    public LocacaoController(IEspelhoLocacaoService espelhoService, ILocacaoCadastrosService cadastrosService)
    {
        _espelhoService = espelhoService;
        _cadastrosService = cadastrosService;
    }

    // formato: omitido = JSON (tela); "xlsx" ou "pdf" = arquivo no layout do espelho de medição.
    [HttpGet("espelho")]
    public async Task<IActionResult> Espelho([FromQuery] EspelhoLocacaoFiltroDto filtro, [FromQuery] string? formato)
    {
        var espelho = await _espelhoService.GerarAsync(filtro);
        var nomeBase = $"Espelho de Medição {espelho.Subcontratado} {espelho.Mes:D2} {espelho.Ano}";

        if (string.Equals(formato, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            return File(_espelhoService.GerarExcel(espelho), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{nomeBase}.xlsx");
        }

        if (string.Equals(formato, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return File(_espelhoService.GerarPdf(espelho), "application/pdf", $"{nomeBase}.pdf");
        }

        return Ok(espelho);
    }

    [HttpGet("grupos")]
    public async Task<ActionResult<List<GrupoLocacaoDto>>> Grupos() => Ok(await _cadastrosService.ListarGruposAsync());

    [HttpPost("grupos")]
    public async Task<ActionResult<GrupoLocacaoDto>> CriarGrupo(SalvarGrupoLocacaoDto dto) => Ok(await _cadastrosService.CriarGrupoAsync(dto));

    [HttpPut("grupos/{id:int}")]
    public async Task<ActionResult<GrupoLocacaoDto>> AtualizarGrupo(int id, SalvarGrupoLocacaoDto dto) => Ok(await _cadastrosService.AtualizarGrupoAsync(id, dto));

    [HttpDelete("grupos/{id:int}")]
    public async Task<IActionResult> ExcluirGrupo(int id)
    {
        await _cadastrosService.ExcluirGrupoAsync(id);
        return NoContent();
    }

    [HttpGet("lancamentos")]
    public async Task<ActionResult<List<LocacaoLancamentoAvulsoDto>>> Lancamentos([FromQuery] int ano, [FromQuery] int mes, [FromQuery] string? fornecedorNome)
        => Ok(await _cadastrosService.ListarLancamentosAsync(ano, mes, fornecedorNome));

    [HttpPost("lancamentos")]
    public async Task<ActionResult<LocacaoLancamentoAvulsoDto>> CriarLancamento(SalvarLocacaoLancamentoAvulsoDto dto)
        => Ok(await _cadastrosService.CriarLancamentoAsync(dto));

    [HttpPut("lancamentos/{id:int}")]
    public async Task<ActionResult<LocacaoLancamentoAvulsoDto>> AtualizarLancamento(int id, SalvarLocacaoLancamentoAvulsoDto dto)
        => Ok(await _cadastrosService.AtualizarLancamentoAsync(id, dto));

    [HttpDelete("lancamentos/{id:int}")]
    public async Task<IActionResult> ExcluirLancamento(int id)
    {
        await _cadastrosService.ExcluirLancamentoAsync(id);
        return NoContent();
    }
}
