using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions.TestingHelpers;
using Amazon.S3;
using BuildTools.Models;
using BuildTools.Services;
using NSubstitute.ExceptionExtensions;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes para a classe <see cref="PlanejadorDeployService"/>.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class PlanejadorDeployServiceTestes
{
    private const string PASTA = @"C:\deploy";
    private const string BUCKET = "bucket-teste";
    private const string MANIFESTO_JSON = """{"nome":"MeuPacote","versao":"1.2.3","develop":false,"sigla_empresa":"CLB"}""";

    private readonly MockFileSystem _fileSystem = new();
    private readonly IS3Service _s3Service = Substitute.For<IS3Service>();
    private readonly IMarketplaceService _marketplaceService = Substitute.For<IMarketplaceService>();
    private readonly IVariaveisAmbiente _variaveis = Substitute.For<IVariaveisAmbiente>();
    private readonly PlanejadorDeployService _planejador;
    private readonly string _nomeEsperado = ManifestoGeradorService.CriarNomeArquivoCmpkg("CLB", "1.2.3", "MeuPacote", out var _);

    public PlanejadorDeployServiceTestes()
    {
        _fileSystem.AddDirectory(PASTA);
        _fileSystem.AddFile(Path.Combine(PASTA, "manifesto.dat"), new MockFileData(MANIFESTO_JSON));
        _marketplaceService.ObterUrlMarketplace(Arg.Any<string>(), Arg.Any<string?>()).Returns("https://mkt.exemplo");
        _planejador = new PlanejadorDeployService(_fileSystem, _s3Service, _marketplaceService, _variaveis);
    }

    private void DefinirCredenciais()
    {
        _variaveis.Obter("AWS_ACCESS_KEY_ID").Returns("AKIA");
        _variaveis.Obter("AWS_SECRET_ACCESS_KEY").Returns("segredo");
    }

    [Fact]
    public async Task PlanejarAsync_ComCmpkgDeOutroNomeSemCredenciais_DevePlanejarRenomeacaoSemAlterarArquivos()
    {
        // Arrange
        var outro = Path.Combine(PASTA, "gerado.cmpkg");
        _fileSystem.AddFile(outro, new MockFileData("zip"));

        // Act
        var plano = await _planejador.PlanejarAsync(PASTA, "desenvolvimento", BUCKET);

        // Assert
        var pacote = plano.Pacotes.ShouldHaveSingleItem();
        pacote.NomeArquivoCmpkg.ShouldBe(_nomeEsperado);
        pacote.CmpkgEncontrado.ShouldBeFalse();
        pacote.RenomearDe.ShouldBe(outro);
        pacote.ChaveS3.ShouldBe($"packages-dev/{_nomeEsperado}");
        pacote.ExistenciaS3.ShouldBe(ExistenciaS3.NaoVerificado);
        plano.CredenciaisAws.ShouldBeFalse();
        plano.Regiao.ShouldBe("us-east-2");
        _fileSystem.File.Exists(outro).ShouldBeTrue();
        _fileSystem.File.Exists(Path.Combine(PASTA, _nomeEsperado)).ShouldBeFalse();
        _s3Service.DidNotReceiveWithAnyArgs().ConfigurarCredenciais(default!, default!, default!);
    }

    [Theory]
    [InlineData(true, ExistenciaS3.Existe)]
    [InlineData(false, ExistenciaS3.NaoExiste)]
    public async Task PlanejarAsync_ComCredenciais_DeveConsultarOS3NoPrefixoDoAmbiente(bool existe, ExistenciaS3 esperado)
    {
        // Arrange
        DefinirCredenciais();
        _fileSystem.AddFile(Path.Combine(PASTA, _nomeEsperado), new MockFileData("zip"));
        _s3Service.ArquivoExisteAsync(BUCKET, $"packages/{_nomeEsperado}").Returns(existe);

        // Act
        var plano = await _planejador.PlanejarAsync(PASTA, "producao", BUCKET, awsRegion: "sa-east-1");

        // Assert
        var pacote = plano.Pacotes.ShouldHaveSingleItem();
        pacote.ExistenciaS3.ShouldBe(esperado);
        pacote.CmpkgEncontrado.ShouldBeTrue();
        pacote.RenomearDe.ShouldBeNull();
        pacote.UrlS3.ShouldBe($"https://{BUCKET}.s3.sa-east-1.amazonaws.com/packages/{_nomeEsperado}");
        _s3Service.Received(1).ConfigurarCredenciais("AKIA", "segredo", "sa-east-1");
    }

    [Fact]
    public async Task PlanejarAsync_ComFalhaNaConsultaAoS3_DeveRegistrarErroSemFalharOPlano()
    {
        // Arrange
        DefinirCredenciais();
        _s3Service.ArquivoExisteAsync(Arg.Any<string>(), Arg.Any<string>()).ThrowsAsync(new AmazonS3Exception("Acesso negado"));

        // Act
        var plano = await _planejador.PlanejarAsync(PASTA, "stage", BUCKET);

        // Assert
        var pacote = plano.Pacotes.ShouldHaveSingleItem();
        pacote.ExistenciaS3.ShouldBe(ExistenciaS3.Erro);
        pacote.Detalhe.ShouldNotBeNull().ShouldContain("Acesso negado");
    }

    [Fact]
    public async Task PlanejarAsync_ComManifestoInvalido_DeveListarOErroDoManifesto()
    {
        // Arrange
        _fileSystem.AddFile(Path.Combine(PASTA, "quebrado.dat"), new MockFileData("{ isso não é json"));

        // Act
        var plano = await _planejador.PlanejarAsync(PASTA, "desenvolvimento", BUCKET);

        // Assert
        plano.Pacotes.Count.ShouldBe(2);
        var quebrado = plano.Pacotes.Single(static p => p.Manifesto == "quebrado.dat");
        quebrado.Nome.ShouldBeNull();
        quebrado.Detalhe.ShouldNotBeNull().ShouldStartWith("Erro ao processar manifesto");
    }

    [Fact]
    public async Task PlanejarAsync_ComAmbienteInvalido_DeveFalhar()
    {
        // Act & Assert
        await Should.ThrowAsync<ArgumentException>(() => _planejador.PlanejarAsync(PASTA, "homologacao", BUCKET));
    }

    [Fact]
    public async Task PlanejarAsync_ComDuasChamadasSimultaneas_DeveConsultarOS3SemTrocarOClienteNoMeio()
    {
        // Arrange
        DefinirCredenciais();
        var eventos = new List<string>();
        var ambasIniciaram = new Barrier(2);

        _s3Service
            .When(static s => s.ConfigurarCredenciais(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>()))
            .Do(chamada => { lock (eventos) eventos.Add($"configurar:{chamada.ArgAt<string>(2)}"); });

        _s3Service.ArquivoExisteAsync(Arg.Any<string>(), Arg.Any<string>()).Returns
        (
            async _ =>
            {
                lock (eventos) eventos.Add("consultar");
                await Task.Delay(50);

                return false;
            }
        );

        Task<PlanoDeploy> Planejar(string regiao) => Task.Run
        (
            () =>
            {
                ambasIniciaram.SignalAndWait(TestContext.Current.CancellationToken);

                return _planejador.PlanejarAsync(PASTA, "stage", BUCKET, awsRegion: regiao);
            },
            TestContext.Current.CancellationToken
        );

        // Act
        var planos = await Task.WhenAll(Planejar("us-east-1"), Planejar("sa-east-1"));

        // Assert
        eventos.Count.ShouldBe(4);
        eventos[0].ShouldStartWith("configurar:");
        eventos[1].ShouldBe("consultar");
        eventos[2].ShouldStartWith("configurar:");
        eventos[3].ShouldBe("consultar");
        planos.ShouldAllBe(static p => p.Pacotes.Single().ExistenciaS3 == ExistenciaS3.NaoExiste);
    }
}
