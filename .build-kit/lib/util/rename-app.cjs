'use strict';

// Renames the starter app: Helpdesk -> <Name>, helpdesk -> <name>, in file contents and in file and folder names.
// Run it once, before the first slice is built:  node .build-kit/lib/util/rename-app.cjs <Name>

const fs = require('fs');
const path = require('path');

const OLD_NAME = 'Helpdesk';
const ROOTS = [
  'src',
  'tests',
  'Helpdesk.slnx',
  'Directory.Packages.props',
  'README.md',
  '.build-kit/CLAUDE.md',
  '.build-kit/lib/prompt.md',
  '.build-kit/lib/backend-prompt.md',
  '.claude/skills/build-state-change',
  '.claude/skills/build-state-view',
  '.claude/skills/build-automation',
  '.claude/skills/ui-contract',
];
const SKIPPED_FOLDERS = new Set(['bin', 'obj', 'node_modules', '.vs', '.git']);

function fail(message) {
  console.error(message);
  process.exit(1);
}

const newName = process.argv[2] || '';
if (!/^[A-Z][A-Za-z0-9]*$/.test(newName)) {
  fail('Usage: node .build-kit/lib/util/rename-app.cjs <Name>\nThe name must be one PascalCase word, such as Webshop.');
}

const repoRoot = path.resolve(__dirname, '..', '..', '..');
if (!fs.existsSync(path.join(repoRoot, `${OLD_NAME}.slnx`))) {
  fail(`${OLD_NAME}.slnx was not found, so the app was already renamed.`);
}

const rename = text => text.replaceAll(OLD_NAME, newName).replaceAll(OLD_NAME.toLowerCase(), newName.toLowerCase());

let changedFiles = 0;
let renamedPaths = 0;

function visit(fullPath) {
  const stats = fs.statSync(fullPath);
  if (stats.isDirectory()) {
    if (SKIPPED_FOLDERS.has(path.basename(fullPath))) return;
    for (const entry of fs.readdirSync(fullPath)) visit(path.join(fullPath, entry));
  } else {
    // latin1 keeps every byte as it is, whatever the file's encoding.
    const before = fs.readFileSync(fullPath, 'latin1');
    const after = rename(before);
    if (after !== before) {
      fs.writeFileSync(fullPath, after, 'latin1');
      changedFiles++;
    }
  }

  const target = path.join(path.dirname(fullPath), rename(path.basename(fullPath)));
  if (target !== fullPath) {
    fs.renameSync(fullPath, target);
    renamedPaths++;
  }
}

for (const root of ROOTS) {
  const fullPath = path.join(repoRoot, root);
  if (fs.existsSync(fullPath)) visit(fullPath);
}

console.log(`Renamed ${OLD_NAME} to ${newName}: ${changedFiles} files changed, ${renamedPaths} files and folders renamed.`);
console.log(`Next: dotnet build ${newName}.slnx`);
