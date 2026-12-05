using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SurveillanceAPI.Migrations
{
    /// <inheritdoc />
    public partial class InicialConsolidada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TipoUsuario",
                columns: table => new
                {
                    TipoUsuarioId = table.Column<int>(type: "int", nullable: false),
                    NomeTipoUsuario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TipoUsuario", x => x.TipoUsuarioId);
                });

            migrationBuilder.CreateTable(
                name: "Usuario",
                columns: table => new
                {
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NomeUsuario = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    HashSenha = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UltimoAcesso = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StatusUsuario = table.Column<bool>(type: "bit", nullable: false),
                    DeveTrocarSenha = table.Column<bool>(type: "bit", nullable: false),
                    SenhaExpiraEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SenhaAlteradaEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    HashTokenRedefinicao = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    TokenRedefinicaoExpiraEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TipoUsuarioId = table.Column<int>(type: "int", nullable: false),
                    FotoAtualizadaEm = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usuario", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_Usuario_TipoUsuario_TipoUsuarioId",
                        column: x => x.TipoUsuarioId,
                        principalTable: "TipoUsuario",
                        principalColumn: "TipoUsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EventoFiscalRegistro",
                columns: table => new
                {
                    EventoFiscalRegistroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(44)", maxLength: 44, nullable: false),
                    TipoEvento = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    DataEvento = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Protocolo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CStat = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventoFiscalRegistro", x => x.EventoFiscalRegistroId);
                    table.ForeignKey(
                        name: "FK_EventoFiscalRegistro_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Loja",
                columns: table => new
                {
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RazaoSocial = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Cnpj = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    DataCriacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StatusLoja = table.Column<bool>(type: "bit", nullable: false),
                    Rede = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Cidade = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Uf = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    MetaMensalNotas = table.Column<int>(type: "int", nullable: true),
                    CodigoErp = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GerenteUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CriadoPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Loja", x => x.LojaId);
                    table.ForeignKey(
                        name: "FK_Loja_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Loja_Usuario_CriadoPorUsuarioId",
                        column: x => x.CriadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Loja_Usuario_GerenteUsuarioId",
                        column: x => x.GerenteUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UsuarioFoto",
                columns: table => new
                {
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Conteudo = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UsuarioFoto", x => x.UsuarioId);
                    table.ForeignKey(
                        name: "FK_UsuarioFoto_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CatalogoProduto",
                columns: table => new
                {
                    CatalogoProdutoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Codigo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ean = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Ncm = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    PrecoVenda = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CustoReferencia = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Categoria = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    UnidadeEstoque = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    UnidadeCompra = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Fator = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AtualizadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatalogoProduto", x => x.CatalogoProdutoId);
                    table.ForeignKey(
                        name: "FK_CatalogoProduto_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Comparacao",
                columns: table => new
                {
                    ComparacaoId = table.Column<long>(type: "bigint", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChaveDocumento = table.Column<string>(type: "nvarchar(44)", maxLength: 44, nullable: false),
                    HashXml = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DataComparacao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NumeroNota = table.Column<int>(type: "int", nullable: false),
                    Serie = table.Column<int>(type: "int", nullable: false),
                    CnpjEmitente = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    NomeEmitente = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ValorTotalNota = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DataEmissaoNota = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Resumo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ResumoGeradoPorIa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Comparacao", x => x.ComparacaoId);
                    table.ForeignKey(
                        name: "FK_Comparacao_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Comparacao_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ErpMes",
                columns: table => new
                {
                    ErpMesId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Competencia = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    Conteudo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TotalLancamentos = table.Column<int>(type: "int", nullable: false),
                    EnviadoPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ErpMes", x => x.ErpMesId);
                    table.ForeignKey(
                        name: "FK_ErpMes_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ErpMes_Usuario_EnviadoPorUsuarioId",
                        column: x => x.EnviadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EstoqueInicial",
                columns: table => new
                {
                    EstoqueInicialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DataReferencia = table.Column<DateOnly>(type: "date", nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TotalItens = table.Column<int>(type: "int", nullable: false),
                    EnviadoPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstoqueInicial", x => x.EstoqueInicialId);
                    table.ForeignKey(
                        name: "FK_EstoqueInicial_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EstoqueInicial_Usuario_EnviadoPorUsuarioId",
                        column: x => x.EnviadoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "NotaFiscalRegistro",
                columns: table => new
                {
                    NotaFiscalRegistroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuditorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Chave = table.Column<string>(type: "nvarchar(44)", maxLength: 44, nullable: false),
                    Modelo = table.Column<int>(type: "int", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    NumeroNota = table.Column<int>(type: "int", nullable: false),
                    Serie = table.Column<int>(type: "int", nullable: false),
                    DataEmissao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Competencia = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    CnpjEmitente = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    NomeEmitente = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CnpjDestinatario = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StatusProtocolo = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    NaoAutorizada = table.Column<bool>(type: "bit", nullable: false),
                    ChaveInvalida = table.Column<bool>(type: "bit", nullable: false),
                    HashXml = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Copias = table.Column<int>(type: "int", nullable: false),
                    EnviadoEm = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaFiscalRegistro", x => x.NotaFiscalRegistroId);
                    table.ForeignKey(
                        name: "FK_NotaFiscalRegistro_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_NotaFiscalRegistro_Usuario_AuditorUsuarioId",
                        column: x => x.AuditorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CorrecaoErp",
                columns: table => new
                {
                    CorrecaoErpId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ComparacaoId = table.Column<long>(type: "bigint", nullable: false),
                    LojaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IdLancamento = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IndiceItem = table.Column<int>(type: "int", nullable: false),
                    NumeroItem = table.Column<int>(type: "int", nullable: false),
                    Ean = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AlteracoesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Explicacao = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ExplicacaoGeradaPorIa = table.Column<bool>(type: "bit", nullable: false),
                    HashErp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    HashErpDepois = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiraEm = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AplicadaEm = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AplicadaPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CorrecaoErp", x => x.CorrecaoErpId);
                    table.ForeignKey(
                        name: "FK_CorrecaoErp_Comparacao_ComparacaoId",
                        column: x => x.ComparacaoId,
                        principalTable: "Comparacao",
                        principalColumn: "ComparacaoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrecaoErp_Loja_LojaId",
                        column: x => x.LojaId,
                        principalTable: "Loja",
                        principalColumn: "LojaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrecaoErp_Usuario_AplicadaPorUsuarioId",
                        column: x => x.AplicadaPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CorrecaoErp_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Divergencia",
                columns: table => new
                {
                    DivergenciaId = table.Column<long>(type: "bigint", nullable: false),
                    ComparacaoId = table.Column<long>(type: "bigint", nullable: false),
                    NumeroItem = table.Column<int>(type: "int", nullable: true),
                    CodigoProduto = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    Ean = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: true),
                    TipoDivergencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CampoComparado = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ValorXml = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ValorJson = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImpactoFinanceiro = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Gravidade = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Descricao = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AcaoRecomendada = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DataDeteccao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvidoPorUsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DataResolucao = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Observacao = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Cfop = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: true),
                    Transcricao = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    TranscricaoGeradaPorIa = table.Column<bool>(type: "bit", nullable: false),
                    MotivoSemCorrecao = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ImpactoUnidades = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    PorQueImporta = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Divergencia", x => x.DivergenciaId);
                    table.ForeignKey(
                        name: "FK_Divergencia_Comparacao_ComparacaoId",
                        column: x => x.ComparacaoId,
                        principalTable: "Comparacao",
                        principalColumn: "ComparacaoId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Divergencia_Usuario_ResolvidoPorUsuarioId",
                        column: x => x.ResolvidoPorUsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EstoqueInicialItem",
                columns: table => new
                {
                    EstoqueInicialItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EstoqueInicialId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CodigoProduto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EstoqueInicialItem", x => x.EstoqueInicialItemId);
                    table.ForeignKey(
                        name: "FK_EstoqueInicialItem_EstoqueInicial_EstoqueInicialId",
                        column: x => x.EstoqueInicialId,
                        principalTable: "EstoqueInicial",
                        principalColumn: "EstoqueInicialId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "NotaFiscalItemRegistro",
                columns: table => new
                {
                    NotaFiscalItemRegistroId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotaFiscalRegistroId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NumeroItem = table.Column<int>(type: "int", nullable: false),
                    Ean = table.Column<string>(type: "nvarchar(14)", maxLength: 14, nullable: false),
                    CodigoProdutoXml = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    CodigoProduto = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    Cfop = table.Column<string>(type: "nvarchar(4)", maxLength: 4, nullable: false),
                    Ncm = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Unidade = table.Column<string>(type: "nvarchar(6)", maxLength: 6, nullable: false),
                    Quantidade = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ValorUnitario = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ValorTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    QuantidadeEstoque = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotaFiscalItemRegistro", x => x.NotaFiscalItemRegistroId);
                    table.ForeignKey(
                        name: "FK_NotaFiscalItemRegistro_NotaFiscalRegistro_NotaFiscalRegistroId",
                        column: x => x.NotaFiscalRegistroId,
                        principalTable: "NotaFiscalRegistro",
                        principalColumn: "NotaFiscalRegistroId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HistoricoDivergencia",
                columns: table => new
                {
                    HistoricoDivergenciaId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DivergenciaId = table.Column<long>(type: "bigint", nullable: false),
                    StatusAnterior = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StatusNovo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Observacao = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DataAlteracao = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoricoDivergencia", x => x.HistoricoDivergenciaId);
                    table.ForeignKey(
                        name: "FK_HistoricoDivergencia_Divergencia_DivergenciaId",
                        column: x => x.DivergenciaId,
                        principalTable: "Divergencia",
                        principalColumn: "DivergenciaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_HistoricoDivergencia_Usuario_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "Usuario",
                        principalColumn: "UsuarioId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "TipoUsuario",
                columns: new[] { "TipoUsuarioId", "NomeTipoUsuario" },
                values: new object[,]
                {
                    { 1, "Administrador" },
                    { 2, "Auditor" },
                    { 3, "Gerente" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoProduto_LojaId_Codigo",
                table: "CatalogoProduto",
                columns: new[] { "LojaId", "Codigo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CatalogoProduto_LojaId_Ean",
                table: "CatalogoProduto",
                columns: new[] { "LojaId", "Ean" });

            migrationBuilder.CreateIndex(
                name: "IX_Comparacao_AuditorUsuarioId",
                table: "Comparacao",
                column: "AuditorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Comparacao_DataComparacao",
                table: "Comparacao",
                column: "DataComparacao");

            migrationBuilder.CreateIndex(
                name: "IX_Comparacao_LojaId_ChaveDocumento",
                table: "Comparacao",
                columns: new[] { "LojaId", "ChaveDocumento" });

            migrationBuilder.CreateIndex(
                name: "IX_Comparacao_NumeroNota",
                table: "Comparacao",
                column: "NumeroNota");

            migrationBuilder.CreateIndex(
                name: "IX_CorrecaoErp_AplicadaPorUsuarioId",
                table: "CorrecaoErp",
                column: "AplicadaPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrecaoErp_ComparacaoId",
                table: "CorrecaoErp",
                column: "ComparacaoId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrecaoErp_LojaId",
                table: "CorrecaoErp",
                column: "LojaId");

            migrationBuilder.CreateIndex(
                name: "IX_CorrecaoErp_UsuarioId_Status",
                table: "CorrecaoErp",
                columns: new[] { "UsuarioId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Divergencia_ComparacaoId_CampoComparado",
                table: "Divergencia",
                columns: new[] { "ComparacaoId", "CampoComparado" });

            migrationBuilder.CreateIndex(
                name: "IX_Divergencia_ResolvidoPorUsuarioId",
                table: "Divergencia",
                column: "ResolvidoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Divergencia_Status",
                table: "Divergencia",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Divergencia_Tipo",
                table: "Divergencia",
                column: "Tipo");

            migrationBuilder.CreateIndex(
                name: "IX_ErpMes_EnviadoPorUsuarioId",
                table: "ErpMes",
                column: "EnviadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_ErpMes_LojaId_Competencia",
                table: "ErpMes",
                columns: new[] { "LojaId", "Competencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EstoqueInicial_EnviadoPorUsuarioId",
                table: "EstoqueInicial",
                column: "EnviadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_EstoqueInicial_LojaId_DataReferencia",
                table: "EstoqueInicial",
                columns: new[] { "LojaId", "DataReferencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EstoqueInicialItem_EstoqueInicialId_CodigoProduto",
                table: "EstoqueInicialItem",
                columns: new[] { "EstoqueInicialId", "CodigoProduto" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EventoFiscalRegistro_AuditorUsuarioId_Chave_TipoEvento",
                table: "EventoFiscalRegistro",
                columns: new[] { "AuditorUsuarioId", "Chave", "TipoEvento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistoricoDivergencia_DivergenciaId",
                table: "HistoricoDivergencia",
                column: "DivergenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_HistoricoDivergencia_UsuarioId",
                table: "HistoricoDivergencia",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Loja_AuditorUsuarioId",
                table: "Loja",
                column: "AuditorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Loja_Cnpj",
                table: "Loja",
                column: "Cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Loja_CriadoPorUsuarioId",
                table: "Loja",
                column: "CriadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Loja_GerenteUsuarioId",
                table: "Loja",
                column: "GerenteUsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalItemRegistro_CodigoProduto",
                table: "NotaFiscalItemRegistro",
                column: "CodigoProduto");

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalItemRegistro_NotaFiscalRegistroId",
                table: "NotaFiscalItemRegistro",
                column: "NotaFiscalRegistroId");

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalRegistro_AuditorUsuarioId_Competencia_Tipo",
                table: "NotaFiscalRegistro",
                columns: new[] { "AuditorUsuarioId", "Competencia", "Tipo" });

            migrationBuilder.CreateIndex(
                name: "IX_NotaFiscalRegistro_LojaId_Chave",
                table: "NotaFiscalRegistro",
                columns: new[] { "LojaId", "Chave" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TipoUsuario_NomeTipoUsuario",
                table: "TipoUsuario",
                column: "NomeTipoUsuario",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_Email",
                table: "Usuario",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_HashTokenRedefinicao",
                table: "Usuario",
                column: "HashTokenRedefinicao",
                unique: true,
                filter: "[HashTokenRedefinicao] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Usuario_TipoUsuarioId",
                table: "Usuario",
                column: "TipoUsuarioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatalogoProduto");

            migrationBuilder.DropTable(
                name: "CorrecaoErp");

            migrationBuilder.DropTable(
                name: "ErpMes");

            migrationBuilder.DropTable(
                name: "EstoqueInicialItem");

            migrationBuilder.DropTable(
                name: "EventoFiscalRegistro");

            migrationBuilder.DropTable(
                name: "HistoricoDivergencia");

            migrationBuilder.DropTable(
                name: "NotaFiscalItemRegistro");

            migrationBuilder.DropTable(
                name: "UsuarioFoto");

            migrationBuilder.DropTable(
                name: "EstoqueInicial");

            migrationBuilder.DropTable(
                name: "Divergencia");

            migrationBuilder.DropTable(
                name: "NotaFiscalRegistro");

            migrationBuilder.DropTable(
                name: "Comparacao");

            migrationBuilder.DropTable(
                name: "Loja");

            migrationBuilder.DropTable(
                name: "Usuario");

            migrationBuilder.DropTable(
                name: "TipoUsuario");
        }
    }
}
