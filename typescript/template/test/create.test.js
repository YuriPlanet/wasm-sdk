import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { mkdtempSync, readFileSync, rmSync, writeFileSync, mkdirSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";
import { PassThrough } from "node:stream";
import test from "node:test";
import { fileURLToPath } from "node:url";
import { chooseProjectName, chooseTemplateKind, createProject } from "../bin/create-vera20k.js";

const tempRoots = [];

function temporaryDirectory() {
  const root = mkdtempSync(join(tmpdir(), "create-vera20k-test-"));
  tempRoots.push(root);
  return root;
}

test.after(() => {
  for (const root of tempRoots) rmSync(root, { recursive: true, force: true });
});

test("creates a rules project and uses the local SDK checkout", () => {
  const cwd = temporaryDirectory();
  const target = createProject("My Rules", { cwd });
  const projectPackage = JSON.parse(readFileSync(join(target, "package.json"), "utf8"));
  const config = JSON.parse(readFileSync(join(target, "vera.json"), "utf8"));

  assert.equal(projectPackage.name, "my-rules");
  assert.match(projectPackage.devDependencies["@vera20k/sdk"], /^file:/);
  assert.equal(projectPackage.devDependencies.typescript, "5.9.3");
  assert.equal(config.kind, "rules");
  assert.ok(readFileSync(join(target, ".gitignore"), "utf8"));
  assert.equal(readFileSync(join(target, "src", "index.ts"), "utf8").includes("onScenarioStart"), true);
});

test("creates a client UI project", () => {
  const cwd = temporaryDirectory();
  const target = createProject("my-ui", { cwd, kind: "ui" });
  const config = JSON.parse(readFileSync(join(target, "vera.json"), "utf8"));
  const source = readFileSync(join(target, "src", "index.ts"), "utf8");

  assert.equal(config.kind, "ui");
  assert.equal("vars" in config, false);
  assert.equal("notify" in config, false);
  assert.match(source, /@vera20k\/sdk\/client/);
});

test("creates an independent bot project", () => {
  const cwd = temporaryDirectory();
  const target = createProject("my-bot", { cwd, kind: "bot" });
  const projectPackage = JSON.parse(readFileSync(join(target, "package.json"), "utf8"));
  const config = JSON.parse(readFileSync(join(target, "vera.json"), "utf8"));
  const source = readFileSync(join(target, "src", "index.ts"), "utf8");

  assert.equal(config.kind, "bot");
  assert.equal(projectPackage.devDependencies["@vera20k/sdk"] !== undefined, true);
  assert.match(source, /onFrame/);
  assert.match(source, /@vera20k\/sdk"/);
});

test("keeps the legacy UI and bot aliases", () => {
  const cwd = temporaryDirectory();
  const ui = createProject("legacy-ui", { cwd, ui: true });
  const bot = createProject("legacy-bot", { cwd, bot: true });
  assert.equal(JSON.parse(readFileSync(join(ui, "vera.json"), "utf8")).kind, "ui");
  assert.equal(JSON.parse(readFileSync(join(bot, "vera.json"), "utf8")).kind, "bot");
});

test("asks for a missing project name and accepts Enter for the default", async () => {
  const cwd = temporaryDirectory();
  for (const [keys, expected] of [["  My Bot  \r", "My Bot"], ["\r", "vera20k-project"]]) {
    const input = new PassThrough();
    const output = new PassThrough();
    const name = chooseProjectName(undefined, { cwd, interactive: true, input, output });
    assert.match(output.read().toString(), /Project name:.*vera20k-project/);
    input.write(keys);
    assert.equal(await name, expected);
  }
});

test("validates the project directory before accepting a name", async () => {
  const cwd = temporaryDirectory();
  const taken = createProject("taken", { cwd });
  const name = await chooseProjectName(undefined, {
    cwd,
    interactive: true,
    prompt: async ({ validate }) => {
      assert.match(validate("   "), /project name/);
      assert.match(validate("my\x7fproject"), /control characters/);
      assert.match(validate(" taken "), /is not empty/);
      assert.match(validate(join(taken, "vera.json")), /is not a directory/);
      assert.equal(validate("free"), true);
      return "free";
    },
  });
  assert.equal(name, "free");
});

test("skips prompts for explicit arguments", async () => {
  const terminal = { interactive: true, prompt: () => assert.fail("unexpected prompt") };
  assert.equal(await chooseProjectName("my-ui", terminal), "my-ui");
  assert.equal(await chooseTemplateKind({ kind: "ui" }, terminal), "ui");
  assert.equal(await chooseTemplateKind({ bot: true }, terminal), "bot");
});

test("CLI accepts zero arguments or just a template in a non-interactive terminal", () => {
  const entry = fileURLToPath(new URL("../bin/create-vera20k.js", import.meta.url));
  for (const [args, expected] of [[[], "rules"], [["--kind", "bot"], "bot"], [["--ui"], "ui"]]) {
    const cwd = temporaryDirectory();
    execFileSync(process.execPath, [entry, ...args], { cwd, timeout: 5000 });
    const config = JSON.parse(readFileSync(join(cwd, "vera20k-project", "vera.json"), "utf8"));
    assert.equal(config.kind, expected);
  }
});

test("selects a template interactively when no option is provided", async () => {
  let promptConfig;
  const kind = await chooseTemplateKind({}, {
    interactive: true,
    prompt: async (config) => {
      promptConfig = config;
      return "bot";
    },
  });

  assert.equal(kind, "bot");
  assert.equal(promptConfig.message, "Select a template");
  assert.deepEqual(promptConfig.choices.map(({ value }) => value), ["rules", "ui", "bot"]);
  assert.equal(promptConfig.default, "rules");
});

test("defaults to rules when the terminal is non-interactive", async () => {
  assert.equal(await chooseTemplateKind({}, { interactive: false }), "rules");
  assert.equal(await chooseTemplateKind({ kind: "ui" }, { interactive: false }), "ui");
});

test("refuses to overwrite a non-empty directory", () => {
  const cwd = temporaryDirectory();
  const target = join(cwd, "occupied");
  mkdirSync(target);
  writeFileSync(join(target, "keep.txt"), "keep");

  assert.throws(() => createProject("occupied", { cwd }), /is not empty/);
  assert.equal(readFileSync(join(target, "keep.txt"), "utf8"), "keep");
});

test("rejects an unknown or conflicting template kind", () => {
  const cwd = temporaryDirectory();
  assert.throws(() => createProject("unknown", { cwd, kind: "other" }), /unknown template kind/);
  assert.throws(() => createProject("conflict", { cwd, kind: "ui", bot: true }), /choose one template kind/);
  assert.throws(() => createProject("conflict", { cwd, kind: "rules", ui: true }), /choose one template kind/);
});
