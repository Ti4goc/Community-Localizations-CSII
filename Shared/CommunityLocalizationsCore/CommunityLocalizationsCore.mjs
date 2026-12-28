/*!
 * Cities: Skylines II UI Module
 *
 * Id: CommunityLocalizationsCore
 * Author: Ti4goc
 * Version: 0.1.0
 * Dependencies:
 */

// Plain JavaScript on purpose: no npm or webpack step is needed.
const { bindValue } = window["cs2/api"];

const GROUP = "CommunityLocalizationsCore";
const SWEEP_INTERVAL_MS = 250;

// Where each supported mod draws its text. The key must match the name of the
// JSON file in FixedText/<locale>/. Nothing outside these elements is touched.
const TARGETS = {
  ParkManager: {
    roots: ['[data-testid="park-panel"]', '[data-testid="asset-window"]'],
    // The game draws tooltips outside the panel. They are only searched while
    // one of the roots above is on screen.
    tooltips: ['[class*="tooltip"]', '[class*="balloon"]'],
  },
};

const SKIPPED_TAGS = new Set(["INPUT", "TEXTAREA", "SCRIPT", "STYLE"]);
const MAX_DEPTH = 4;

const escapeRegExp = (text) => text.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");

/** Turns { "English {0}": "Translation {0}" } into a translate function. */
export const createTranslator = (table) => {
  const exact = new Map();
  const patterns = [];

  for (const [source, target] of Object.entries(table)) {
    if (!target) continue;
    const parts = source.split(/\{(\d+)\}/);
    if (parts.length === 1) {
      exact.set(source, target);
      continue;
    }
    // Odd positions hold the placeholder numbers, even ones the fixed text.
    const names = parts.filter((_, index) => index % 2 === 1);
    const literals = parts.filter((_, index) => index % 2 === 0);
    patterns.push({
      regex: new RegExp(`^${literals.map(escapeRegExp).join("([\\s\\S]+?)")}$`),
      names,
      target,
      weight: literals.join("").length,
    });
  }
  // The most specific sentence wins.
  patterns.sort((a, b) => b.weight - a.weight);

  const translate = (text, depth = 0) => {
    const direct = exact.get(text);
    if (direct !== undefined) return direct;
    if (depth >= MAX_DEPTH) return text;
    for (const { regex, names, target } of patterns) {
      const match = regex.exec(text);
      if (!match) continue;
      // An argument may itself be a translatable sentence.
      return target.replace(/\{(\d+)\}/g, (placeholder, name) => {
        const index = names.indexOf(name);
        return index < 0 ? placeholder : translate(match[index + 1], depth + 1);
      });
    }
    return text;
  };

  return (text) => {
    const trimmed = text.trim();
    if (!trimmed) return text;
    const result = translate(trimmed);
    return result === trimmed ? text : text.replace(trimmed, () => result);
  };
};

const query = (selectors) => {
  const found = [];
  for (const selector of selectors) {
    try {
      found.push(...document.querySelectorAll(selector));
    } catch {
      // The game's UI engine may not support every selector.
    }
  }
  return found;
};

const forEachText = (node, action) => {
  if (node.nodeType === 3) {
    action(node);
    return;
  }
  if (node.nodeType !== 1 || SKIPPED_TAGS.has(node.tagName)) return;
  for (let i = 0; i < node.childNodes.length; i++) forEachText(node.childNodes[i], action);
};

/** Keeps the text of one mod translated while its panel is open. */
const createTarget = ({ roots, tooltips }) => {
  let translate = null;
  let seen = new WeakMap(); // text node -> { source, shown }
  let observed = new WeakSet();
  let observer = null;

  const translateNode = (node) => {
    const current = node.nodeValue;
    const known = seen.get(node);
    if (!current || (known && known.shown === current)) return;
    const shown = translate(current);
    seen.set(node, { source: current, shown });
    if (shown !== current) node.nodeValue = shown;
  };

  const restoreNode = (node) => {
    const known = seen.get(node);
    if (known && known.shown === node.nodeValue) node.nodeValue = known.source;
  };

  const sweep = () => {
    if (!translate) return;
    const open = query(roots);
    if (open.length === 0) return;
    for (const root of open) {
      if (observer && !observed.has(root)) {
        observed.add(root);
        observer.observe(root, { childList: true, characterData: true, subtree: true });
      }
      forEachText(root, translateNode);
    }
    for (const tooltip of query(tooltips)) forEachText(tooltip, translateNode);
  };

  const setTable = (table) => {
    if (observer) observer.disconnect();
    for (const root of query([...roots, ...tooltips])) forEachText(root, restoreNode);
    seen = new WeakMap();
    observed = new WeakSet();
    translate = table ? createTranslator(table) : null;
    // The observer avoids a flash of English; the sweep below is the safety net.
    observer = translate && typeof MutationObserver === "function"
      ? new MutationObserver(sweep) : null;
    sweep();
  };

  return { setTable, sweep };
};

const register = () => {
  const targets = Object.entries(TARGETS)
    .map(([name, config]) => ({ name, target: createTarget(config) }));

  const apply = (json) => {
    let tables = {};
    try {
      tables = JSON.parse(json || "{}");
    } catch (error) {
      console.error(`[${GROUP}] Invalid translation data`, error);
    }
    for (const { name, target } of targets) target.setTable(tables[name]);
  };

  const subscription = bindValue(GROUP, "Tables", "{}").subscribe(apply);
  apply(subscription.value);
  setInterval(() => targets.forEach(({ target }) => target.sweep()), SWEEP_INTERVAL_MS);
};

export default register;
export const hasCSS = false;
