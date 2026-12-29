using System.Text.Json;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Only fixed labels are contracts. Slot descriptions, values and other dynamic text can start empty.
static class RequiredUi
{
    public static int Check(string repo)
    {
        const string project = "sub-terra/Assets/_Project/";
        const string ui = project + "Scripts/App/UI/";
        var sources = new Dictionary<string, MethodDeclarationSyntax[]>();
        var required = new HashSet<string>(StringComparer.Ordinal);
        var errors = 0;
        void Error(string file, string message)
        {
            Console.Error.WriteLine($"error {file}: {message}");
            errors++;
        }

        IEnumerable<T> Nodes<T>(string file, string method) where T : Microsoft.CodeAnalysis.SyntaxNode
        {
            if (!sources.TryGetValue(file, out var methods))
            {
                var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(repo, ui + file)));
                methods = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().ToArray();
                sources.Add(file, methods);
            }
            return methods.Where(m => m.Identifier.ValueText == method)
                .SelectMany(m => m.DescendantNodes().OfType<T>());
        }

        InvocationExpressionSyntax[] Calls(string file, string method) =>
            Nodes<InvocationExpressionSyntax>(file, method).ToArray();

        static bool Matches(ExpressionSyntax expression, string expected) =>
            SyntaxFactory.AreEquivalent(expression, SyntaxFactory.ParseExpression(expected));

        void Require(InvocationExpressionSyntax[] calls, string file, string setter, string target, string key,
            string? label = null, bool translated = false)
        {
            required.Add(key);
            var matches = calls.Where(c => Matches(c.Expression, setter))
                .Select(c => c.ArgumentList.Arguments)
                .Where(args => args.Count >= 2 && Matches(args[0].Expression, target) &&
                    (label == null || (args.Count == 3 && Matches(args[1].Expression, $"\"{label}\""))))
                .ToArray();
            if (matches.Length == 1)
            {
                var value = matches[0].Last().Expression;
                if (!translated && Matches(value, $"\"{key}\"")) return;
                if (translated && value is InvocationExpressionSyntax get &&
                    Matches(get.Expression, "LocalizationService.Get") && get.ArgumentList.Arguments.Count > 0 &&
                    Matches(get.ArgumentList.Arguments[0].Expression, $"\"{key}\"")) return;
            }
            Error(ui + file, $"expected one {setter} binding for {target} {label} -> {key}");
        }

        const string view = "MainMenu/MainMenuView.cs";
        var buttons = Calls(view, "RefreshMenuLabels");
        foreach (var (target, key) in new[] {
            ("newGameButton", "main_menu.new_game"), ("settingsButton", "main_menu.settings"),
            ("quitButton", "main_menu.quit"), ("overwriteConfirmButton", "main_menu.confirm"),
            ("overwriteCancelButton", "settings.cancel"), ("deleteConfirmButton", "main_menu.delete"),
            ("deleteCancelButton", "settings.cancel") })
            Require(buttons, view, "SetButtonLabel", target, key);
        Require(buttons, view, "SetNamedLabel", "overwriteConfirmRoot", "main_menu.overwrite_title", "OverwriteTitle");
        Require(buttons, view, "SetNamedLabel", "deleteConfirmRoot", "main_menu.delete_title", "DeleteTitle");

        const string presenter = "MainMenu/MainMenuPresenter.cs";
        required.Add("main_menu.start_expedition");
        required.Add("main_menu.continue");
        var actions = Calls(presenter, "SelectSlot").Where(c => Matches(c.Expression, "view.SetPrimaryAction")).ToArray();
        if (actions.Length != 1 || actions[0].ArgumentList.Arguments.Count == 0 ||
            !Matches(actions[0].ArgumentList.Arguments[0].Expression,
                "LocalizationService.Get(empty ? \"main_menu.start_expedition\" : \"main_menu.continue\")"))
            Error(ui + presenter, "expected main_menu.start_expedition for empty slots and main_menu.continue otherwise");

        const string settings = "MainMenu/SettingsControlPresentation.cs";
        var preview = Calls(settings, "RefreshPreview");
        foreach (var button in new[] { "apply", "cancel", "defaults" })
            Require(preview, settings, "SetLabel", $"FindButtonLabel(buttons.{button})", "settings." + button, translated: true);
        Require(preview, settings, "SetLabel", "labels.reduceMotion", "settings.reduce_animation_effects", translated: true);
        Require(preview, settings, "SetLabel", "labels.frameRate", "settings.frame_rate", translated: true);
        Require(preview, settings, "SetLabel", "labels.bgmHint", "settings.bgm_hint", translated: true);

        string Get(string key)
        {
            required.Add(key);
            return $"LocalizationService.Get(\"{key}\")";
        }

        void Expect(string file, string method, string expression)
        {
            var expected = SyntaxFactory.ParseExpression(expression);
            if (expected.ContainsDiagnostics || !Nodes<ExpressionSyntax>(file, method)
                .Any(e => SyntaxFactory.AreEquivalent(e, expected)))
                Error(ui + file, $"{method} missing {expression}");
        }

        const string surface = "SurfaceBase/SurfaceBaseView.cs";
        var baseLabels = Calls(surface, "RefreshBaseLabels");
        Expect(surface, "RefreshBaseLabels", "title.text = " + Get("surface.ui.surface_base"));
        foreach (var (target, key) in new[] {
            ("settingsButton", "main_menu.settings"), ("exploreButton", "surface.ui.explore_mine"),
            ("quitButton", "main_menu.quit"), ("upgradeButton", "surface.ui.upgrades"),
            ("inventoryButton", "surface.ui.inventory"),
            ("content.Find(\"QuestButton\")?.GetComponent<Button>()", "surface.ui.quests"),
            ("content.Find(\"OpenSellButton\")?.GetComponent<Button>()", "economy.sell.title") })
            Require(baseLabels, surface, "SetButtonLabel", target, key, translated: true);

        const string hud = "HUD/BasicHudView.cs";
        var gauges = Calls(hud, "RefreshLocalizedLabels");
        foreach (var gauge in new[] { "Energy", "Health", "Oxygen" })
            Require(gauges, hud, "SetGaugeLabel", $"\"{gauge}Label\"", "hud." + gauge.ToLowerInvariant());

        const string formatter = "HUD/HudFormatter.cs";
        foreach (var (method, key) in new[] {
            ("FormatGold", "hud.gold_amount"), ("FormatDepth", "hud.depth_meters"),
            ("FormatCargo", "hud.cargo"), ("FormatCargoSummary", "hud.inventory_summary"),
            ("FormatUnsettledValue", "hud.unsettled_amount") })
            Expect(formatter, method, Get(key));
        foreach (var (branch, key) in new[] {
            ("GasRiskLevel.Elevated", "hud.gas_risk.elevated"),
            ("GasRiskLevel.Hazard", "hud.gas_risk.hazard"), ("default", "hud.gas_risk.safe") })
        {
            var lookup = Get(key);
            if (!Nodes<SwitchSectionSyntax>(formatter, "FormatGasRisk").Any(section =>
                section.Labels.Any(l => branch == "default" ? l is DefaultSwitchLabelSyntax :
                    l is CaseSwitchLabelSyntax c && Matches(c.Value, branch)) &&
                section.Statements.OfType<ReturnStatementSyntax>().Any(r => r.Expression != null && Matches(r.Expression, lookup))))
                Error(ui + formatter, $"FormatGasRisk expected {branch} {key}");
        }

        const string quest = "Tutorial/DemoObjectiveView.cs";
        const string details = "ApplyQuestDetailsVisual";
        Require(Calls(quest, "SetObjective"), quest, "SetLocalizedLabel",
            "objectiveTitleText != null ? objectiveTitleText.transform.parent : null", "quest.mission_hint", "QuestMissionLabel");
        Expect(quest, "RefreshBriefingFont", "briefingButtonLabel.text = " + Get("quest.briefing_confirm"));
        Expect(quest, details, "missionHeader.text = " + Get("quest.mission_details"));
        Expect(quest, details, "detailsRewardText.text = " + Get("quest.reward_none"));
        Require(Calls(quest, details), quest, "SetLocalizedLabel", "panel", "quest.reward_header", "QuestRewardHeader");
        required.UnionWith(["quest.all_goals", "quest.cleared", "quest.in_progress", "quest.incomplete"]);
        Expect(quest, details, "detailsStatusText.text = LocalizationService.Get(demoFinished ? \"quest.all_goals\" " +
            ": cleared ? \"quest.cleared\" : current ? \"quest.in_progress\" : \"quest.incomplete\")");
        var claim = Calls(quest, "SetClaimText");
        Require(claim, quest, "SetLocalizedLabel", "claimRoot != null ? claimRoot.transform : null",
            "quest.claim_description", "ClaimDescription");
        Require(claim, quest, "SetLocalizedLabel", "claimRewardRow", "quest.reward", "ClaimRewardLabel");
        Expect("Tutorial/DemoObjectivePresenter.cs", "RenderClaimText",
            $"view?.SetClaimText({Get("quest.claim_title")}, questTitle, reward.FormatLocalized(), {Get("quest.claim_hint")})");

        foreach (var language in new[] { "ko", "en" })
        {
            var path = project + "Resources/Localization/" + language + ".json";
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(repo, path)));
            var present = json.RootElement.GetProperty("entries").EnumerateArray()
                .Where(e => e.TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrWhiteSpace(v.GetString()))
                .Select(e => e.GetProperty("key").GetString()).ToHashSet(StringComparer.Ordinal);
            foreach (var key in required.Except(present))
                Error(path, $"missing or empty required UI translation {key}");
        }
        Console.WriteLine($"Required UI: {required.Count} keys (ko/en), {errors} errors.");
        return errors == 0 ? 0 : 1;
    }
}
