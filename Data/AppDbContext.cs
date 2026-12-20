using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SoftwareLicense.Api.Entities;
using SoftwareLicense.Api.Services;

namespace SoftwareLicense.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Setor> Setores => Set<Setor>();
    public DbSet<SetorAprovador> SetorAprovadores => Set<SetorAprovador>();
    public DbSet<UnidadeOrcamentaria> UnidadesOrcamentarias => Set<UnidadeOrcamentaria>();
    public DbSet<Feriado> Feriados => Set<Feriado>();
    public DbSet<PoliticaFerias> PoliticasFerias => Set<PoliticaFerias>();
    public DbSet<PeriodoFerias> PeriodosFerias => Set<PeriodoFerias>();
    public DbSet<MovimentacaoSaldoFerias> MovimentacoesSaldoFerias => Set<MovimentacaoSaldoFerias>();
    public DbSet<ProgramacaoFerias> ProgramacoesFerias => Set<ProgramacaoFerias>();
    public DbSet<RecessoCorporativo> RecessosCorporativos => Set<RecessoCorporativo>();
    public DbSet<RecessoColaborador> RecessosColaborador => Set<RecessoColaborador>();
    public DbSet<TipoDespesa> TiposDespesa => Set<TipoDespesa>();
    public DbSet<ReembolsoDespesa> ReembolsosDespesa => Set<ReembolsoDespesa>();
    public DbSet<ReembolsoDespesaItem> ReembolsoDespesaItens => Set<ReembolsoDespesaItem>();
    public DbSet<ReembolsoDespesaItemAnexo> ReembolsoDespesaItemAnexos => Set<ReembolsoDespesaItemAnexo>();
    public DbSet<EmailNotificacaoReembolso> EmailsNotificacaoReembolso => Set<EmailNotificacaoReembolso>();
    public DbSet<EmailPagamentoFinanceiro> EmailsPagamentoFinanceiro => Set<EmailPagamentoFinanceiro>();
    public DbSet<Local> Locais => Set<Local>();
    public DbSet<Licenca> Licencas => Set<Licenca>();
    public DbSet<LicencaValor> LicencaValores => Set<LicencaValor>();
    public DbSet<UsuarioLicenca> UsuarioLicencas => Set<UsuarioLicenca>();
    public DbSet<TipoEquipamento> TiposEquipamento => Set<TipoEquipamento>();
    public DbSet<NotaFiscalEntrada> NotasFiscaisEntrada => Set<NotaFiscalEntrada>();
    public DbSet<NotaFiscalItem> NotasFiscaisItens => Set<NotaFiscalItem>();
    public DbSet<Equipamento> Equipamentos => Set<Equipamento>();
    public DbSet<GrupoLocacao> GruposLocacao => Set<GrupoLocacao>();
    public DbSet<LocacaoLancamentoAvulso> LocacaoLancamentosAvulsos => Set<LocacaoLancamentoAvulso>();
    public DbSet<EquipamentoAlocacao> EquipamentoAlocacoes => Set<EquipamentoAlocacao>();
    public DbSet<EquipamentoAnexo> EquipamentoAnexos => Set<EquipamentoAnexo>();
    public DbSet<UsuarioAnexo> UsuarioAnexos => Set<UsuarioAnexo>();
    public DbSet<NotaFiscalEntradaAnexo> NotaFiscalEntradaAnexos => Set<NotaFiscalEntradaAnexo>();
    public DbSet<TipoPatrimonio> TiposPatrimonio => Set<TipoPatrimonio>();
    public DbSet<PatrimonioItem> PatrimonioItens => Set<PatrimonioItem>();
    public DbSet<PatrimonioItemAnexo> PatrimonioItemAnexos => Set<PatrimonioItemAnexo>();
    public DbSet<LogAuditoria> LogsAuditoria => Set<LogAuditoria>();
    public DbSet<EmpresaPj> EmpresasPj => Set<EmpresaPj>();
    public DbSet<Dependente> Dependentes => Set<Dependente>();
    public DbSet<PlanoSaudeCusto> PlanoSaudeCustos => Set<PlanoSaudeCusto>();
    public DbSet<NotaDebitoPj> NotasDebitoPj => Set<NotaDebitoPj>();
    public DbSet<NotaDebitoPjItem> NotasDebitoPjItens => Set<NotaDebitoPjItem>();
    public DbSet<NotaDebitoPjAnexo> NotasDebitoPjAnexos => Set<NotaDebitoPjAnexo>();
    public DbSet<FaturaOperadoraSaude> FaturasOperadoraSaude => Set<FaturaOperadoraSaude>();
    public DbSet<FaturaOperadoraSaudeAnexo> FaturasOperadoraSaudeAnexos => Set<FaturaOperadoraSaudeAnexo>();
    public DbSet<Fornecedor> Fornecedores => Set<Fornecedor>();
    public DbSet<TarefaRecorrente> TarefasRecorrentes => Set<TarefaRecorrente>();
    public DbSet<TarefaOcorrencia> TarefaOcorrencias => Set<TarefaOcorrencia>();
    public DbSet<Contrato> Contratos => Set<Contrato>();
    public DbSet<ContratoItem> ContratoItens => Set<ContratoItem>();
    public DbSet<ContratoMedicaoConfig> ContratoMedicaoConfigs => Set<ContratoMedicaoConfig>();
    public DbSet<ContratoFaturamentoConfig> ContratoFaturamentoConfigs => Set<ContratoFaturamentoConfig>();
    public DbSet<ContratoAnexo> ContratoAnexos => Set<ContratoAnexo>();
    public DbSet<Aditivo> Aditivos => Set<Aditivo>();
    public DbSet<AditivoItem> AditivoItens => Set<AditivoItem>();
    public DbSet<FaturamentoDireto> FaturamentosDiretos => Set<FaturamentoDireto>();
    public DbSet<MedicaoBm> MedicaoBms => Set<MedicaoBm>();
    public DbSet<MedicaoBmItem> MedicaoBmItens => Set<MedicaoBmItem>();
    public DbSet<MedicaoBmItemRateioUa> MedicaoBmItemRateiosUa => Set<MedicaoBmItemRateioUa>();
    public DbSet<MedicaoBmAnexo> MedicaoBmAnexos => Set<MedicaoBmAnexo>();
    public DbSet<MedicaoBmAcerto> MedicaoBmAcertos => Set<MedicaoBmAcerto>();
    public DbSet<MedicaoBmImposto> MedicaoBmImpostos => Set<MedicaoBmImposto>();
    public DbSet<OrdemCompra> OrdensCompra => Set<OrdemCompra>();
    public DbSet<OrdemCompraItem> OrdemCompraItens => Set<OrdemCompraItem>();
    public DbSet<OrdemCompraItemRateioUa> OrdemCompraItemRateiosUa => Set<OrdemCompraItemRateioUa>();
    public DbSet<DespesaAvulsaRateioUa> DespesaAvulsaRateiosUa => Set<DespesaAvulsaRateioUa>();
    public DbSet<NotaFiscalItemRateioUa> NotaFiscalItemRateiosUa => Set<NotaFiscalItemRateioUa>();
    public DbSet<OrdemCompraAnexo> OrdemCompraAnexos => Set<OrdemCompraAnexo>();
    public DbSet<DespesaAvulsa> DespesasAvulsas => Set<DespesaAvulsa>();
    public DbSet<DespesaAvulsaAnexo> DespesaAvulsaAnexos => Set<DespesaAvulsaAnexo>();
    public DbSet<Obrigacao> Obrigacoes => Set<Obrigacao>();
    public DbSet<CampanhaEntrega> CampanhasEntrega => Set<CampanhaEntrega>();
    public DbSet<Entrega> Entregas => Set<Entrega>();
    public DbSet<EntregaItem> EntregaItens => Set<EntregaItem>();
    public DbSet<CampanhaEntregaItem> CampanhaEntregaItens => Set<CampanhaEntregaItem>();
    public DbSet<CampanhaEntregaEntrada> CampanhaEntregaEntradas => Set<CampanhaEntregaEntrada>();
    public DbSet<EntregaDevolucao> EntregaDevolucoes => Set<EntregaDevolucao>();
    public DbSet<EntregaDevolucaoItem> EntregaDevolucaoItens => Set<EntregaDevolucaoItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasOne(a => a.Usuario).WithMany().HasForeignKey(a => a.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(a => a.UsuarioId).IsUnique().HasFilter("\"UsuarioId\" IS NOT NULL");
        });

        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.Property(u => u.Nome).IsRequired().HasMaxLength(200);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(200);
            entity.Property(u => u.Observacao).HasMaxLength(1000);
            entity.Property(u => u.Cpf).HasMaxLength(20);
            entity.Property(u => u.Cargo).HasMaxLength(100);
            entity.Property(u => u.ChavePix).HasMaxLength(200);
            entity.Property(u => u.Banco).HasMaxLength(100);
            entity.Property(u => u.Agencia).HasMaxLength(20);
            entity.Property(u => u.ContaBancaria).HasMaxLength(30);
            entity.Property(u => u.Tipo).HasMaxLength(20);
            entity.HasIndex(u => u.Email).IsUnique();
            entity.HasOne(u => u.Setor).WithMany().HasForeignKey(u => u.SetorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(u => u.EmpresaPj).WithMany().HasForeignKey(u => u.EmpresaPjId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(u => u.GestorImediato).WithMany().HasForeignKey(u => u.GestorImediatoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Setor>(entity =>
        {
            entity.Property(s => s.Nome).IsRequired().HasMaxLength(100);
            entity.HasIndex(s => s.Nome).IsUnique();
        });

        modelBuilder.Entity<SetorAprovador>(entity =>
        {
            entity.HasIndex(a => new { a.SetorId, a.UsuarioId }).IsUnique();
            entity.HasOne(a => a.Setor).WithMany().HasForeignKey(a => a.SetorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Usuario).WithMany().HasForeignKey(a => a.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UnidadeOrcamentaria>(entity =>
        {
            entity.Property(u => u.Codigo).IsRequired().HasMaxLength(30);
            entity.Property(u => u.Descricao).IsRequired().HasMaxLength(200);
            entity.Property(u => u.Tipo).HasMaxLength(30);
            entity.Property(u => u.InsumoUau).HasMaxLength(500);
            entity.Property(u => u.ObraUau).HasMaxLength(300);
            entity.HasIndex(u => u.Codigo).IsUnique();
            entity.HasOne(u => u.Setor).WithMany().HasForeignKey(u => u.SetorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Feriado>(entity =>
        {
            entity.Property(f => f.Descricao).IsRequired().HasMaxLength(150);
            entity.Property(f => f.Abrangencia).IsRequired().HasMaxLength(20);
            entity.Property(f => f.Uf).HasMaxLength(2);
            entity.Property(f => f.Municipio).HasMaxLength(150);
            entity.HasIndex(f => f.Data);
        });

        modelBuilder.Entity<PoliticaFerias>(entity =>
        {
            entity.Property(p => p.TipoVinculo).HasMaxLength(20);
        });

        modelBuilder.Entity<PeriodoFerias>(entity =>
        {
            entity.HasIndex(p => p.UsuarioId);
            entity.HasOne(p => p.Usuario).WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MovimentacaoSaldoFerias>(entity =>
        {
            entity.Property(m => m.Tipo).IsRequired().HasMaxLength(30);
            entity.Property(m => m.Observacao).HasMaxLength(1000);
            entity.HasIndex(m => m.PeriodoFeriasId);
            entity.HasIndex(m => m.ProgramacaoFeriasId);
            entity.HasIndex(m => m.RecessoColaboradorId);
            entity.HasOne(m => m.PeriodoFerias).WithMany(p => p.Movimentacoes).HasForeignKey(m => m.PeriodoFeriasId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.UsuarioResponsavel).WithMany().HasForeignKey(m => m.UsuarioResponsavelId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.ProgramacaoFerias).WithMany().HasForeignKey(m => m.ProgramacaoFeriasId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.RecessoColaborador).WithMany().HasForeignKey(m => m.RecessoColaboradorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProgramacaoFerias>(entity =>
        {
            entity.Property(p => p.Status).IsRequired().HasMaxLength(20);
            entity.Property(p => p.ObservacaoAprovador).HasMaxLength(1000);
            entity.Property(p => p.Observacao).HasMaxLength(1000);
            entity.HasIndex(p => p.PeriodoFeriasId);
            entity.HasOne(p => p.PeriodoFerias).WithMany(pf => pf.ProgramacoesFerias).HasForeignKey(p => p.PeriodoFeriasId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Solicitante).WithMany().HasForeignKey(p => p.SolicitanteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Aprovador).WithMany().HasForeignKey(p => p.AprovadorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RecessoCorporativo>(entity =>
        {
            entity.Property(r => r.Nome).IsRequired().HasMaxLength(200);
            entity.Property(r => r.Status).IsRequired().HasMaxLength(20);
        });

        modelBuilder.Entity<RecessoColaborador>(entity =>
        {
            entity.Property(c => c.Situacao).IsRequired().HasMaxLength(20);
            entity.HasIndex(c => c.RecessoCorporativoId);
            entity.HasIndex(c => c.UsuarioId);
            entity.HasOne(c => c.RecessoCorporativo).WithMany(r => r.Colaboradores).HasForeignKey(c => c.RecessoCorporativoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.Usuario).WithMany().HasForeignKey(c => c.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.PeriodoFerias).WithMany().HasForeignKey(c => c.PeriodoFeriasId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TipoDespesa>(entity =>
        {
            entity.Property(t => t.Nome).IsRequired().HasMaxLength(100);
            entity.HasIndex(t => t.Nome).IsUnique();
        });

        modelBuilder.Entity<ReembolsoDespesa>(entity =>
        {
            entity.Property(r => r.Finalidade).IsRequired().HasMaxLength(300);
            entity.Property(r => r.FormaPagamento).HasMaxLength(50);
            entity.Property(r => r.Status).IsRequired().HasMaxLength(30);
            entity.Property(r => r.ObservacaoAprovador).HasMaxLength(1000);
            entity.Property(r => r.Observacao).HasMaxLength(1000);
            entity.HasIndex(r => r.UsuarioId);
            entity.HasIndex(r => r.Status);
            entity.HasOne(r => r.Usuario).WithMany().HasForeignKey(r => r.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Setor).WithMany().HasForeignKey(r => r.SetorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Aprovador).WithMany().HasForeignKey(r => r.AprovadorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Local).WithMany().HasForeignKey(r => r.LocalId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReembolsoDespesaItem>(entity =>
        {
            entity.Property(i => i.Descricao).HasMaxLength(300);
            entity.Property(i => i.NumeroDocumento).HasMaxLength(50);
            entity.Property(i => i.Valor).HasPrecision(18, 2);
            entity.HasIndex(i => i.ReembolsoDespesaId);
            entity.HasOne(i => i.ReembolsoDespesa).WithMany(r => r.Itens).HasForeignKey(i => i.ReembolsoDespesaId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.TipoDespesa).WithMany().HasForeignKey(i => i.TipoDespesaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ReembolsoDespesaItemAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.ReembolsoDespesaItemId);
            // Cascade (diferente dos outros anexos, que usam Restrict): itens de reembolso são
            // de fato apagados ao editar/excluir o reembolso, então o anexo não pode sobreviver órfão.
            entity.HasOne(a => a.ReembolsoDespesaItem).WithMany(i => i.Anexos).HasForeignKey(a => a.ReembolsoDespesaItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailNotificacaoReembolso>(entity =>
        {
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200);
            entity.Property(e => e.TipoDestinatario).IsRequired().HasMaxLength(10);
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<EmailPagamentoFinanceiro>(entity =>
        {
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200);
            entity.Property(e => e.TipoDestinatario).IsRequired().HasMaxLength(10);
            entity.HasIndex(e => e.Email).IsUnique();
        });

        modelBuilder.Entity<Local>(entity =>
        {
            entity.Property(l => l.Nome).IsRequired().HasMaxLength(100);
            entity.Property(l => l.Endereco).HasMaxLength(300);
            entity.HasIndex(l => l.Nome).IsUnique();
        });

        modelBuilder.Entity<EmpresaPj>(entity =>
        {
            entity.Property(e => e.RazaoSocial).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Cnpj).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.Cnpj).IsUnique();
        });

        modelBuilder.Entity<Dependente>(entity =>
        {
            entity.Property(d => d.Nome).IsRequired().HasMaxLength(200);
            entity.HasIndex(d => d.UsuarioId);
            entity.HasOne(d => d.Usuario).WithMany().HasForeignKey(d => d.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PlanoSaudeCusto>(entity =>
        {
            entity.Property(p => p.ValorMensal).HasPrecision(18, 2);
            entity.Property(p => p.ValorCoparticipacao).HasPrecision(18, 2);
            entity.HasIndex(p => new { p.UsuarioId, p.Ano, p.Mes });
            entity.HasIndex(p => p.DependenteId);
            entity.HasOne(p => p.Usuario).WithMany().HasForeignKey(p => p.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Dependente).WithMany().HasForeignKey(p => p.DependenteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaDebitoPj>(entity =>
        {
            entity.Property(n => n.ValorBruto).HasPrecision(18, 2);
            entity.Property(n => n.Desconto).HasPrecision(18, 2);
            entity.Property(n => n.RetencaoTributaria).HasPrecision(18, 2);
            entity.Property(n => n.OperadoraSaude).IsRequired().HasMaxLength(100);
            entity.Property(n => n.NumeroFatura).HasMaxLength(50);
            entity.Property(n => n.Descricao).HasMaxLength(500);
            entity.Property(n => n.FormaPagamento).HasMaxLength(50);
            entity.Property(n => n.CentroCusto).HasMaxLength(100);
            entity.Property(n => n.Area).HasMaxLength(100);
            entity.Property(n => n.ContaContabil).HasMaxLength(100);
            entity.Property(n => n.ProjetoContrato).HasMaxLength(100);
            entity.Property(n => n.Status).IsRequired().HasMaxLength(20);
            entity.HasIndex(n => new { n.UsuarioId, n.Ano, n.Mes }).IsUnique();
            entity.HasOne(n => n.Usuario).WithMany().HasForeignKey(n => n.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(n => n.FaturaOperadoraSaudeId);
            entity.HasOne(n => n.FaturaOperadoraSaude).WithMany(f => f.NotasDebito)
                .HasForeignKey(n => n.FaturaOperadoraSaudeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FaturaOperadoraSaude>(entity =>
        {
            entity.Property(f => f.OperadoraSaude).IsRequired().HasMaxLength(100);
            entity.Property(f => f.NumeroFatura).IsRequired().HasMaxLength(50);
            entity.Property(f => f.ValorTotal).HasPrecision(18, 2);
            entity.Property(f => f.Observacao).HasMaxLength(500);
            entity.HasIndex(f => new { f.OperadoraSaude, f.Ano, f.Mes }).IsUnique();
        });

        modelBuilder.Entity<FaturaOperadoraSaudeAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.FaturaOperadoraSaudeId);
            entity.HasOne(a => a.FaturaOperadoraSaude).WithMany().HasForeignKey(a => a.FaturaOperadoraSaudeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaDebitoPjItem>(entity =>
        {
            entity.Property(i => i.NomeBeneficiario).IsRequired().HasMaxLength(200);
            entity.Property(i => i.ValorMensalidade).HasPrecision(18, 2);
            entity.Property(i => i.ValorCoparticipacao).HasPrecision(18, 2);
            entity.HasIndex(i => i.NotaDebitoPjId);
            entity.HasOne(i => i.NotaDebitoPj).WithMany(n => n.Itens).HasForeignKey(i => i.NotaDebitoPjId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.Dependente).WithMany().HasForeignKey(i => i.DependenteId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaDebitoPjAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.NotaDebitoPjId);
            entity.HasOne(a => a.NotaDebitoPj).WithMany().HasForeignKey(a => a.NotaDebitoPjId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Licenca>(entity =>
        {
            entity.Property(l => l.Nome).IsRequired().HasMaxLength(200);
            entity.Property(l => l.Tipo).HasMaxLength(100);
            entity.Property(l => l.FormaCobranca).IsRequired().HasMaxLength(20).HasDefaultValue(LicencaFormaCobranca.PorVaga);
            entity.Property(l => l.Descricao).HasMaxLength(1000);
            entity.Property(l => l.Observacao).HasMaxLength(1000);
            entity.HasOne(l => l.NotaFiscalEntrada).WithMany().HasForeignKey(l => l.NotaFiscalEntradaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<LicencaValor>(entity =>
        {
            entity.Property(v => v.Valor).HasPrecision(18, 2);
            entity.Property(v => v.Periodicidade).IsRequired().HasMaxLength(20);
            entity.HasIndex(v => new { v.LicencaId, v.DataVigenciaInicio });
            entity.HasOne(v => v.Licenca).WithMany().HasForeignKey(v => v.LicencaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UsuarioLicenca>(entity =>
        {
            entity.Property(m => m.Observacao).HasMaxLength(1000);
            entity.HasIndex(m => m.UsuarioId);
            entity.HasIndex(m => m.LicencaId);
            entity.HasIndex(m => m.DataInicio);
            entity.HasIndex(m => m.DataFim);
            entity.HasOne(m => m.Usuario).WithMany().HasForeignKey(m => m.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.Licenca).WithMany().HasForeignKey(m => m.LicencaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TipoEquipamento>(entity =>
        {
            entity.Property(t => t.Nome).IsRequired().HasMaxLength(100);
            entity.HasIndex(t => t.Nome).IsUnique();
        });

        modelBuilder.Entity<TarefaRecorrente>(entity =>
        {
            entity.Property(t => t.Titulo).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Observacao).HasMaxLength(500);
        });

        modelBuilder.Entity<TarefaOcorrencia>(entity =>
        {
            entity.Property(o => o.Titulo).IsRequired().HasMaxLength(200);
            entity.Property(o => o.Status).IsRequired().HasMaxLength(20);
            entity.Property(o => o.Observacao).HasMaxLength(500);
            entity.HasIndex(o => new { o.TarefaRecorrenteId, o.MesReferencia }).IsUnique();
            entity.HasOne(o => o.TarefaRecorrente).WithMany(t => t.Ocorrencias).HasForeignKey(o => o.TarefaRecorrenteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(o => new { o.ContratoId, o.MesReferencia }).IsUnique();
            entity.HasOne(o => o.Contrato).WithMany().HasForeignKey(o => o.ContratoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Fornecedor>(entity =>
        {
            entity.Property(f => f.Nome).IsRequired().HasMaxLength(200);
            entity.Property(f => f.Cnpj).HasMaxLength(20);
            entity.Property(f => f.Cpf).HasMaxLength(20);
            entity.Property(f => f.Contato).HasMaxLength(150);
            entity.Property(f => f.Telefone).HasMaxLength(30);
            entity.Property(f => f.Endereco).HasMaxLength(300);
            entity.Property(f => f.InscricaoEstadual).HasMaxLength(30);
            entity.Property(f => f.InscricaoMunicipal).HasMaxLength(30);
            entity.Property(f => f.Email).HasMaxLength(200);
            entity.Property(f => f.DadosBancarios).HasMaxLength(500);
            entity.HasIndex(f => f.Nome).IsUnique();
            entity.HasIndex(f => f.Cnpj).IsUnique().HasFilter("\"Cnpj\" IS NOT NULL");
        });

        modelBuilder.Entity<NotaFiscalEntrada>(entity =>
        {
            entity.Property(n => n.Numero).IsRequired().HasMaxLength(50);
            entity.Property(n => n.Observacao).HasMaxLength(1000);
            entity.HasIndex(n => n.Numero);
            entity.HasOne(n => n.Fornecedor).WithMany().HasForeignKey(n => n.FornecedorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Contrato>(entity =>
        {
            entity.Property(c => c.Numero).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Objeto).IsRequired().HasMaxLength(500);
            entity.Property(c => c.Natureza).HasMaxLength(100);
            entity.Property(c => c.ValorOriginal).HasPrecision(18, 2);
            entity.Property(c => c.Status).IsRequired().HasMaxLength(20);
            entity.Property(c => c.Observacoes).HasMaxLength(2000);
            entity.Property(c => c.ContatoAprovacaoNome).HasMaxLength(150);
            entity.Property(c => c.ContatoAprovacaoEmail).HasMaxLength(200);
            entity.Property(c => c.PrazoPagamento).HasMaxLength(100);
            entity.HasIndex(c => c.Numero).IsUnique();
            entity.HasOne(c => c.Fornecedor).WithMany().HasForeignKey(c => c.FornecedorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ContratoItem>(entity =>
        {
            entity.Property(i => i.Codigo).HasMaxLength(50);
            entity.Property(i => i.Descricao).IsRequired().HasMaxLength(300);
            entity.Property(i => i.Unidade).IsRequired().HasMaxLength(20);
            entity.Property(i => i.QuantidadeContratada).HasPrecision(18, 6);
            entity.Property(i => i.ValorUnitario).HasPrecision(18, 2);
            entity.HasIndex(i => i.ContratoId);
            entity.HasOne(i => i.Contrato).WithMany(c => c.Itens).HasForeignKey(i => i.ContratoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ContratoMedicaoConfig>(entity =>
        {
            entity.Property(m => m.TipoMedicao).IsRequired().HasMaxLength(30);
            entity.Property(m => m.MetodoProRata).HasMaxLength(30);
            entity.HasIndex(m => m.ContratoId).IsUnique();
            entity.HasOne(m => m.Contrato).WithOne().HasForeignKey<ContratoMedicaoConfig>(m => m.ContratoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ContratoFaturamentoConfig>(entity =>
        {
            entity.HasIndex(f => f.ContratoId).IsUnique();
            entity.HasOne(f => f.Contrato).WithOne().HasForeignKey<ContratoFaturamentoConfig>(f => f.ContratoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ContratoAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.ContratoId);
            entity.HasOne(a => a.Contrato).WithMany().HasForeignKey(a => a.ContratoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrdemCompra>(entity =>
        {
            entity.Property(o => o.Solicitante).IsRequired().HasMaxLength(150);
            entity.HasOne(o => o.CriadoPorUsuario).WithMany().HasForeignKey(o => o.CriadoPorUsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(o => o.CondicaoPagamento).IsRequired().HasMaxLength(200);
            entity.Property(o => o.TipoFrete).HasMaxLength(100);
            entity.Property(o => o.ValorFrete).HasPrecision(18, 2);
            entity.Property(o => o.LocalEntrega).HasMaxLength(300);
            entity.Property(o => o.PrazoEntrega).HasMaxLength(100);
            entity.Property(o => o.ContatoAprovacaoNome).HasMaxLength(150);
            entity.Property(o => o.ContatoAprovacaoEmail).HasMaxLength(200);
            entity.Property(o => o.Status).IsRequired().HasMaxLength(20);
            entity.HasIndex(o => o.Numero).IsUnique();
            entity.HasOne(o => o.Fornecedor).WithMany().HasForeignKey(o => o.FornecedorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(o => o.Local).WithMany().HasForeignKey(o => o.LocalId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrdemCompraItem>(entity =>
        {
            entity.Property(i => i.Codigo).HasMaxLength(50);
            entity.Property(i => i.Descricao).IsRequired().HasMaxLength(300);
            entity.Property(i => i.Unidade).IsRequired().HasMaxLength(20);
            entity.Property(i => i.MarcaReferencia).HasMaxLength(100);
            entity.Property(i => i.Quantidade).HasPrecision(18, 6);
            entity.Property(i => i.ValorUnitario).HasPrecision(18, 2);
            entity.Property(i => i.MetodoRateioUa).HasMaxLength(20);
            entity.HasIndex(i => i.OrdemCompraId);
            entity.HasOne(i => i.OrdemCompra).WithMany(o => o.Itens).HasForeignKey(i => i.OrdemCompraId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrdemCompraItemRateioUa>(entity =>
        {
            entity.Property(r => r.Quantidade).HasPrecision(18, 6);
            entity.HasIndex(r => new { r.OrdemCompraItemId, r.UnidadeOrcamentariaId }).IsUnique();
            entity.HasOne(r => r.OrdemCompraItem).WithMany(i => i.RateiosUa).HasForeignKey(r => r.OrdemCompraItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.UnidadeOrcamentaria).WithMany().HasForeignKey(r => r.UnidadeOrcamentariaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrdemCompraAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.OrdemCompraId);
            entity.HasOne(a => a.OrdemCompra).WithMany().HasForeignKey(a => a.OrdemCompraId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DespesaAvulsaRateioUa>(entity =>
        {
            entity.Property(r => r.Valor).HasPrecision(18, 2);
            entity.HasIndex(r => new { r.DespesaAvulsaId, r.UnidadeOrcamentariaId }).IsUnique();
            entity.HasOne(r => r.DespesaAvulsa).WithMany(d => d.RateiosUa).HasForeignKey(r => r.DespesaAvulsaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.UnidadeOrcamentaria).WithMany().HasForeignKey(r => r.UnidadeOrcamentariaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaFiscalItemRateioUa>(entity =>
        {
            entity.Property(r => r.Quantidade).HasPrecision(18, 6);
            entity.HasIndex(r => new { r.NotaFiscalItemId, r.UnidadeOrcamentariaId }).IsUnique();
            entity.HasOne(r => r.NotaFiscalItem).WithMany(i => i.RateiosUa).HasForeignKey(r => r.NotaFiscalItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.UnidadeOrcamentaria).WithMany().HasForeignKey(r => r.UnidadeOrcamentariaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DespesaAvulsa>(entity =>
        {
            entity.Property(d => d.Categoria).IsRequired().HasMaxLength(30);
            entity.HasOne(d => d.CriadoPorUsuario).WithMany().HasForeignKey(d => d.CriadoPorUsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(d => d.Descricao).IsRequired().HasMaxLength(300);
            entity.Property(d => d.NumeroNf).HasMaxLength(50);
            entity.Property(d => d.Valor).HasPrecision(18, 2);
            entity.HasIndex(d => d.FornecedorId);
            entity.HasOne(d => d.Fornecedor).WithMany().HasForeignKey(d => d.FornecedorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DespesaAvulsaAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.DespesaAvulsaId);
            entity.HasOne(a => a.DespesaAvulsa).WithMany().HasForeignKey(a => a.DespesaAvulsaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Obrigacao>(entity =>
        {
            entity.Property(o => o.TipoMovimento).IsRequired().HasMaxLength(20);
            entity.Property(o => o.ValorPrevisto).HasPrecision(18, 2);
            entity.Property(o => o.NumeroNf).HasMaxLength(50);
            entity.Property(o => o.ValorNota).HasPrecision(18, 2);
            entity.HasIndex(o => o.MedicaoBmId).IsUnique().HasFilter("\"MedicaoBmId\" IS NOT NULL");
            entity.Property(o => o.NumeroParcela).HasDefaultValue(1);
            entity.HasIndex(o => new { o.OrdemCompraId, o.NumeroParcela }).IsUnique().HasFilter("\"OrdemCompraId\" IS NOT NULL");
            entity.HasIndex(o => o.DespesaAvulsaId).IsUnique().HasFilter("\"DespesaAvulsaId\" IS NOT NULL");
            entity.HasIndex(o => o.Competencia);
            entity.HasOne(o => o.MedicaoBm).WithMany().HasForeignKey(o => o.MedicaoBmId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(o => o.OrdemCompra).WithMany().HasForeignKey(o => o.OrdemCompraId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(o => o.DespesaAvulsa).WithMany().HasForeignKey(o => o.DespesaAvulsaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(o => o.Fornecedor).WithMany().HasForeignKey(o => o.FornecedorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(o => o.ResponsavelUsuarioId);
            entity.HasOne(o => o.Responsavel).WithMany().HasForeignKey(o => o.ResponsavelUsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Aditivo>(entity =>
        {
            entity.Property(a => a.Descricao).IsRequired().HasMaxLength(500);
            entity.Property(a => a.DeltaValor).HasPrecision(18, 2);
            entity.Property(a => a.PercentualReajuste).HasPrecision(9, 4);
            entity.Property(a => a.Status).IsRequired().HasMaxLength(20);
            entity.Property(a => a.Observacao).HasMaxLength(2000);
            entity.HasIndex(a => new { a.ContratoId, a.Numero }).IsUnique();
            entity.HasOne(a => a.Contrato).WithMany().HasForeignKey(a => a.ContratoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AditivoItem>(entity =>
        {
            entity.Property(i => i.DescricaoNovoItem).HasMaxLength(300);
            entity.Property(i => i.CodigoNovoItem).HasMaxLength(50);
            entity.Property(i => i.UnidadeNovoItem).HasMaxLength(20);
            entity.Property(i => i.DeltaQuantidade).HasPrecision(18, 6);
            entity.Property(i => i.NovoValorUnitario).HasPrecision(18, 2);
            entity.HasIndex(i => i.AditivoId);
            entity.HasOne(i => i.Aditivo).WithMany(a => a.Itens).HasForeignKey(i => i.AditivoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.ContratoItem).WithMany().HasForeignKey(i => i.ContratoItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(i => i.AditivoItemOrigemId);
            entity.HasOne(i => i.AditivoItemOrigem).WithMany().HasForeignKey(i => i.AditivoItemOrigemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<FaturamentoDireto>(entity =>
        {
            entity.Property(f => f.FornecedorNome).IsRequired().HasMaxLength(200);
            entity.Property(f => f.NumeroNota).IsRequired().HasMaxLength(50);
            entity.Property(f => f.Valor).HasPrecision(18, 2);
            entity.HasIndex(f => f.ContratoId);
            entity.HasIndex(f => f.ContratoItemId);
            entity.HasIndex(f => f.AditivoItemId);
            entity.HasOne(f => f.Contrato).WithMany().HasForeignKey(f => f.ContratoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.ContratoItem).WithMany().HasForeignKey(f => f.ContratoItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(f => f.AditivoItem).WithMany().HasForeignKey(f => f.AditivoItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MedicaoBm>(entity =>
        {
            entity.Property(m => m.Status).IsRequired().HasMaxLength(30);
            entity.Property(m => m.NumeroReferencia).HasMaxLength(50);
            entity.Property(m => m.ObservacaoAprovador).HasMaxLength(2000);
            entity.Property(m => m.ValorTotalMedido).HasPrecision(18, 2);
            entity.Property(m => m.Observacao).HasMaxLength(2000);
            entity.HasIndex(m => new { m.ContratoId, m.Numero }).IsUnique();
            entity.HasOne(m => m.Contrato).WithMany().HasForeignKey(m => m.ContratoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.Aprovador).WithMany().HasForeignKey(m => m.AprovadorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MedicaoBmItem>(entity =>
        {
            entity.Property(i => i.DescricaoNoMomento).IsRequired().HasMaxLength(300);
            entity.Property(i => i.UnidadeNoMomento).IsRequired().HasMaxLength(20);
            entity.Property(i => i.QuantidadeContratadaNoMomento).HasPrecision(18, 6);
            entity.Property(i => i.QuantidadeJaMedidaAntes).HasPrecision(18, 6);
            entity.Property(i => i.SaldoAntes).HasPrecision(18, 6);
            entity.Property(i => i.QuantidadeMedidaNestaBm).HasPrecision(18, 6);
            entity.Property(i => i.SaldoDepois).HasPrecision(18, 6);
            entity.Property(i => i.ValorUnitarioNoMomento).HasPrecision(18, 2);
            entity.Property(i => i.ValorTotalItem).HasPrecision(18, 2);
            entity.Property(i => i.SaldoValorAntes).HasPrecision(18, 2);
            entity.Property(i => i.SaldoValorDepois).HasPrecision(18, 2);
            entity.Property(i => i.PercentualProRata).HasPrecision(9, 4);
            entity.Property(i => i.AjusteManual).HasPrecision(18, 2);
            entity.Property(i => i.JustificativaAjuste).HasMaxLength(1000);
            entity.Property(i => i.MetodoRateioUa).HasMaxLength(20);
            entity.HasIndex(i => i.MedicaoBmId);
            entity.HasOne(i => i.MedicaoBm).WithMany(m => m.Itens).HasForeignKey(i => i.MedicaoBmId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.ContratoItem).WithMany().HasForeignKey(i => i.ContratoItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.AditivoItem).WithMany().HasForeignKey(i => i.AditivoItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MedicaoBmItemRateioUa>(entity =>
        {
            entity.Property(r => r.Quantidade).HasPrecision(18, 6);
            entity.HasIndex(r => new { r.MedicaoBmItemId, r.UnidadeOrcamentariaId }).IsUnique();
            entity.HasOne(r => r.MedicaoBmItem).WithMany(i => i.RateiosUa).HasForeignKey(r => r.MedicaoBmItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.UnidadeOrcamentaria).WithMany().HasForeignKey(r => r.UnidadeOrcamentariaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MedicaoBmAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.MedicaoBmId);
            entity.HasOne(a => a.MedicaoBm).WithMany().HasForeignKey(a => a.MedicaoBmId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MedicaoBmAcerto>(entity =>
        {
            entity.Property(a => a.Descricao).IsRequired().HasMaxLength(300);
            entity.Property(a => a.Unidade).HasMaxLength(20);
            entity.Property(a => a.Quantidade).HasPrecision(18, 6);
            entity.Property(a => a.PrecoUnitario).HasPrecision(18, 2);
            entity.Property(a => a.PrecoTotal).HasPrecision(18, 2);
            entity.HasIndex(a => a.MedicaoBmId);
            entity.HasOne(a => a.MedicaoBm).WithMany(m => m.Acertos).HasForeignKey(a => a.MedicaoBmId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.MedicaoBmItem).WithMany().HasForeignKey(a => a.MedicaoBmItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MedicaoBmImposto>(entity =>
        {
            entity.Property(i => i.Descricao).IsRequired().HasMaxLength(100);
            entity.Property(i => i.Aliquota).HasPrecision(9, 4);
            entity.Property(i => i.Base).HasPrecision(18, 2);
            entity.Property(i => i.ValorTotal).HasPrecision(18, 2);
            entity.HasIndex(i => i.MedicaoBmId);
            entity.HasOne(i => i.MedicaoBm).WithMany(m => m.Impostos).HasForeignKey(i => i.MedicaoBmId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.MedicaoBmItem).WithMany().HasForeignKey(i => i.MedicaoBmItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaFiscalItem>(entity =>
        {
            entity.Property(i => i.Descricao).HasMaxLength(300);
            entity.Property(i => i.ValorUnitario).HasPrecision(18, 2);
            entity.Property(i => i.Origem).IsRequired().HasMaxLength(20);
            entity.Property(i => i.Destino).IsRequired().HasMaxLength(20).HasDefaultValue(NotaFiscalItemDestino.Equipamento);
            entity.HasIndex(i => i.NotaFiscalEntradaId);
            entity.HasOne(i => i.NotaFiscalEntrada).WithMany(n => n.Itens).HasForeignKey(i => i.NotaFiscalEntradaId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.TipoEquipamento).WithMany().HasForeignKey(i => i.TipoEquipamentoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.TipoPatrimonio).WithMany().HasForeignKey(i => i.TipoPatrimonioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(i => i.Local).WithMany().HasForeignKey(i => i.LocalId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Equipamento>(entity =>
        {
            entity.Property(e => e.Marca).HasMaxLength(100);
            entity.Property(e => e.Modelo).HasMaxLength(100);
            entity.Property(e => e.NumeroSerie).HasMaxLength(100);
            entity.Property(e => e.Patrimonio).HasMaxLength(100);
            entity.Property(e => e.Origem).IsRequired().HasMaxLength(20);
            entity.Property(e => e.FornecedorNome).HasMaxLength(200);
            entity.Property(e => e.ValorMensal).HasPrecision(18, 2);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
            entity.Property(e => e.NumeroNotaSaida).HasMaxLength(50);
            entity.Property(e => e.NumeroRomaneio).HasMaxLength(50);
            entity.Property(e => e.Observacao).HasMaxLength(1000);
            entity.HasIndex(e => e.Patrimonio).IsUnique();
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.TipoEquipamentoId);
            entity.HasOne(e => e.TipoEquipamento).WithMany().HasForeignKey(e => e.TipoEquipamentoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.NotaFiscalItem).WithMany(i => i.Equipamentos).HasForeignKey(e => e.NotaFiscalItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.GrupoLocacao).WithMany().HasForeignKey(e => e.GrupoLocacaoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GrupoLocacao>(entity =>
        {
            entity.Property(g => g.Titulo).IsRequired().HasMaxLength(100);
            entity.Property(g => g.DescricaoLinha).IsRequired().HasMaxLength(150);
        });

        modelBuilder.Entity<LocacaoLancamentoAvulso>(entity =>
        {
            entity.Property(l => l.FornecedorNome).IsRequired().HasMaxLength(200);
            entity.Property(l => l.Descricao).IsRequired().HasMaxLength(200);
            entity.Property(l => l.Valor).HasPrecision(18, 2);
            entity.HasIndex(l => new { l.FornecedorNome, l.Data });
        });

        modelBuilder.Entity<EquipamentoAlocacao>(entity =>
        {
            entity.Property(a => a.Observacao).HasMaxLength(1000);
            entity.HasIndex(a => a.EquipamentoId);
            entity.HasIndex(a => a.UsuarioId);
            entity.HasIndex(a => a.DataInicio);
            entity.HasIndex(a => a.DataFim);
            entity.HasOne(a => a.Equipamento).WithMany().HasForeignKey(a => a.EquipamentoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Usuario).WithMany().HasForeignKey(a => a.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EquipamentoAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.EquipamentoId);
            entity.HasOne(a => a.Equipamento).WithMany().HasForeignKey(a => a.EquipamentoId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UsuarioAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.UsuarioId);
            entity.HasOne(a => a.Usuario).WithMany().HasForeignKey(a => a.UsuarioId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotaFiscalEntradaAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.NotaFiscalEntradaId);
            entity.HasOne(a => a.NotaFiscalEntrada).WithMany().HasForeignKey(a => a.NotaFiscalEntradaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TipoPatrimonio>(entity =>
        {
            entity.Property(t => t.Nome).IsRequired().HasMaxLength(100);
            entity.HasIndex(t => t.Nome).IsUnique();
        });

        modelBuilder.Entity<PatrimonioItem>(entity =>
        {
            entity.Property(p => p.Descricao).HasMaxLength(300);
            entity.Property(p => p.NumeroPatrimonio).HasMaxLength(100);
            entity.Property(p => p.Status).IsRequired().HasMaxLength(20);
            entity.Property(p => p.Observacao).HasMaxLength(1000);
            entity.HasIndex(p => p.NumeroPatrimonio).IsUnique().HasFilter("\"NumeroPatrimonio\" IS NOT NULL");
            entity.HasIndex(p => p.Status);
            entity.HasIndex(p => p.TipoPatrimonioId);
            entity.HasOne(p => p.NotaFiscalItem).WithMany(i => i.PatrimonioItens).HasForeignKey(p => p.NotaFiscalItemId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.TipoPatrimonio).WithMany().HasForeignKey(p => p.TipoPatrimonioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(p => p.Local).WithMany().HasForeignKey(p => p.LocalId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PatrimonioItemAnexo>(entity =>
        {
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(255);
            entity.Property(a => a.TipoConteudo).IsRequired().HasMaxLength(100);
            entity.HasIndex(a => a.PatrimonioItemId);
            entity.HasOne(a => a.PatrimonioItem).WithMany().HasForeignKey(a => a.PatrimonioItemId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CampanhaEntrega>(entity =>
        {
            entity.Property(c => c.Nome).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Descricao).HasMaxLength(1000);
            entity.Property(c => c.Status).IsRequired().HasMaxLength(20);
            entity.Property(c => c.Tipo).IsRequired().HasMaxLength(20);
        });

        modelBuilder.Entity<Entrega>(entity =>
        {
            entity.Property(e => e.EmailDestino).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
            entity.Property(e => e.TokenHash).HasMaxLength(100);
            entity.Property(e => e.IpAcessoLink).HasMaxLength(50);
            entity.Property(e => e.UserAgentAcessoLink).HasMaxLength(500);
            entity.Property(e => e.IpConfirmacao).HasMaxLength(50);
            entity.Property(e => e.UserAgentConfirmacao).HasMaxLength(500);
            entity.Property(e => e.TipoDivergencia).HasMaxLength(30);
            entity.Property(e => e.ObservacaoDivergencia).HasMaxLength(1000);
            entity.Property(e => e.Observacao).HasMaxLength(1000);
            entity.Property(e => e.QuantidadeKits).HasDefaultValue(1);
            // Não é mais único - o mesmo colaborador pode ter mais de uma entrega na campanha (ex.:
            // diretor/gerente que pega kits extras em nome dele pra repassar a clientes). O índice
            // continua existindo (sem IsUnique) só como otimização das consultas por colaborador+campanha.
            entity.HasIndex(e => new { e.CampanhaEntregaId, e.UsuarioId });
            entity.HasIndex(e => e.TokenHash).IsUnique().HasFilter("\"TokenHash\" IS NOT NULL");
            entity.HasOne(e => e.CampanhaEntrega).WithMany(c => c.Entregas).HasForeignKey(e => e.CampanhaEntregaId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Usuario).WithMany().HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.ResponsavelEntrega).WithMany().HasForeignKey(e => e.ResponsavelEntregaId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EntregaItem>(entity =>
        {
            entity.Property(i => i.Descricao).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Tamanho).HasMaxLength(30);
            entity.HasIndex(i => i.EntregaId);
            entity.HasIndex(i => i.CampanhaEntregaItemId);
            entity.HasOne(i => i.Entrega).WithMany(e => e.Itens).HasForeignKey(i => i.EntregaId).OnDelete(DeleteBehavior.Cascade);
            // SetNull (e não Restrict) porque excluir a campanha apaga catálogo e entregas na mesma cascata;
            // fora disso o service já impede remover item do catálogo que tenha entrega ligada.
            entity.HasOne(i => i.CampanhaEntregaItem).WithMany().HasForeignKey(i => i.CampanhaEntregaItemId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CampanhaEntregaItem>(entity =>
        {
            entity.Property(i => i.Descricao).IsRequired().HasMaxLength(200);
            entity.Property(i => i.Tamanho).HasMaxLength(30);
            entity.HasIndex(i => i.CampanhaEntregaId);
            entity.HasOne(i => i.CampanhaEntrega).WithMany(c => c.Itens).HasForeignKey(i => i.CampanhaEntregaId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EntregaDevolucao>(entity =>
        {
            entity.Property(d => d.Motivo).IsRequired().HasMaxLength(30);
            entity.Property(d => d.Observacao).HasMaxLength(500);
            entity.Property(d => d.RegistradoPorNome).HasMaxLength(200);
            entity.HasIndex(d => d.EntregaId);
            entity.HasOne(d => d.Entrega).WithMany(e => e.Devolucoes).HasForeignKey(d => d.EntregaId).OnDelete(DeleteBehavior.Cascade);
            // Itens retirados na troca somem junto com a entrega (cascata da entrega); aqui o vínculo só é limpo.
            entity.HasMany(d => d.ItensRetirados).WithOne(i => i.EntregaDevolucao).HasForeignKey(i => i.EntregaDevolucaoId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<EntregaDevolucaoItem>(entity =>
        {
            entity.HasIndex(i => i.EntregaDevolucaoId);
            entity.HasIndex(i => i.EntregaItemId);
            entity.HasOne(i => i.EntregaDevolucao).WithMany(d => d.Itens).HasForeignKey(i => i.EntregaDevolucaoId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(i => i.EntregaItem).WithMany(i => i.Devolucoes).HasForeignKey(i => i.EntregaItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CampanhaEntregaEntrada>(entity =>
        {
            entity.Property(e => e.Observacao).HasMaxLength(500);
            entity.Property(e => e.RegistradoPorNome).HasMaxLength(200);
            entity.HasIndex(e => e.CampanhaEntregaItemId);
            // Cascade só para a exclusão da campanha inteira; o service impede remover do catálogo um item que tenha entradas.
            entity.HasOne(e => e.CampanhaEntregaItem).WithMany(i => i.Entradas).HasForeignKey(e => e.CampanhaEntregaItemId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<LogAuditoria>(entity =>
        {
            entity.Property(l => l.UsuarioNome).IsRequired().HasMaxLength(200);
            entity.Property(l => l.Entidade).IsRequired().HasMaxLength(100);
            entity.Property(l => l.Acao).IsRequired().HasMaxLength(100);
            entity.Property(l => l.Detalhe).HasMaxLength(2000);
            entity.HasIndex(l => l.DataHora);
            entity.HasIndex(l => new { l.Entidade, l.EntidadeId });
        });
    }
}
