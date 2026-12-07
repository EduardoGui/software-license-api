namespace SoftwareLicense.Api.DTOs;

// Descrição de um item/despesa já lançado e a UA que foi escolhida para ele (base da busca inteligente de UA).
// Uma linha por (descrição, UA); lançamentos repetidos com a mesma descrição são agrupados em Usos.
public class UnidadeOrcamentariaHistoricoDto
{
    public int UnidadeOrcamentariaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    // "Medicao", "OrdemCompra" ou "DespesaAvulsa".
    public string Origem { get; set; } = string.Empty;
    public string? FornecedorNome { get; set; }
    public int Usos { get; set; }
    public DateTime UltimoUso { get; set; }
}
