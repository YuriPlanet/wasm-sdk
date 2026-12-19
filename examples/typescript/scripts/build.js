import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { build, generate } from "@vera20k/sdk/bin/vera20k.js";
import { projects } from "./projects.js";

const root = fileURLToPath(new URL("../", import.meta.url));
const args = process.argv.slice(2);
const generateOnly = args[0] === "--generate";
if (generateOnly) args.shift();

const modules = projects(root);
const selected = new Set();
for (const name of args) {
  const target = resolve(root, name);
  const matches = modules.filter((dir) => dir === target || dirname(dir) === target);
  if (!matches.length) {
    console.error(`Unknown example: ${name}. Try npm run build -- minimal-rules`);
    process.exit(1);
  }
  for (const dir of matches) selected.add(dir);
}

for (const dir of args.length ? selected : modules) {
  if (generateOnly) generate(dir);
  else await build(dir);
}
