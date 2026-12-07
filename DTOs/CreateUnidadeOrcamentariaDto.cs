using System.ComponentModel.DataAnnotations;

namespace SoftwareLicense.Api.DTOs;

public class CreateUnidadeOrcamentariaDto
{
    [Required(ErrorMessage = "Setor é obrigatório.")]
    public int SetorId { get; set; }

    [Required(ErrorMessage = "Código é obrigatório.")]
    [MaxLength(30)]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrição é obrigatória.")]
    [MaxLength(200)]
    public string Descricao { get; set; } = string.Empty;

    public string? Apropriacao { get; set; }

    // INDIRETO ou INSTITUCIONAL.
    [MaxLength(30)]
    public string? Tipo { get; set; }

    // Códigos do UAU, um por linha.
    [MaxLength(500)]
    public string? InsumoUau { get; set; }

    [MaxLength(300)]
    public string? ObraUau { get; set; }

    public bool Ativa { get; set; } = true;
}
