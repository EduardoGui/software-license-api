using System.ComponentModel.DataAnnotations;

namespace SoftwareLicense.Api.DTOs;

public class DefinirValorUnitarioDto
{
    [Required(ErrorMessage = "Valor unitário é obrigatório.")]
    [Range(0, double.MaxValue, ErrorMessage = "Valor unitário não pode ser negativo.")]
    public decimal? ValorUnitario { get; set; }
}
