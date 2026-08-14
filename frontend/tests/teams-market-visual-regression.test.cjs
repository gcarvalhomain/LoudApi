const test = require("node:test");
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");

const frontendRoot = path.resolve(__dirname, "..");
const css = fs.readFileSync(
  path.join(frontendRoot, "visual", "styles", "velotv-events.css"),
  "utf8"
);

test("teams hero image uses a direct CDN asset instead of an external image optimizer", () => {
  const rootBlock = css.match(/:root\s*\{(?<body>[^}]*)\}/s);

  assert.ok(rootBlock, "root CSS variables should exist");
  assert.match(rootBlock.groups.body, /--teams-hero-image:\s*url\("https:\/\/cdn\.sanity\.io\/images\//);
  assert.doesNotMatch(rootBlock.groups.body, /sheepesports\.com\/_next\/image/);
});

test("market lower value card uses dark readable text", () => {
  assert.match(
    css,
    /\.market-intro-transition\s*\+\s*\.feature-panel\s+\.story:first-child\s+h2\s*\{[^}]*color:\s*var\(--ink\)/s
  );
});
