#!/usr/bin/env node
// Copy the web repo's handoff/ package into Assets/SurfRun/Handoff and verify it.
//
//   node tools/sync-handoff.mjs [SRC]          copy SRC (default ../surf.run.web/handoff), then verify
//   node tools/sync-handoff.mjs --check [DIR]  verify DIR (default Assets/SurfRun/Handoff) without copying
//   --dest DIR                                 copy into / check DIR instead of Assets/SurfRun/Handoff
//
// Verification: every file listed in MANIFEST.json must exist and its hash (first 16 hex
// chars of SHA-256 over the file bytes, as tools/handoff-gen.ts writes it) must match.
// Files that are not in the manifest (other than MANIFEST.json and Unity .meta files) are
// an error too: the folder is a verbatim copy and is never edited by hand.
// Exit code 0 = OK, 1 = verification failed, 2 = usage / IO error. No dependencies.
import { createHash } from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const defaultDest = path.join(repoRoot, 'Assets', 'SurfRun', 'Handoff');
const defaultSrc = path.resolve(repoRoot, '..', 'surf.run.web', 'handoff');

function usage(msg) {
  if (msg) console.error(`sync-handoff: ${msg}`);
  console.error('usage: node tools/sync-handoff.mjs [--check] [--dest DIR] [SRC|DIR]');
  process.exit(2);
}

let check = false;
let dest = null;
const positional = [];
const argv = process.argv.slice(2);
for (let i = 0; i < argv.length; i++) {
  const a = argv[i];
  if (a === '--check') check = true;
  else if (a === '--dest') { dest = argv[++i]; if (!dest) usage('--dest needs a directory'); }
  else if (a === '-h' || a === '--help') usage();
  else if (a.startsWith('-')) usage(`unknown option ${a}`);
  else positional.push(a);
}
if (positional.length > 1) usage('too many arguments');

const sha16 = (file) => createHash('sha256').update(fs.readFileSync(file)).digest('hex').slice(0, 16);
const toPosix = (p) => p.split(path.sep).join('/');

// All files under dir as posix relative paths.
function listFiles(dir) {
  const out = [];
  const walk = (d) => {
    for (const e of fs.readdirSync(d, { withFileTypes: true })) {
      const p = path.join(d, e.name);
      if (e.isDirectory()) walk(p);
      else if (e.isFile()) out.push(toPosix(path.relative(dir, p)));
    }
  };
  walk(dir);
  return out.sort();
}

function readManifest(dir) {
  const mf = path.join(dir, 'MANIFEST.json');
  if (!fs.existsSync(mf)) return { error: `${mf}: MANIFEST.json missing` };
  try {
    const m = JSON.parse(fs.readFileSync(mf, 'utf8'));
    if (!m || typeof m.files !== 'object') return { error: `${mf}: no "files" object` };
    return { manifest: m };
  } catch (e) {
    return { error: `${mf}: ${e.message}` };
  }
}

// Returns a list of problems (empty = OK).
function verify(dir, label) {
  if (!fs.existsSync(dir) || !fs.statSync(dir).isDirectory()) return [`${label}: ${dir} is not a directory`];
  const { manifest, error } = readManifest(dir);
  if (error) return [error];
  const problems = [];
  const listed = new Set(Object.keys(manifest.files));
  for (const [rel, want] of Object.entries(manifest.files)) {
    const p = path.join(dir, rel);
    if (!fs.existsSync(p)) { problems.push(`missing   ${rel}`); continue; }
    const got = sha16(p);
    if (got !== want) problems.push(`mismatch  ${rel}  manifest ${want}  file ${got}`);
  }
  for (const rel of listFiles(dir)) {
    if (rel === 'MANIFEST.json' || rel.endsWith('.meta') || listed.has(rel)) continue;
    problems.push(`unlisted  ${rel}`);
  }
  const status = manifest.status ? ` (${manifest.status})` : '';
  if (problems.length === 0) console.log(`${label}: OK, ${listed.size} files match MANIFEST.json${status}`);
  return problems;
}

function fail(label, problems) {
  console.error(`${label}: FAILED, ${problems.length} problem(s)`);
  for (const p of problems) console.error(`  ${p}`);
  process.exit(1);
}

if (check) {
  const dir = path.resolve(dest ?? positional[0] ?? defaultDest);
  const problems = verify(dir, `check ${dir}`);
  if (problems.length) fail(`check ${dir}`, problems);
  process.exit(0);
}

// Copy mode: verify the source first so a broken package never lands in the project.
const src = path.resolve(positional[0] ?? defaultSrc);
const out = path.resolve(dest ?? defaultDest);
if (src === out) usage('source and destination are the same folder');
const srcProblems = verify(src, `source ${src}`);
if (srcProblems.length) fail(`source ${src}`, srcProblems);

fs.mkdirSync(out, { recursive: true });
const srcFiles = listFiles(src).filter((f) => !f.endsWith('.meta'));
const srcSet = new Set(srcFiles);
let removed = 0;
// Remove stale files; keep Unity .meta files so asset GUIDs stay stable.
for (const rel of listFiles(out)) {
  if (rel.endsWith('.meta') || srcSet.has(rel)) continue;
  fs.rmSync(path.join(out, rel));
  removed++;
}
let copied = 0;
for (const rel of srcFiles) {
  const to = path.join(out, rel);
  fs.mkdirSync(path.dirname(to), { recursive: true });
  fs.copyFileSync(path.join(src, rel), to);
  copied++;
}
// Drop .meta files whose asset (file or folder) is gone, then empty folders.
const dropOrphanMeta = () => {
  for (const rel of listFiles(out)) {
    if (!rel.endsWith('.meta')) continue;
    if (!fs.existsSync(path.join(out, rel.slice(0, -'.meta'.length)))) { fs.rmSync(path.join(out, rel)); removed++; }
  }
};
dropOrphanMeta();
const pruneEmpty = (d) => {
  for (const e of fs.readdirSync(d, { withFileTypes: true })) {
    if (e.isDirectory()) {
      const p = path.join(d, e.name);
      pruneEmpty(p);
      if (fs.readdirSync(p).length === 0) fs.rmdirSync(p);
    }
  }
};
pruneEmpty(out);
dropOrphanMeta(); // .meta of folders pruned just above
console.log(`copied ${copied} file(s) from ${src} to ${out}, removed ${removed} stale file(s)`);

const outProblems = verify(out, `dest ${out}`);
if (outProblems.length) fail(`dest ${out}`, outProblems);
