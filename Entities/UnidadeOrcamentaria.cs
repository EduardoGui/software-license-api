namespace SoftwareLicense.Api.Entities;

public class UnidadeOrcamentaria
{
    public int Id { get; set; }
    public int SetorId { get; set; }
    public Setor Setor { get; set; } = null!;
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public string? Apropriacao { get; set; }
    // INDIRETO ou INSTITUCIONAL (coluna TIPO do Plano de UA).
    public string? Tipo { get; set; }
    // Códigos do ERP UAU ligados à UA; podem ser vários, um por linha (colunas "Insumo P (UAU)" e "Obra (UAU)").
    public string? InsumoUau { get; set; }
    public string? ObraUau { get; set; }
    public bool Ativa { get; set; } = true;
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
