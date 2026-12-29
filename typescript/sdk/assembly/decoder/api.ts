import * as sys from "../sys";

type Open = (header: Uint8Array) => i32;
type Block = (handle: i32, index: i64, input: Uint8Array, output: Uint8Array) => i32;
type Close = (handle: i32) => void;

let onOpen: Open | null = null;
let onBlock: Block | null = null;
let onClose: Close | null = null;
let storage = new ArrayBuffer(1);

export namespace Decoder {
  /** Register once at top level. The views are valid only during their callback. */
  export function register(open: Open, block: Block, close: Close): void {
    onOpen = open;
    onBlock = block;
    onClose = close;
  }
  /** Copy as much as fits and return the full session length. */
  export function sessionBlob(out: Uint8Array): i32 {
    return sys.session_blob(out.dataStart, out.length);
  }
  export function log(line: string): bool {
    const bytes = String.UTF8.encode(line);
    if (bytes.byteLength > 4096) return false;
    sys.decoder_log(changetype<usize>(bytes), bytes.byteLength);
    return true;
  }
}

export function buffer(length: i32): usize {
  if (<u32>length > 64 * 1024 * 1024) return 0;
  if (storage.byteLength < length) storage = new ArrayBuffer(length);
  return changetype<usize>(storage);
}

export function open(ptr: usize, length: i32): i32 {
  if (!onOpen || ptr != changetype<usize>(storage) || <u32>length > <u32>storage.byteLength) return -1;
  return onOpen!(Uint8Array.wrap(storage, 0, length));
}

export function decrypt_block(handle: i32, index: i64, input: usize, length: i32, output: usize): i32 {
  if (!onBlock || input != changetype<usize>(storage) || <u32>length > <u32>storage.byteLength / 2 ||
      output != input + <usize>length) return -1;
  const written = onBlock!(handle, index, Uint8Array.wrap(storage, 0, length), Uint8Array.wrap(storage, length, length));
  return written > length ? -1 : written;
}

export function close(handle: i32): void {
  if (onClose) onClose!(handle);
}
