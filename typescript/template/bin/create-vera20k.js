#!/usr/bin/env node

import { cpSync, existsSync, mkdirSync, readFileSync, readdirSync, renameSync, realpathSync, statSync, writeFileSync } from "node:fs";
import { basename, dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import askName from "@inquirer/input";
import select from "@inquirer/select";
import { Command } from "commander";

const PACKAGE_ROOT = resolve(dirname(fileURLToPath(import.meta.url)), "..");
const TEMPLATE_ROOT = join(PACKAGE_ROOT, "templates");
const KINDS = new Set(["rules", "ui", "bot"]);
const DEFAULT_KIND = "rules";
const DEFAULT_PROJECT_NAME = "vera20k-project";

function selectedKind({ kind, ui, bot }) {
  const aliases = [ui && "ui", bot && "bot"].filter(Boolean);
  if (aliases.length > 1 || (aliases.length && kind !== undefined && kind !== aliases[0])) {
    throw new Error("choose one template kind: rules, ui or bot");
  }
  const value = aliases[0] ?? kind;
  if (value !== undefined && !KINDS.has(value)) {
    throw new Error(`unknown template kind ${JSON.stringify(value)}; choose rules, ui or bot`);
  }
  return value;
}

function directoryProblem(target) {
  try {
    if (!existsSync(target)) return;
    if (!statSync(target).isDirectory()) return `${target} is not a directory`;
    if (readdirSync(target).length) return `${target} is not empty`;
  } catch (error) {
    return error.message;
  }
}

export async function chooseProjectName(projectName, {
  cwd = process.cwd(),
  input = process.stdin,
  output = process.stdout,
  interactive = Boolean(input.isTTY && output.isTTY),
  prompt = askName,
} = {}) {
  if (projectName?.trim()) return projectName;
  if (!interactive) return DEFAULT_PROJECT_NAME;

  const answer = await prompt({
    message: "Project name:",
    default: DEFAULT_PROJECT_NAME,
    theme: { validationFailureMode: "clear" },
    validate(value) {
      if (!value.trim()) return "Enter a project name";
      if (/\p{Cc}/u.test(value)) return "Remove control characters from the project name";
      return directoryProblem(resolve(cwd, value.trim())) ?? true;
    },
  }, { input, output });
  return answer.trim();
}

export async function chooseTemplateKind(options = {}, {
  input = process.stdin,
  output = process.stdout,
  interactive = Boolean(input.isTTY && output.isTTY),
  prompt = select,
} = {}) {
  const kind = selectedKind(options);
  if (kind || !interactive) return kind ?? DEFAULT_KIND;

  const choice = await prompt({
    message: "Select a template",
    choices: [
      { name: "rules", value: "rules", description: "Simulation rules and map logic" },
      { name: "ui", value: "ui", description: "Client-side UI module" },
      { name: "bot", value: "bot", description: "Independent computer-seat bot" },
    ],
    default: DEFAULT_KIND,
  }, { input, output });
  if (!KINDS.has(choice)) throw new Error(`unknown template kind ${JSON.stringify(choice)}`);
  return choice;
}

function projectPackageName(projectPath) {
  const name = basename(projectPath)
    .toLowerCase()
    .replace(/[^a-z0-9-]/g, "-")
    .replace(/-+/g, "-")
    .replace(/^-+|-+$/g, "")
    .slice(0, 214);
  return name || "vera20k-module";
}

export function createProject(projectName, options = {}) {
  const kind = selectedKind(options) ?? DEFAULT_KIND;
  const { cwd = process.cwd() } = options;
  const target = resolve(cwd, projectName);
  const problem = directoryProblem(target);
  if (problem) throw new Error(problem);

  mkdirSync(target, { recursive: true });
  cpSync(join(TEMPLATE_ROOT, kind), target, { recursive: true });
  renameSync(join(target, "gitignore"), join(target, ".gitignore"));

  const packagePath = join(target, "package.json");
  const projectPackage = JSON.parse(readFileSync(packagePath, "utf8"));
  projectPackage.name = projectPackageName(target);

  // When run from this repository, point the generated project at the checked-out SDK.
  // A registry-installed generator keeps the published semver from the template.
  const siblingSdkRoot = resolve(PACKAGE_ROOT, "..", "sdk");
  const siblingSdkManifest = join(siblingSdkRoot, "package.json");
  if (existsSync(siblingSdkManifest)) {
    const siblingSdk = JSON.parse(readFileSync(siblingSdkManifest, "utf8"));
    if (siblingSdk.name === "@vera20k/sdk") {
      projectPackage.devDependencies["@vera20k/sdk"] = `file:${siblingSdkRoot}`;
    }
  }
  writeFileSync(packagePath, `${JSON.stringify(projectPackage, null, 2)}\n`);

  return target;
}

const program = new Command();
program
  .name("create-vera20k")
  .description("Create a VERA20K TypeScript module project")
  .argument("[project-name]", `project directory (prompted if omitted, default: ${DEFAULT_PROJECT_NAME})`)
  .option("--kind <kind>", "template kind: rules, ui or bot")
  .option("--ui", "alias for --kind ui")
  .option("--bot", "alias for --kind bot")
  .showHelpAfterError()
  .action(async (projectName, options) => {
    try {
      const explicitKind = selectedKind(options);
      const name = await chooseProjectName(projectName);
      const kind = explicitKind ?? await chooseTemplateKind();
      const target = createProject(name, { kind });
      const cd = target === process.cwd() ? "" : `  cd "${name}"\n`;
      console.log(`created ${target}\nNext, run:\n${cd}  npm install\n  npm run build`);
    } catch (error) {
      if (error.name === "ExitPromptError") {
        console.error("Operation cancelled.");
        // A pending Windows console read can otherwise wait for another Enter.
        process.exit(130);
      }
      console.error(`create-vera20k: ${error.message}`);
      process.exitCode = 1;
    }
  });

if (process.argv[1] && realpathSync(process.argv[1]) === fileURLToPath(import.meta.url)) {
  await program.parseAsync();
}
