namespace SoftwareLicense.Api.Entities;

// Cobrança avulsa que entra no espelho de medição de locação do mês (ex.: frete de entrega).
public class LocacaoLancamentoAvulso
{
    public int Id { get; set; }
    public string FornecedorNome { get; set; } = string.Empty;
    public DateOnly Data { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
