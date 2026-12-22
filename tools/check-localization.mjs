// Run with "node tools/check-localization.mjs" from the repository root.
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const directory = new URL('../sub-terra/Assets/_Project/Resources/Localization/', import.meta.url);
const errors = [];

// Existing translations sometimes spell out facility names or use a different
// language-specific argument. Require the exact pair, including repeated uses.
const distinctArguments = new Map([
    ['guide.gold.uses', ['0', '']],
    ['guide.powered.range', ['0', '']],
    ['guide.settlement.exceptions', ['0', '']],
    ['guide.support.effect', ['0', '']],
    ['guide.support.height', ['0', '']],
    ['guide.portal.destination', ['0', '']],
    ['guide.elevator.supply', ['0 1 2', '']],
    ['guide.mineral.storage', ['0', '']],
    ['guide.fuel.storage', ['0', '']],
    ['guide.ctrl.interact.approach_a_storage_chest_charger_clinic_settlement', ['0 1 2 3 4 5 6', '']],
    ['guide.ctrl.interact.the_facility_opens_a_window_or_applies', ['0 1 2', '']],
    ['guide.ctrl.interact.chargers_and_clinics_have_a_cooldown_it', ['0 1 2', '2']],
    ['guide.mech.health.press_e_at_a_powered_clinic_cooldown', ['0 1 2', '1 3']],
    ['guide.mech.health.the_upgrade_reduces_cargo_losses', ['0', '1']],
    ['guide.mech.power.power_refills_at_the_surface_base_underground', ['0 1', '1']],
    ['guide.mech.cargo.store_resources_in_a_chest_or_sell', ['0 1', '']],
    ['guide.mech.grid.the_elevator_and_outposts_supply_power_nearby', ['0 0', '']],
    ['guide.mech.grid.chargers_clinics_and_settlement_terminals_work_within', ['0 1 2', '']],
    ['guide.mech.grid.see_the_cctv_list_at_the_outpost', ['0', '']],
    ['guide.mech.core.press_e_near_the_outpost_to_open', ['0', '']],
    ['guide.mech.core.the_list_shows_powered_chargers_clinics_and', ['0 1 2', '']],
    ['guide.label.outpost_functions', ['0', '']],
    ['guide.mech.core.the_cctv_window_closes_when_you_leave', ['0', '']],
    ['guide.mech.gas.outposts_provide_gas_purification_zones_the_upgrade', ['0 1', '2']],
    ['facility.interaction.power_disconnected', ['0 1', '0']],
    ['facility.cooldown.whole_minutes', ['0 1', '0 1 2']],
    ['drone.guidance.gas_warning', ['0 1', '0']],
]);

function signature(text, location) {
    // Match the project's numeric formats and named drone tokens. Doubled
    // braces are literal braces. Translations can reorder the arguments.
    const args = [];
    const token = /\{\{|\}\}|\{(\d+(?::(?:N0|00|0\.0|0\.##))?|[A-Za-z_]\w*)\}|[{}]/g;
    for (const match of text.matchAll(token)) {
        if (match[1]) {
            args.push(match[1]);
        } else if (match[0].length === 1) {
            errors.push(location + ': malformed or unsupported placeholder at character ' + (match.index + 1));
            break;
        }
    }
    return args.sort().join(' ');
}

function load(language) {
    const file = language + '.json';
    const path = fileURLToPath(new URL(file, directory));
    let data;
    try {
        data = JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, ''));
    } catch (error) {
        throw new Error(file + ': ' + error.message);
    }
    if (!Array.isArray(data?.entries) || !data.entries.length) {
        throw new Error(file + ': expected a non-empty entries array');
    }

    const entries = new Map();
    for (const [index, entry] of data.entries.entries()) {
        const location = file + ' entries[' + index + ']';
        const key = entry?.key;
        if (typeof key !== 'string' || !key.trim() || key.trim() !== key) {
            errors.push(location + ': invalid key');
            continue;
        }
        if (entries.has(key)) {
            errors.push(location + ': duplicate key ' + key);
            continue;
        }
        if (typeof entry.value !== 'string' || !entry.value.trim()) {
            errors.push(location + ': empty translation for ' + key);
            entries.set(key, null);
            continue;
        }
        if (language === 'en' && /\p{Script=Hangul}/u.test(entry.value)) {
            errors.push(location + ': Hangul in English translation for ' + key);
        }
        entries.set(key, signature(entry.value, file + ' ' + key));
    }
    return entries;
}

try {
    const ko = load('ko');
    const en = load('en');
    for (const key of new Set([...ko.keys(), ...en.keys()])) {
        if (!ko.has(key) || !en.has(key)) {
            errors.push((ko.has(key) ? 'en' : 'ko') + '.json: missing key ' + key);
            continue;
        }
        const left = ko.get(key);
        const right = en.get(key);
        if (left === null || right === null) continue;
        const expected = distinctArguments.get(key);
        if (expected ? left !== expected[0] || right !== expected[1] : left !== right) {
            errors.push(key + ': argument mismatch ko=[' + left + '] en=[' + right + ']');
        }
    }
    if (!errors.length) console.log('Localization OK: ' + ko.size + ' matching keys (ko/en).');
} catch (error) {
    errors.push(error.message);
}
if (errors.length) {
    for (const error of errors) console.error(error);
    process.exitCode = 1;
}
