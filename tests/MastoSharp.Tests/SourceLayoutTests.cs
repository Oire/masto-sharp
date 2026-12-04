using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Oire.MastoSharp.Tests;

/// <summary>
/// One type per file, strictly: every source file under <c>src/</c>, <c>tests/</c> and
/// <c>samples/</c> declares exactly one top-level type, named after the file (a generic type's
/// arity left out: <c>Page&lt;T&gt;</c> in <c>Page.cs</c>), and no type is nested in another.
/// </summary>
public class SourceLayoutTests {
    private const string SolutionFileName = "Oire.MastoSharp.slnx";

    private static readonly string[] SourceFolders = ["src", "tests", "samples"];

    // The one exception to the rule: a Program.cs of top-level statements, which declares no type.
    // Each such file is named here, so a stray file of statements anywhere else still fails.
    private static readonly string[] TopLevelStatementFiles = ["samples/MastoSharp.Samples.Cli/Program.cs"];

    [Fact]
    public void EverySourceFile_DeclaresExactlyOneTopLevelTypeNamedAfterIt() {
        var root = FindRepositoryRoot();

        var problems = EnumerateSourceFiles(root)
            .SelectMany(path => CheckFile(ToRelativePath(root, path), File.ReadAllText(path)))
            .ToList();

        problems.Should().BeEmpty("every source file declares exactly one top-level type, named after the file");
    }

    // Guards the test above: with a wrong root or a wrong filter it would find no files and pass.
    [Fact]
    public void TheLayoutCheck_SeesTheFilesItKnows() {
        var root = FindRepositoryRoot();

        var files = EnumerateSourceFiles(root).Select(path => ToRelativePath(root, path)).ToList();

        files.Should().Contain("src/MastoSharp/MastoSharpInfo.cs")
            .And.Contain("tests/MastoSharp.Tests/SourceLayoutTests.cs")
            .And.NotContain(file => file.Contains("/obj/") || file.Contains("/bin/"));
    }

    [Theory]
    [InlineData("src/A/Widget.cs", "namespace A; public class Widget { }")]
    [InlineData("src/A/Page.cs", "namespace A; public sealed record Page<T>(T Item);")]
    [InlineData("src/A/Kind.cs", "namespace A; public enum Kind { One }")]
    [InlineData("src/A/IThing.cs", "namespace A; public interface IThing { }")]
    [InlineData("src/A/Id.cs", "namespace A; public readonly record struct Id(string Value);")]
    [InlineData("src/A/Handler.cs", "namespace A; public delegate void Handler();")]
    [InlineData("src/A/Old.cs", "namespace A { internal static class Old { } }")]
    [InlineData("samples/MastoSharp.Samples.Cli/Program.cs", "System.Console.WriteLine(1);")]
    public void CheckFile_AcceptsOneTopLevelTypeNamedAfterTheFile(string path, string source) =>
        CheckFile(path, source).Should().BeEmpty();

    [Theory]
    [InlineData("src/A/Two.cs", "namespace A; public class Two { } public class Three { }", "2 types")]
    [InlineData("src/A/Outer.cs", "namespace A; public class Outer { private sealed class Inner { } }", "nests")]
    [InlineData("src/A/Outer.cs", "namespace A; public class Outer { public enum Inner { One } }", "nests")]
    [InlineData("src/A/Outer.cs", "namespace A; public class Outer { public delegate void Inner(); }", "nests")]
    [InlineData("src/A/Wrong.cs", "namespace A; public class Right { }", "named Right")]
    [InlineData("src/A/Empty.cs", "namespace A;", "no type")]
    [InlineData("src/A/GlobalUsings.cs", "global using System.Text;", "no type")]
    [InlineData("src/A/Script.cs", "System.Console.WriteLine(1);", "no type")]
    public void CheckFile_RejectsEverythingElse(string path, string source, string reason) =>
        CheckFile(path, source).Should().ContainSingle().Which.Should().Contain(path).And.Contain(reason);

    internal static IReadOnlyList<string> CheckFile(string relativePath, string source) {
        var root = CSharpSyntaxTree.ParseText(source, path: relativePath).GetRoot();
        var fileName = Path.GetFileNameWithoutExtension(relativePath);

        var types = root.DescendantNodes().Where(IsTypeDeclaration).ToList();
        var nested = types.Where(type => type.Ancestors().Any(IsTypeDeclaration)).ToList();
        var topLevel = types.Except(nested).ToList();

        if (types.Count == 0) {
            var isAllowedProgram = TopLevelStatementFiles.Contains(relativePath, StringComparer.Ordinal)
                && root.ChildNodes().OfType<GlobalStatementSyntax>().Any();

            return isAllowedProgram ? [] : [$"{relativePath}: declares no type"];
        }

        var problems = new List<string>();

        foreach (var type in nested) {
            var outer = type.Ancestors().First(IsTypeDeclaration);
            problems.Add($"{relativePath}: {NameOf(outer)} nests {NameOf(type)}");
        }

        if (topLevel.Count > 1) {
            problems.Add($"{relativePath}: declares {topLevel.Count} types ({string.Join(", ", topLevel.Select(NameOf))})");
        } else if (topLevel.Count == 1 && NameOf(topLevel[0]) != fileName) {
            problems.Add($"{relativePath}: the file is named {fileName} but its type is named {NameOf(topLevel[0])}");
        }

        return problems;
    }

    private static bool IsTypeDeclaration(SyntaxNode node) =>
        node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax;

    // The identifier alone, so a generic type's arity is left out.
    private static string NameOf(SyntaxNode node) => node switch {
        BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
        DelegateDeclarationSyntax @delegate => @delegate.Identifier.ValueText,
        _ => throw new ArgumentException($"Not a type declaration: {node.Kind()}", nameof(node)),
    };

    private static IEnumerable<string> EnumerateSourceFiles(string root) =>
        SourceFolders
            .Select(folder => Path.Combine(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Where(path => !IsBuildOutput(ToRelativePath(root, path)))
            .Order(StringComparer.Ordinal);

    private static bool IsBuildOutput(string relativePath) =>
        relativePath.Split('/').Any(segment => segment is "bin" or "obj");

    private static string ToRelativePath(string root, string path) =>
        Path.GetRelativePath(root, path).Replace('\\', '/');

    private static string FindRepositoryRoot() {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null;
            directory = directory.Parent) {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName))) {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException(
            $"No {SolutionFileName} found above {AppContext.BaseDirectory}, so the source files cannot be found.");
    }
}
