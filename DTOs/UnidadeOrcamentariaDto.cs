namespace SoftwareLicense.Api.DTOs;

public class UnidadeOrcamentariaDto
{
    public int Id { get; set; }
    public int SetorId { get; set; }
    public string SetorNome { get; set; } = string.Empty;
    // SetorNome separado nas duas colunas do Plano de UA: "GERÊNCIA X - SETOR" vira Gerencia e Setor; sem " - ", os dois iguais.
    public string Gerencia { get; set; } = string.Empty;
    public string Setor { get; set; } = string.Empty;
    public string? Tipo { get; set; }
    public string? InsumoUau { get; set; }
    public string? ObraUau { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string? Apropriacao { get; set; }
    public bool Ativa { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
