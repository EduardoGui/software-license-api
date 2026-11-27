using System.ComponentModel.DataAnnotations;

namespace SoftwareLicense.Api.DTOs;

public class CreateFaturamentoDiretoDto
{
    // Informar exatamente um dos dois: item do contrato original ou item novo criado por aditivo.
    public int? ContratoItemId { get; set; }
    public int? AditivoItemId { get; set; }

    [Required(ErrorMessage = "Informe o fornecedor.")]
    [MaxLength(200)]
    public string FornecedorNome { get; set; } = string.Empty;

    [Range(0.01, 999999999.99, ErrorMessage = "O valor deve ser maior que zero.")]
    public decimal Valor { get; set; }

    [Required(ErrorMessage = "Informe o número da nota.")]
    [MaxLength(50)]
    public string NumeroNota { get; set; } = string.Empty;

    public DateOnly DataEmissao { get; set; }
}
