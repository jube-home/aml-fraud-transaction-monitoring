/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import {createServer} from 'node:http'
import {existsSync, readFileSync, statSync} from 'node:fs'
import {extname, join, normalize} from 'node:path'
import process from 'node:process'
import {brotliCompressSync, gzipSync} from 'node:zlib'

const [first, second, portText] = process.argv.slice(2)
const roots = [first, second]
const port = Number(portText)
let active = 0
let log = []
const compressed = new Map()

const types = {
  '.js': 'text/javascript',
  '.css': 'text/css',
  '.html': 'text/html; charset=utf-8',
  '.woff2': 'font/woff2',
  '.woff': 'font/woff',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
  '.ico': 'image/x-icon',
  '.txt': 'text/plain',
}

function buildId() {
  return readFileSync(join(roots[active], 'build-id.txt'), 'utf8').trim()
}

function json(response, status, body) {
  response.writeHead(status, {'Content-Type': 'application/json', 'Cache-Control': 'no-store'})
  response.end(JSON.stringify(body))
}

createServer((request, response) => {
  const url = new URL(request.url, 'http://localhost')
  const path = url.pathname

  if (path === '/__state') return json(response, 200, {buildId: buildId(), log})
  if (path === '/__reset') {
    log = []
    return json(response, 200, {})
  }
  if (path === '/__swap') {
    active = Number(url.searchParams.get('to'))
    return json(response, 200, {buildId: buildId()})
  }

  log.push({method: request.method, path})

  if (path.startsWith('/api/')) return json(response, 401, {title: 'Unauthorized'})

  const file = normalize(join(roots[active], path))
  const isFile = file.startsWith(roots[active]) && existsSync(file) && statSync(file).isFile()

  if (!isFile && extname(path) === '') {
    response.writeHead(200, {
      'Content-Type': types['.html'],
      'Cache-Control': 'no-cache',
      'Set-Cookie': `jube-build=${buildId()}; Path=/; HttpOnly; SameSite=Lax`,
    })
    response.end(readFileSync(join(roots[active], 'index.html')))
    return
  }

  if (!isFile) {
    response.writeHead(404)
    response.end()
    return
  }

  const headers = {
    'Content-Type': types[extname(file)] ?? 'application/octet-stream',
    'Cache-Control': path.startsWith('/assets/') ? 'public, max-age=31536000, immutable' : 'no-cache',
    Vary: 'Accept-Encoding',
  }
  let body = readFileSync(file)
  const accepts = String(request.headers['accept-encoding'] ?? '')
  const compressible = ['.js', '.css', '.svg', '.html', '.txt'].includes(extname(file))

  if (compressible && /\bbr\b/.test(accepts)) {
    const key = file + ':br'
    if (!compressed.has(key)) compressed.set(key, brotliCompressSync(body))
    body = compressed.get(key)
    headers['Content-Encoding'] = 'br'
  } else if (compressible && /\bgzip\b/.test(accepts)) {
    headers['Content-Encoding'] = 'gzip'
    body = gzipSync(body)
  }

  headers['Content-Length'] = body.length
  response.writeHead(200, headers)
  response.end(body)
}).listen(port, '127.0.0.1')
