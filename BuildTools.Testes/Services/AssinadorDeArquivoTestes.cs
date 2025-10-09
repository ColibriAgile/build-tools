using System.Diagnostics.CodeAnalysis;
using BuildTools.Services;

namespace BuildTools.Testes.Services;

/// <summary>
/// Testes unitários para AssinadorArquivo.
/// </summary>
[ExcludeFromCodeCoverage]
public sealed class AssinadorDeArquivoTestes
{
    private readonly AssinadorArquivo _service = new();

    [Fact]
    public void AssinarArquivo_ComArquivoMenorQue1024Bytes_DeveRetornarFalse()
    {
        // Arrange
        var conteudo = new byte[500]; // Arquivo com 500 bytes
        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            // Act
            var resultado = _service.AssinarArquivo(tempFile);

            // Assert
            resultado.ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void AssinarArquivo_ComArquivoNaoAssinado_DeveAssinarERetornarTrue()
    {
        // Arrange
        var conteudo = new byte[2048]; // Arquivo com 2048 bytes
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            // Act
            var resultado = _service.AssinarArquivo(tempFile);

            // Assert
            resultado.ShouldBeTrue();
            
            var tamanhoFinal = new FileInfo(tempFile).Length;
            tamanhoFinal.ShouldBe(conteudo.Length + 16); // +16 bytes da assinatura MD5
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void AssinarArquivo_ComArquivoJaAssinadoSemForcar_DeveRetornarFalse()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            // Primeiro assina o arquivo
            _service.AssinarArquivo(tempFile);

            // Act - Tenta assinar novamente sem forçar
            var resultado = _service.AssinarArquivo(tempFile, forcarReAssinatura: false);

            // Assert
            resultado.ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void AssinarArquivo_ComArquivoJaAssinadoForcandoReAssinatura_DeveReassinarERetornarTrue()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            // Primeiro assina o arquivo
            _service.AssinarArquivo(tempFile);
            var tamanhoAposAssinar = new FileInfo(tempFile).Length;

            // Act - Força re-assinatura
            var resultado = _service.AssinarArquivo(tempFile, forcarReAssinatura: true);

            // Assert
            resultado.ShouldBeTrue();
            
            var tamanhoFinal = new FileInfo(tempFile).Length;
            tamanhoFinal.ShouldBe(tamanhoAposAssinar); // Tamanho deve permanecer o mesmo
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ValidarArquivo_ComArquivoAssinadoCorretamente_DeveRetornarTrue()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            _service.AssinarArquivo(tempFile);

            // Act
            var resultado = _service.ValidarArquivo(tempFile);

            // Assert
            resultado.ShouldBeTrue();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ValidarArquivo_ComArquivoNaoAssinado_DeveRetornarFalse()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            // Act - Valida arquivo sem assinatura
            var resultado = _service.ValidarArquivo(tempFile);

            // Assert
            resultado.ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ValidarArquivo_ComArquivoComAssinaturaCorrempida_DeveRetornarFalse()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            _service.AssinarArquivo(tempFile);

            // Corrompe a assinatura
            using (var arquivo = new FileStream(tempFile, FileMode.Open, FileAccess.Write))
            {
                arquivo.Seek(-1, SeekOrigin.End);
                arquivo.WriteByte(0xFF); // Altera o último byte da assinatura
            }

            // Act
            var resultado = _service.ValidarArquivo(tempFile);

            // Assert
            resultado.ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ValidarArquivo_ComArquivoInexistente_DeveRetornarFalse()
    {
        // Arrange
        const string ARQUIVO_INEXISTENTE = @"C:\nao_existe.dat";

        // Act
        var resultado = _service.ValidarArquivo(ARQUIVO_INEXISTENTE);

        // Assert
        resultado.ShouldBeFalse();
    }

    [Fact]
    public void ValidarArquivo_ComConteudoOriginalAlterado_DeveRetornarFalse()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            _service.AssinarArquivo(tempFile);

            // Altera o conteúdo original (primeiros 1024 bytes que são usados para o hash)
            using (var arquivo = new FileStream(tempFile, FileMode.Open, FileAccess.Write))
            {
                arquivo.Seek(100, SeekOrigin.Begin);
                arquivo.WriteByte(0xFF); // Altera um byte do conteúdo original
            }

            // Act
            var resultado = _service.ValidarArquivo(tempFile);

            // Assert
            resultado.ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void AssinarArquivo_ValidarArquivo_CicloCompletoDeAssinaturaEValidacao()
    {
        // Arrange
        var conteudo = new byte[3000];
        var random = new Random(42); // Seed fixo para reprodutibilidade
        random.NextBytes(conteudo);

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            // Act & Assert - Ciclo completo
            
            // 1. Arquivo inicialmente não está assinado
            _service.ValidarArquivo(tempFile).ShouldBeFalse();

            // 2. Assina o arquivo
            var resultadoAssinatura = _service.AssinarArquivo(tempFile);
            resultadoAssinatura.ShouldBeTrue();

            // 3. Valida que o arquivo agora está assinado corretamente
            _service.ValidarArquivo(tempFile).ShouldBeTrue();

            // 4. Verifica que tentar assinar novamente retorna false (já assinado)
            _service.AssinarArquivo(tempFile).ShouldBeFalse();

            // 5. Força re-assinatura e valida que ainda está correto
            _service.AssinarArquivo(tempFile, forcarReAssinatura: true).ShouldBeTrue();
            _service.ValidarArquivo(tempFile).ShouldBeTrue();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }

    [Fact]
    public void ValidarArquivo_ComArquivoTruncado_DeveRetornarFalse()
    {
        // Arrange
        var conteudo = new byte[2048];
        
        for (var i = 0; i < conteudo.Length; i++)
        {
            conteudo[i] = (byte)(i % 256);
        }

        var tempFile = Path.GetTempFileName();
        File.WriteAllBytes(tempFile, conteudo);

        try
        {
            _service.AssinarArquivo(tempFile);

            // Trunca o arquivo removendo alguns bytes da assinatura
            using (var arquivo = new FileStream(tempFile, FileMode.Open, FileAccess.Write))
            {
                arquivo.SetLength(arquivo.Length - 8); // Remove 8 dos 16 bytes da assinatura
            }

            // Act
            var resultado = _service.ValidarArquivo(tempFile);

            // Assert
            resultado.ShouldBeFalse();
        }
        finally
        {
            if (File.Exists(tempFile))
                File.Delete(tempFile);
        }
    }
}