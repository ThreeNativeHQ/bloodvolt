// The engine is BloodVolt. Its first working title is in no file and no file name.
import assert from 'node:assert/strict'
import { execFileSync } from 'node:child_process'

const git = (...args) => execFileSync('git', args, { encoding: 'utf8' })
// In two parts, so that this file does not find itself.
const old = 'menstru' + 'al'
const files = git('ls-files', '-co', '--exclude-standard').split('\n').filter(Boolean)
const found = files.filter(f => f.toLowerCase().includes(old))
let lines = ''
try { lines = git('grep', '-n', '-i', '-I', '--untracked', old) } catch (error) { if (error.status !== 1) throw error }
assert.deepEqual([...found, ...lines.split('\n').filter(Boolean)], [], 'the old working title is in use')
// One spelling in text: BloodVolt. Addresses, packages and folders are in lower case.
let wrong = ''
try { wrong = git('grep', '-n', '-I', '--untracked', '-E', 'Blood[- ]Volt|Bloodvolt|bloodVolt|BLOODVOLT', '--', ':!test/naming.mjs') } catch (error) { if (error.status !== 1) throw error }
assert.equal(wrong, '', 'the name is BloodVolt in text, and bloodvolt in an address')
console.log(`${files.length} files, no old working title`)
