const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");

const {
  initInnerPageIntroTransitions
} = require("../visual/scripts/inner-page-intro-transition.js");

const frontendRoot = path.resolve(__dirname, "..");
const html = fs.readFileSync(path.join(frontendRoot, "tournament.html"), "utf8");
const css = fs.readFileSync(
  path.join(frontendRoot, "visual", "styles", "velotv-events.css"),
  "utf8"
);

test("tournament uses the same intro transition pattern as market", () => {
  assert.match(
    html,
    /class="inner-page-intro-transition tournament-intro-transition"[^>]*data-inner-intro-transition/
  );
  assert.match(html, /class="[^"]*inner-intro-stage[^"]*"/);
  assert.match(html, /class="[^"]*inner-intro-content[^"]*"/);
  assert.match(html, /scroll-progress-smoothing\.js/);
  assert.match(html, /inner-page-intro-transition\.js/);
});

test("tournament hero is a proportional presentation background", () => {
  const inlineHeroRule = html.match(
    /\.tournament-page\s+\.tournament-intro-transition\s+\.page-hero\s*\{(?<body>[^}]*)\}/s
  );

  assert.ok(inlineHeroRule, "tournament page should override the hero locally");
  assert.match(inlineHeroRule.groups.body, /url\("https:\/\/esportsinsider\.com\/wp-content\/uploads\/2025\/08\/esl-cologne-major-2026\.jpg"\)\s+center\s+\/\s+cover/);
  assert.doesNotMatch(html, /tournament-hero-media/);
});

test("static inner intro wrappers are not wired to scroll animation", () => {
  const values = {};
  const staticWrapper = {
    dataset: { innerIntroMode: "static" },
    getBoundingClientRect: () => ({ top: 0 }),
    classList: { add: (name) => { values.className = name; } },
    style: { setProperty: (name, value) => { values[name] = value; } }
  };
  const animatedWrapper = {
    dataset: {},
    getBoundingClientRect: () => ({ top: -500 }),
    classList: { add: (name) => { values.animatedClassName = name; } },
    style: { setProperty: (name, value) => { values[name] = value; } }
  };
  const listeners = new Map();
  const documentRef = { querySelectorAll: () => [staticWrapper, animatedWrapper] };
  const windowRef = {
    innerHeight: 1000,
    scrollY: 0,
    matchMedia: () => ({ matches: false }),
    requestAnimationFrame: () => 1,
    cancelAnimationFrame: () => {},
    addEventListener: (name, callback) => listeners.set(name, callback)
  };

  assert.equal(initInnerPageIntroTransitions(documentRef, windowRef), 1);
  assert.equal(values.className, undefined);
  assert.equal(values.animatedClassName, "is-scroll-enhanced");
  assert.ok(listeners.has("scroll"));
});

test("tournament facts section uses a scroll background instead of fixed attachment", () => {
  const surfaceRule = css.match(/\.tournament-page\s+\.surface\s*\{(?<body>[^}]*)\}/s);

  assert.ok(surfaceRule, "tournament surface CSS rule should exist");
  assert.doesNotMatch(surfaceRule.groups.body, /\/\s*cover\s+fixed/);
});

test("tournament content after the hero uses a lightweight editorial layout", () => {
  const imageTags = html.match(/<img\b/g) || [];
  const lazyImageTags = html.match(/<img\b[^>]*loading="lazy"[^>]*decoding="async"[^>]*>/g) || [];
  const heavyBackgroundClasses = [
    "tournament-story-card",
    "tournament-mvp-card",
    "tournament-champion-card",
    "tournament-result-mvp-card",
    "tournament-prize-card",
    "tournament-grand-final-card"
  ];

  assert.equal(imageTags.length, 2, "only focused editorial images should remain after the hero");
  assert.equal(lazyImageTags.length, imageTags.length, "content images should be lazy decoded");
  assert.match(html, /class="[^"]*tournament-recap-section[^"]*inner-intro-content[^"]*"/);
  assert.match(html, /class="tournament-recap-layout"/);

  for (const className of heavyBackgroundClasses) {
    const rule = css.match(new RegExp(`\\.${className}\\s*\\{(?<body>[^}]*)\\}`, "s"));

    assert.ok(rule, `${className} CSS rule should exist`);
    assert.doesNotMatch(rule.groups.body, /url\(/, `${className} should not load background images`);
  }

  assert.match(
    css,
    /\.tournament-page\s+\.feature-panel\s*\{[^}]*min-height:\s*auto/s
  );
  assert.match(
    css,
    /\.tournament-page\s+\.photo-panel,\s*[\r\n\s]*\.tournament-page\s+\.story\s*\{[^}]*min-height:\s*clamp/s
  );
});
