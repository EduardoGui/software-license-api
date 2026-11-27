namespace SoftwareLicense.Api.DTOs;

public class FaturamentoDiretoDto
{
    public int Id { get; set; }
    public int? ContratoItemId { get; set; }
    public int? AditivoItemId { get; set; }
    public string FornecedorNome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public string NumeroNota { get; set; } = string.Empty;
    public DateOnly DataEmissao { get; set; }
}
