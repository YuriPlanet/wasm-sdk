// The collection for `"runtime": "minimal"` (vera.json): that runtime has no
// shadow stack and never collects by itself, so the frame exports
// (`on_frame`, `client_on_render`) call `afterFrame` as they end, when no
// reference is left on the stack, and every `COLLECT_EVERY` frames it
// collects. Only those: a decision or an event batch has a smaller budget
// than a whole collection may need. Between two collections the module's
// garbage only takes memory. With the other runtimes it does nothing.

/** Frames between two collections: about ten seconds of simulation. */
const COLLECT_EVERY: i32 = 150;
let frames: i32 = 0;

/** @internal The end of a frame export. */
export function afterFrame(): void {
  if (ASC_RUNTIME != 1) return; // Runtime.Minimal
  frames++;
  if (frames < COLLECT_EVERY) return;
  frames = 0;
  // @ts-ignore: an AssemblyScript runtime builtin (`std/assembly/rt/index.d.ts`),
  // outside the declarations `tsc` type-checks against.
  __collect();
}

/** The module's linear memory in bytes: what it holds (with `"stub"`, all it ever took). */
export function memoryBytes(): i64 {
  return <i64>memory.size() << 16;
}
