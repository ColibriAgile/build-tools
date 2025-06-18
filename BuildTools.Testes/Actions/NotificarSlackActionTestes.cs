using System.IO;
using FluentAssertions;
using Xunit;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace BuildTools.Testes.Actions;

public class NotificarSlackActionTestes
{
    [Fact]
    public void NotificarSlackAction_DeveUsarSha7Caracteres_ParaWorkflowRun()
    {
        // Arrange
        var actionPath = Path.Combine(".github", "actions", "notificar-slack", "action.yml");
        
        // Act
        var actionContent = File.ReadAllText(actionPath);
        
        // Assert
        actionContent.Should().Contain("cut -c1-7");
        actionContent.Should().NotContain("cut -c1-6");
        
        // Verificar especificamente as duas linhas onde GITHUB_SHA_SHORT é definido
        var lines = actionContent.Split('\n');
        var githubShaShortLines = Array.FindAll(lines, line => line.Contains("GITHUB_SHA_SHORT="));
        
        githubShaShortLines.Should().HaveCount(2);
        githubShaShortLines.Should().AllSatisfy(line => line.Should().Contain("cut -c1-7"));
    }

    [Fact]
    public void NotificarSlackAction_DeveConterVariaveisCorretas()
    {
        // Arrange
        var actionPath = Path.Combine(".github", "actions", "notificar-slack", "action.yml");
        
        // Act
        var actionContent = File.ReadAllText(actionPath);
        
        // Assert
        actionContent.Should().Contain("workflow_run.head_sha");
        actionContent.Should().Contain("github.sha");
        actionContent.Should().Contain("GITHUB_SHA_SHORT");
        actionContent.Should().Contain("AUTHOR=");
        actionContent.Should().Contain("BUILD_URL=");
        actionContent.Should().Contain("BUILD_NUMBER=");
        actionContent.Should().Contain("COMMIT_URL=");
        actionContent.Should().Contain("EVENT_NAME=");
        actionContent.Should().Contain("STATUS=");
    }
}