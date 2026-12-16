namespace SoftwareLicense.Api.Entities;

// Grupo de cobrança do espelho de medição de locação (ex.: "Notebook I5", "Monitor").
public class GrupoLocacao
{
    public int Id { get; set; }
    // Título da seção no espelho, ex.: "LOCAÇÃO DE NOTEBOOKS".
    public string Titulo { get; set; } = string.Empty;
    // Descrição de cada linha da seção, ex.: "Locação de Notebook I5".
    public string DescricaoLinha { get; set; } = string.Empty;
    public int Ordem { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime DataAtualizacao { get; set; }
}
