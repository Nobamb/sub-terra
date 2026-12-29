// Run after dotnet build tools/LocalizationSource from the repository root.
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { mkdirSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';

const temp = mkdtempSync(join(tmpdir(), 'localization-source-'));
function fixture(name, code, keys) {
    const root = join(temp, name);
    const project = join(root, 'sub-terra/Assets/_Project');
    const scripts = join(project, 'Scripts');
    const languages = join(project, 'Resources/Localization');
    mkdirSync(scripts, { recursive: true });
    mkdirSync(languages, { recursive: true });
    writeFileSync(join(scripts, 'Keys.cs'), 'static class Keys { public const string Title = "ui." + "title"; }');
    writeFileSync(join(scripts, 'View.cs'), code);
    for (const lang of ['ko', 'en']) {
        const entries = keys.map(key => ({ key, value: lang }));
        writeFileSync(join(languages, lang + '.json'), JSON.stringify({ entries }));
    }
    return root;
}

const original = `
using static SubTerra.Shared.Localization.LocalizationService;
class View {
    string title = Get(Keys.Title);
    string other = LocalizationService.Get("old.missing");
    string status = "기존";
    // "주석" LocalizationService.Get("not.a.key")
    [Tooltip("도움말")] void Log() { Debug.Log("기록"); }
}`;
const keys = ['ui.title', 'other'];
function check(code, currentKeys, expectedErrors) {
    const current = fixture('current', code, currentKeys);
    const result = spawnSync('dotnet', ['run', '--no-build', '--project', 'tools/LocalizationSource',
        '--', current, join(temp, 'base')], { encoding: 'utf8' });
    assert.equal(result.status, expectedErrors.length ? 1 : 0, result.stderr + result.stdout);
    const errors = result.stdout.split(/\r?\n/).filter(line => line.startsWith('error '));
    assert.equal(errors.length, expectedErrors.length, result.stdout);
    for (const value of expectedErrors) assert(errors.some(line => line.includes(value)), result.stdout);
    return result.stdout;
}

try {
    fixture('base', original, keys);
    assert.match(check('\n' + original, keys, []), /2 warnings, 0 new errors/);
    check(original, ['other'], ['ui.title']);
    check(`using L = SubTerra.Shared.Localization.LocalizationService;
class DemoObjectiveIds { public const string Step = "quest.step"; }
class View {
    string title = L.Get("via.alias");
    object reason = new ReasonText("drone.reason");
    string label = """원시 문구""";
}`, ['quest.step.title', 'quest.step.description'], ['quest.step.hint', 'via.alias', 'drone.reason', '원시 문구']);
    check(original + `
class NewView {
    string copy = "기존";
    string label = $"골드 {42}";
    string popup = @"알림";
    string key = LocalizationService.Get("new.missing");
    string dynamicKey = LocalizationService.Get(GetId() + ".name");
}`, keys, ['기존', '골드', '알림', 'new.missing']);
    assert.match(check('class Fixed {}', keys, []), /0 warnings, 0 new errors/);
    // Mutate copies only. Valid but misplaced keys pass the general key-existence check.
    const ui = join(temp, 'ui');
    const project = 'sub-terra/Assets/_Project';
    const screens = project + '/Scripts/App/UI';
    const languages = project + '/Resources/Localization';
    mkdirSync(join(ui, languages), { recursive: true });
    function checkUi(broken) {
        for (const file of ['MainMenu/MainMenuView.cs', 'MainMenu/MainMenuPresenter.cs',
            'MainMenu/SettingsControlPresentation.cs', 'SurfaceBase/SurfaceBaseView.cs',
            'HUD/BasicHudView.cs', 'HUD/HudFormatter.cs', 'Tutorial/DemoObjectiveView.cs',
            'Tutorial/DemoObjectivePresenter.cs']) {
            const path = join(screens, file);
            mkdirSync(join(ui, dirname(path)), { recursive: true });
            let code = readFileSync(path, 'utf8');
            if (broken) code = code.replace('newGameButton, "main_menu.new_game"', 'newGameButton, "main_menu.quit"')
                .replace('empty ? "main_menu.start_expedition"', 'empty ? "main_menu.continue"')
                .replace('LocalizationService.Get("settings.apply")', '""')
                .replace('"surface.ui.explore_mine"', '"surface.ui.inventory"')
                .replace('SetGaugeLabel("OxygenLabel"', '// SetGaugeLabel("OxygenLabel"')
                .replace('"hud.gas_risk.safe"', '"hud.gas_risk.hazard"')
                .replace('"hud.gold_amount"', '"hud.depth_meters"')
                .replace('"quest.in_progress"', '"quest.incomplete"')
                .replace('"quest.claim_hint"', '"quest.claim_title"');
            writeFileSync(join(ui, path), code);
        }
        for (const language of ['ko', 'en']) {
            const path = join(languages, language + '.json');
            const data = JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, ''));
            if (broken) {
                data.entries = data.entries.filter(e => e.key !== 'main_menu.delete_title');
                if (language === 'en') data.entries.find(e => e.key === 'settings.cancel').value = '  ';
            }
            writeFileSync(join(ui, path), JSON.stringify(data));
        }
        const result = spawnSync('dotnet', ['run', '--no-build', '--project', 'tools/LocalizationSource',
            '--', '--required-ui', ui], { encoding: 'utf8' });
        assert.equal(result.status, broken ? 1 : 0, result.stderr + result.stdout);
        if (broken) {
            for (const message of ['newGameButton', 'main_menu.start_expedition', 'buttons.apply',
                'exploreButton', 'OxygenLabel', 'hud.gas_risk.safe', 'hud.gold_amount',
                'quest.in_progress', 'quest.claim_hint',
                'ko.json: missing or empty required UI translation main_menu.delete_title',
                'en.json: missing or empty required UI translation main_menu.delete_title',
                'en.json: missing or empty required UI translation settings.cancel'])
                assert.ok(result.stderr.includes(message), result.stderr);
        }
    }
    checkUi(false);
    checkUi(true);
    console.log('Localization source regression checks passed.');
} finally {
    rmSync(temp, { recursive: true, force: true });
}
