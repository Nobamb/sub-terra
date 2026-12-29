using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

if (args.Length > 2)
{
    Console.Error.WriteLine("Usage: LocalizationSource [current-repo [base-repo]]");
    return 2;
}

try
{
    if (args.FirstOrDefault() == "--required-ui")
        return RequiredUi.Check(args.ElementAtOrDefault(1) ?? ".");

    var current = Scan(args.FirstOrDefault() ?? ".");
    // Match occurrences, not line numbers. A second copy of old text is a new issue.
    var baseline = (args.Length == 2 ? Scan(args[1]) : current)
        .CountBy(f => f.Id).ToDictionary();
    int errors = 0;
    foreach (var finding in current)
    {
        var id = finding.Id;
        bool known = baseline.GetValueOrDefault(id) > 0;
        if (known) baseline[id]--;
        else errors++;
        var text = JsonSerializer.Serialize(id.Value, Display.Options);
        Console.WriteLine($"{(known ? "warning" : "error")} {id.File}:{finding.Line} {id.Rule} {text}");
    }

    Console.WriteLine($"Localization source: {current.Count - errors} warnings, {errors} new errors" +
        (args.Length == 2 ? "." : " (report only, no base directory)."));
    return errors == 0 ? 0 : 1;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Cannot check localization source: {ex.Message}");
    return 2;
}

static List<Finding> Scan(string repo)
{
    const string project = "sub-terra/Assets/_Project/";
    const string scripts = project + "Scripts/";
    var keys = new HashSet<string>(StringComparer.Ordinal);
    foreach (var code in new[] { "ko", "en" })
    {
        var file = Path.Combine(repo, project, "Resources/Localization", code + ".json");
        using var json = JsonDocument.Parse(File.ReadAllText(file));
        foreach (var entry in json.RootElement.GetProperty("entries").EnumerateArray())
            keys.Add(entry.GetProperty("key").GetString()!);
    }

    var trees = Directory.EnumerateFiles(Path.Combine(repo, scripts), "*.cs", SearchOption.AllDirectories)
        .Order(StringComparer.Ordinal)
        .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file),
            path: Path.GetRelativePath(repo, file).Replace('\\', '/'))).ToArray();
    if (trees.Length == 0) throw new InvalidDataException("No runtime C# files under " + repo);

    // Resolve const keys (also across files) without building or executing game assemblies.
    var compilation = CSharpCompilation.Create("LocalizationScan", trees,
        [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)]);
    var results = new List<Finding>();
    foreach (var tree in trees)
    {
        var root = tree.GetCompilationUnitRoot();
        var imports = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
            .Where(u => u.Name?.ToString().Split('.').Last() == "LocalizationService").ToArray();
        var receivers = imports.Select(u => u.Alias?.Name.Identifier.ValueText).OfType<string>().ToHashSet();
        receivers.Add("LocalizationService");
        bool staticGet = imports.Any(u => u.StaticKeyword.IsKind(SyntaxKind.StaticKeyword));
        SemanticModel? model = null;

        void Report(SyntaxNode node, string rule, string text)
        {
            var line = node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
            results.Add(new(new(tree.FilePath, rule, text), line));
        }

        foreach (var node in root.DescendantNodes())
        {
            var text = node switch
            {
                LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression)
                    => literal.Token.ValueText,
                InterpolatedStringTextSyntax part => part.TextToken.ValueText,
                _ => null
            };
            if (text != null && Display.Hangul.IsMatch(text) && !DiagnosticOnly(node))
                Report(node, "inline Korean", text);

            // DemoObjectiveDefinition builds these three keys from the saved quest ID.
            if (node is VariableDeclaratorSyntax { Initializer.Value: var value } variable &&
                variable.Parent?.Parent is FieldDeclarationSyntax field &&
                field.Parent is ClassDeclarationSyntax { Identifier.ValueText: "DemoObjectiveIds" } &&
                field.Modifiers.Any(SyntaxKind.ConstKeyword))
            {
                model ??= compilation.GetSemanticModel(tree);
                if (model.GetConstantValue(value).Value is string id)
                    foreach (var suffix in new[] { ".title", ".description", ".hint" })
                        if (!keys.Contains(id + suffix)) Report(value, "missing in ko.json and en.json", id + suffix);
            }

            ArgumentListSyntax? list = node switch
            {
                InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } call
                    when member.Name.Identifier.ValueText == "Get" &&
                         receivers.Contains(member.Expression.GetLastToken().ValueText) => call.ArgumentList,
                InvocationExpressionSyntax { Expression: IdentifierNameSyntax name } call
                    when name.Identifier.ValueText == "Get" && (staticGet ||
                         call.Ancestors().OfType<ClassDeclarationSyntax>().Any(c => c.Identifier.ValueText == "LocalizationService"))
                    => call.ArgumentList,
                ObjectCreationExpressionSyntax creation when creation.Type.GetLastToken().ValueText == "ReasonText"
                    => creation.ArgumentList,
                _ => null
            };
            if (list == null || list.Arguments.Count == 0) continue;
            var keyArgument = list.Arguments.FirstOrDefault(a => a.NameColon?.Name.Identifier.ValueText == "key")
                ?? list.Arguments[0];
            model ??= compilation.GetSemanticModel(tree);
            if (model.GetConstantValue(keyArgument.Expression).Value is string key && !keys.Contains(key))
                Report(keyArgument, "missing in ko.json and en.json", key);
        }
    }
    return results;
}

static bool DiagnosticOnly(SyntaxNode node) => node.Ancestors().Any(a => a switch
{
    AttributeSyntax => true,
    ObjectCreationExpressionSyntax obj => obj.Type.GetLastToken().ValueText.EndsWith("Exception", StringComparison.Ordinal),
    InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax member } =>
        member.Expression.GetLastToken().ValueText == "Debug" &&
        member.Name.Identifier.ValueText.StartsWith("Log", StringComparison.Ordinal),
    _ => false
});

record FindingId(string File, string Rule, string Value);
record Finding(FindingId Id, int Line);

static class Display
{
    public static readonly Regex Hangul = new(@"[\uAC00-\uD7A3\u1100-\u11FF\u3131-\u318E\uA960-\uA97C\uD7B0-\uD7FB\uFFA0-\uFFDC]");
    public static readonly JsonSerializerOptions Options = new()
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
}
