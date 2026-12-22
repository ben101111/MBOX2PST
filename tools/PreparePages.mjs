// Package only the static page and its local dependencies. No browser scripts.
import { readFileSync, writeFileSync, copyFileSync, mkdirSync, existsSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'
import assert from 'node:assert/strict'

const root = dirname(dirname(fileURLToPath(import.meta.url)))
const source = join(root, 'website')
const target = join(root, '.work', 'pages')
let page = readFileSync(join(source, 'index.html'), 'utf8')
const style = readFileSync(join(source, 'assets', 'site.css'), 'utf8')
const legal = process.env.SITE_LEGAL_URL?.trim()
const marker = '<!-- legal-link -->'
assert(page.includes(marker))
if (legal) {
  const url = new URL(legal)
  assert(url.protocol === 'https:' && !url.username && !url.password, 'Use a public HTTPS notice URL')
  const href = url.href.replaceAll('&', '&amp;').replaceAll('"', '&quot;')
  page = page.replace(marker, () => '<a href="' + href + '">Legal notice &amp; privacy</a>')
} else {
  page = page.replace(marker, '')
}
assert(page.includes('<html lang="en">'))
assert(!/<(script|iframe|form|object|embed)\b/i.test(page))
assert(!/@import/i.test(style))
const assets = new Set()
function include(file) {
  assert(/^assets\/[a-zA-Z0-9_-]+\.(svg|png|ttf|css|txt)$/.test(file), 'Unexpected asset path')
  assert(existsSync(join(source, file)), 'Missing asset ' + file)
  assets.add(file)
}
for (const [, ref] of page.matchAll(/(?:src|href)="([^"]+)"/g)) {
  if (ref.startsWith('#')) assert(page.includes('id="' + ref.slice(1) + '"'), 'Broken anchor ' + ref)
  else if (ref !== 'index.html' && !ref.startsWith('https://')) include(ref)
}
for (const [, ref] of style.matchAll(/url\("([^"]+)"\)/g)) include('assets/' + ref)
assert(!/<(?:img|link)\b[^>]+(?:src|href)="https?:/i.test(page))
assert(assets.has('assets/OFL.txt'))
assert.equal((page.match(/class="button /g) || []).length, 2)
for (const ext of ['.msi', '-portable.zip', 'SHA256SUMS.txt']) {
  assert(page.includes(ext + '"'), 'Missing download ' + ext)
}
mkdirSync(join(target,'assets'), {recursive:true})
for (const asset of assets) copyFileSync(join(source, asset),join(target, asset))
writeFileSync(join(target,'index.html'), page)
console.log('Prepared the English page and ' + assets.size + ' assets. External notice link ' + (legal ? 'enabled.' : 'omitted.'))
