using System.ComponentModel.DataAnnotations;

namespace SoftwareLicense.Api.DTOs;

public class GrupoLocacaoDto
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string DescricaoLinha { get; set; } = string.Empty;
    public int Ordem { get; set; }
    public int QuantidadeEquipamentos { get; set; }
}

public class SalvarGrupoLocacaoDto
{
    [Required(ErrorMessage = "Título é obrigatório.")]
    [MaxLength(100)]
    public string Titulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrição da linha é obrigatória.")]
    [MaxLength(150)]
    public string DescricaoLinha { get; set; } = string.Empty;

    public int Ordem { get; set; }
}

public class LocacaoLancamentoAvulsoDto
{
    public int Id { get; set; }
    public string FornecedorNome { get; set; } = string.Empty;
    public DateOnly Data { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}

public class SalvarLocacaoLancamentoAvulsoDto
{
    [Required(ErrorMessage = "Fornecedor é obrigatório.")]
    [MaxLength(200)]
    public string FornecedorNome { get; set; } = string.Empty;

    [Required(ErrorMessage = "Data é obrigatória.")]
    public DateOnly Data { get; set; }

    [Required(ErrorMessage = "Descrição é obrigatória.")]
    [MaxLength(200)]
    public string Descricao { get; set; } = string.Empty;

    [Range(0.01, double.MaxValue, ErrorMessage = "Valor deve ser maior que zero.")]
    public decimal Valor { get; set; }
}
