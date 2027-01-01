// The git side of a claim: what state a build starts from, and undoing a failed attempt. Nothing here
// knows about slice state — the caller passes `base` and `cleanTree` (recorded on the `claimed` event).

import { existsSync, readFileSync } from 'fs';
import { execFileSync } from 'child_process';
import { basename, dirname, join } from 'path';

// Folders outside the kit's own one that its builds also write to, from `lib/kit.json`
// ({ "extraPaths": ["../../tests/Web"] }), relative to the folder the kit is installed in.
function extraPaths(kitDir) {
  try {
    const paths = JSON.parse(readFileSync(join(kitDir, 'lib', 'kit.json'), 'utf-8')).extraPaths;
    return Array.isArray(paths) ? paths.filter((p) => typeof p === 'string' && p.trim()) : [];
  } catch {
    return [];
  }
}

// The kit dir (.build-kit: slices, event store), .eventmodelers (credentials) and progress.txt belong to
// the loop and the agent's bookkeeping, never to a slice's code — they are outside every check and every
// discard below. Excluded at every level, since a repo can hold more than one kit.
function treePathspec(kitDir, paths = ['.', ...extraPaths(kitDir)]) {
  const exclude = (pattern) => `:(top,exclude,glob)**/${pattern}`;
  return [...paths, exclude(`${basename(kitDir)}/**`), exclude('.eventmodelers/**'), exclude('progress.txt')];
}

// The repo may start in a parent folder of the one the kit is installed in, e.g. for a kit in `src/Web`.
export function isInGitRepo(projectDir) {
  for (let dir = projectDir; ; dir = dirname(dir)) {
    if (existsSync(join(dir, '.git'))) return true;
    if (dirname(dir) === dir) return false;
  }
}

function gitIn(projectDir, ...args) {
  return execFileSync('git', args, { cwd: projectDir, encoding: 'utf-8', stdio: ['ignore', 'pipe', 'pipe'] });
}

function currentBranch(projectDir) {
  try { return gitIn(projectDir, 'symbolic-ref', '-q', '--short', 'HEAD').trim(); } catch { return null; }
}

// true: clean, false: uncommitted changes, null: not a git repo / git unavailable.
export function isTreeClean(kitDir) {
  const projectDir = dirname(kitDir);
  if (!isInGitRepo(projectDir)) return null;
  try {
    return gitIn(projectDir, 'status', '--porcelain', '--', ...treePathspec(kitDir)).trim() === '';
  } catch {
    return null;
  }
}

// The git state a claim starts from: the checked-out branch (null when detached), its commit, and the
// local branches that exist. null when this is not a git repo / git is unavailable.
export function gitBase(kitDir) {
  const projectDir = dirname(kitDir);
  if (!isInGitRepo(projectDir)) return null;
  try {
    const branch = gitIn(projectDir, 'symbolic-ref', '-q', '--short', 'HEAD').trim();
    const head = gitIn(projectDir, 'rev-parse', 'HEAD').trim();
    const branches = gitIn(projectDir, 'for-each-ref', '--format=%(refname:short)', 'refs/heads').split('\n').filter(Boolean);
    return { branch, head, branches };
  } catch {
    return null; // e.g. detached HEAD or a repo without commits — nothing safe to restore later
  }
}

// A build that ended without recording an outcome did not finish, and the attempt is undone as if it
// never happened: uncommitted work is discarded, the branch the claim started on is checked out again
// and every `feature/*` branch created since is deleted — so the retry starts from the state the
// claim saw, not on top of a half-done build. Only when the tree was clean when the slice was claimed;
// otherwise the changes may be a person's own work, and the loop leaves them alone. Commits on the
// starting branch itself are never rewritten.
// Returns what was thrown away ({ changed, created, branch }) for the caller to record, or null when
// nothing was touched.
export function discardUnfinishedWork(kitDir, planned, cleanTree, base = null) {
  const projectDir = dirname(kitDir);
  if (cleanTree !== true) {
    if (cleanTree === false) console.warn(`[ralph] "${planned.title}" ended unfinished, but the working tree had uncommitted changes before the build — leaving them in place.`);
    return null;
  }
  try {
    const spec = treePathspec(kitDir);
    const changed = gitIn(projectDir, 'status', '--porcelain', '--', ...spec).trim();
    const branch = currentBranch(projectDir);
    const created = base?.branches
      ? gitIn(projectDir, 'for-each-ref', '--format=%(refname:short)', 'refs/heads/feature').split('\n')
          .filter((b) => b && !base.branches.includes(b))
      : [];
    const onOtherBranch = Boolean(base?.branch) && branch !== base.branch;
    if (!changed && !created.length && !onOtherBranch) return null;

    // Scoped to the build's own paths, so the kit dir, .eventmodelers and progress.txt keep any staging.
    gitIn(projectDir, 'reset', '-q', 'HEAD', '--', ...spec);
    // `checkout` fails on a path without tracked files, e.g. a tests folder the attempt created.
    const tracked = ['.', ...extraPaths(kitDir)].filter((p) => gitIn(projectDir, 'ls-files', '--', ...treePathspec(kitDir, [p])).trim());
    if (tracked.length) gitIn(projectDir, 'checkout', '--', ...treePathspec(kitDir, tracked));
    gitIn(projectDir, 'clean', '-fdq', '--', ...spec);
    if (onOtherBranch) gitIn(projectDir, 'checkout', '-q', base.branch);
    for (const b of created) gitIn(projectDir, 'branch', '-D', b);
    console.log(`[ralph] Discarded the unfinished attempt at "${planned.title}"${created.length ? ` (deleted ${created.join(', ')})` : ''}:\n${changed}`);
    return { changed, created, branch };
  } catch (err) {
    console.error(`[ralph] Could not discard the unfinished work of "${planned.title}":`, err.message);
    return null;
  }
}
