namespace SoftwareLicense.Api.Entities;

// Controle visual: valor de um item do contrato que o terceiro faturou direto contra a Hope (não passa
// pelo BM nem pela obrigação do fornecedor do contrato). Reduz só o saldo de valor do item.
// Exatamente um entre ContratoItemId e AditivoItemId é preenchido (AditivoItemId = item novo criado por aditivo).
public class FaturamentoDireto
{
    public int Id { get; set; }
    public int ContratoId { get; set; }
    public Contrato Contrato { get; set; } = null!;
    public int? ContratoItemId { get; set; }
    public ContratoItem? ContratoItem { get; set; }
    public int? AditivoItemId { get; set; }
    public AditivoItem? AditivoItem { get; set; }
    public string FornecedorNome { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public string NumeroNota { get; set; } = string.Empty;
    public DateOnly DataEmissao { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
