namespace SoftwareLicense.Api.DTOs;

public class EspelhoLocacaoFiltroDto
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public string? FornecedorNome { get; set; }
    // Nº do BM exibido no cabeçalho (ex.: "010"). Livre: o espelho pode ser gerado antes do BM existir.
    public string? NumeroBm { get; set; }
    public DateOnly? DataEmissao { get; set; }
    // MesComercial30 (padrão, como no espelho enviado ao fornecedor) ou DiasCorridos.
    public string? Metodo { get; set; }
}

public class EspelhoLocacaoDto
{
    public int Ano { get; set; }
    public int Mes { get; set; }
    public string Subcontratado { get; set; } = string.Empty;
    public string? NumeroBm { get; set; }
    public DateOnly DataEmissao { get; set; }
    public DateOnly PeriodoInicio { get; set; }
    public DateOnly PeriodoFim { get; set; }
    public string Metodo { get; set; } = string.Empty;
    public int DiasBase { get; set; }
    public List<EspelhoLocacaoGrupoDto> Grupos { get; set; } = [];
    public List<EspelhoLocacaoAvulsoDto> Avulsos { get; set; } = [];
    public decimal TotalAvulsos { get; set; }
    public decimal TotalBruto { get; set; }
    public List<EspelhoLocacaoBackupDto> Backups { get; set; } = [];
    public List<string> Avisos { get; set; } = [];
}

public class EspelhoLocacaoGrupoDto
{
    public string Titulo { get; set; } = string.Empty;
    public List<EspelhoLocacaoLinhaDto> Linhas { get; set; } = [];
    public decimal Subtotal { get; set; }
}

public class EspelhoLocacaoLinhaDto
{
    public int Item { get; set; }
    public int EquipamentoId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    // Marca + modelo do equipamento (ex.: "Dell Latitude 3420").
    public string Equipamento { get; set; } = string.Empty;
    // Primeiro nome (com inicial do sobrenome quando há homônimos); "-" quando está sem usuário.
    public string Responsavel { get; set; } = string.Empty;
    public string? ResponsavelNome { get; set; }
    public bool SemUsuario { get; set; }
    public string? Patrimonio { get; set; }
    public string Unidade { get; set; } = "mês";
    public DateOnly? Mobilizacao { get; set; }
    public DateOnly? Desmobilizacao { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    public decimal Quantidade { get; set; }
    public decimal ValorMensal { get; set; }
    public decimal ValorUnitario { get; set; }
    public decimal Total { get; set; }
}

public class EspelhoLocacaoAvulsoDto
{
    public int Item { get; set; }
    public int Id { get; set; }
    public DateOnly Data { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}

public class EspelhoLocacaoBackupDto
{
    public int Item { get; set; }
    public int EquipamentoId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public string? Patrimonio { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fim { get; set; }
    // true: ainda em Backup no fim do período (verde); false: saiu do Backup ou foi devolvida dentro do mês (cinza).
    public bool EmAberto { get; set; }
}
