import { existsSync, readdirSync } from "node:fs";
import { join } from "node:path";

// Some examples contain separate rules and ui modules alongside shared data.
export function projects(dir) {
  const result = [];
  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    if (!entry.isDirectory() || entry.name === "node_modules" || entry.name === "build") continue;
    const path = join(dir, entry.name);
    if (existsSync(join(path, "src"))) result.push(path);
    else result.push(...projects(path));
  }
  return result;
}
