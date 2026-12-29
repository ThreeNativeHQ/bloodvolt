// The working title of the project stays out of everything except its folder and the rule in CLAUDE.md.
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'
import { basename } from 'node:path'

const git = (...args) => execFileSync('git', args, { encoding: 'utf8' })
const folder = basename(git('worktree', 'list', '--porcelain').split('\n')[0].replace('worktree ', ''))
// The words of the title, also joined in another way. "blood" alone is the language.
const words = folder.split(/[-_ ]/), title = new RegExp(words[0] + (words[0] === 'blood' ? '[-_ ]?' + words.slice(1).join('[-_ ]?') : ''), 'i')
const files = git('ls-files', '-co', '--exclude-standard').split('\n').filter(Boolean)
const found = files.filter(f => title.test(f))
let lines = ''
try { lines = git('grep', '-n', '-i', '-I', '--untracked', '-E', title.source) } catch (error) { if (error.status !== 1) throw error }
assert.deepEqual([...found, ...lines.split('\n').filter(Boolean)], [], 'the temporary name is in use')
console.log(`${files.length} files without the temporary name`)
