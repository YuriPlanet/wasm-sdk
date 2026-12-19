// Types of build-core.js, for TypeScript callers of `compile` (a browser build).

/** A module's kind: a simulation module (rules.wasm), client module (ui.wasm) or independent bot (bot.wasm). */
export type ModuleKind = "rules" | "ui" | "bot";

/** One `vars` entry of vera.json. */
export interface VarDeclaration {
  name: string;
  scope?: "global" | "house" | "object" | string;
  visibility?: "private" | "allies" | "insight" | "in-sight" | "public" | string;
  initial?: number | bigint;
  default?: number | bigint;
}

/** vera.json with its defaults filled in. */
export interface VeraConfig {
  kind: ModuleKind;
  entry: string;
  out: string;
  vars: VarDeclaration[];
  notify: string[];
  runtime: "incremental" | "minimal" | "stub";
}

/**
 * A compiler message and its place in a file: line and column from 1 where it starts, endLine and
 * endColumn where it ends (exclusive); all 0 when the message names no place.
 */
export interface BuildMessage { file: string; line: number; column: number; endLine: number; endColumn: number; message: string }

/** The SDK's own files by path inside the package ("index.ts", "assembly/core.ts"), or a reader of them. */
export type SdkFiles = Record<string, string> | ((path: string) => string | null | undefined | Promise<string | null | undefined>);

export interface CompileOptions {
  /** The module's sources and what they import, by path from one root ('/' between folders), as text. */
  files: Record<string, string>;
  /** The module's folder among `files` (holding its vera.json); "." by default. */
  dir?: string;
  sdk: SdkFiles;
  /** As `vera20k build --debug`. */
  debug?: boolean;
}

/** The generated files to keep beside the sources: path (as in `files`) to text, null for one to delete. */
export type GeneratedFiles = Record<string, string | null>;

export type CompileResult =
  | { ok: true; wasm: Uint8Array; config: VeraConfig; actions: string[]; generated: GeneratedFiles; warnings: BuildMessage[] }
  | { ok: false; errors: BuildMessage[]; generated: GeneratedFiles; warnings: BuildMessage[] };

/** The compiler as `assemblyscript/asc` exports it (its `main` and `libraryFiles` are used). */
export interface Compiler {
  main(argv: string[], options?: Record<string, unknown>): Promise<{ error: Error | null }>;
  libraryFiles?: Record<string, string>;
}

/** Builds module `dir` of `files` in memory, as `vera20k build` would (build-core.js). One build at a time. */
export function compile(asc: Compiler, options: CompileOptions): Promise<CompileResult>;

export const WORLDS: Record<ModuleKind, { exports: string; start: string; out: string; abort: string; imports: string }>;
export const RUNTIMES: string[];
export const GENERATED_HEADER: string;
export const DELIVERY_OFFSET: number;
export const DELIVERY_BYTES: number;
export const MEMORY_BASE: number;

/** vera.json's contents with every default filled in; throws (`error.vera`) on a kind or runtime it does not know. */
export function configOf(raw: unknown): VeraConfig;
/** The declarations' names and scopes; throws (`error.vera`) on a bad one. */
export function checkConfig(config: VeraConfig): void;
/** The generated files beside the entry: `undefined` for one that should not be there. */
export function generatedSources(config: VeraConfig): { folder: string; files: Record<string, string | undefined> };
/** What becomes of a generated file: keep it, write the new text, or remove it; throws for a hand-written one that would be replaced. */
export function generatedUpdate(previous: string | null | undefined, text: string | undefined, path: string): "keep" | "write" | "remove";
export function compilerFlags(config: VeraConfig, debug?: boolean): string[];
export function sections(config: VeraConfig, found: { actions: string[] }, kind: ModuleKind): Uint8Array[];
export function concat(parts: Uint8Array[]): Uint8Array;
export function fail(message: string): never;
export function compileWith(asc: Compiler, options: {
  config: VeraConfig; entry: string; exportsFile: string; exportsPath?: string; out: string; path: string; debug?: boolean;
  io?: Record<string, unknown>;
}): Promise<{ wasm: Uint8Array; actions: string[] }>;
