namespace SoftwareLicense.Api.DTOs;

public class EquipamentoDto
{
    public int Id { get; set; }
    public int TipoEquipamentoId { get; set; }
    public string TipoEquipamentoNome { get; set; } = string.Empty;
    public int? NotaFiscalItemId { get; set; }
    public int? NotaFiscalEntradaId { get; set; }
    public string? NumeroNotaFiscal { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? NumeroSerie { get; set; }
    public string? Patrimonio { get; set; }
    public string Origem { get; set; } = string.Empty;
    public string? FornecedorNome { get; set; }
    // Data da nota fiscal de entrada - existe pra Locado e Comprado (diferente de
    // DataInicioContrato, que só faz sentido conceitualmente pra locação).
    public DateOnly? DataChegada { get; set; }
    public decimal? ValorMensal { get; set; }
    public DateOnly? DataInicioContrato { get; set; }
    public string? NumeroRomaneio { get; set; }
    public int? GrupoLocacaoId { get; set; }
    public string? GrupoLocacaoTitulo { get; set; }
    public DateOnly? DataFimContrato { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateOnly? DataBaixa { get; set; }
    public string? NumeroNotaSaida { get; set; }
    public string? Observacao { get; set; }
    public int? UsuarioAtualId { get; set; }
    public string? UsuarioAtualNome { get; set; }
    // Em reserva: a máquina existe, mas não está com ninguém e não é cobrada.
    public bool EmBackup { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
