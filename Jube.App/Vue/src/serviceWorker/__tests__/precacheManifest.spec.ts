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

import { describe, expect, it } from 'vitest'

import { isCacheable, selectPrecache, shellMatchesBuild, toUrlPath } from '../precacheManifest'

describe('toUrlPath', () => {
  it('roots a bundle file name', () => {
    expect(toUrlPath('assets/index-a.js')).toBe('/assets/index-a.js')
    expect(toUrlPath('/assets/index-a.js')).toBe('/assets/index-a.js')
  })
})

describe('selectPrecache', () => {
  const files = [
    'assets/index-AAAA1111.js',
    'assets/index-BBBB2222.css',
    'assets/maplibre-gl-worker-CCCC3333.js',
    'assets/ibm-plex-sans-latin-400-normal-DDDD4444.woff2',
    'assets/ibm-plex-sans-latin-ext-600-normal-DDDD4445.woff2',
    'assets/ibm-plex-sans-latin-400-normal-EEEE5555.woff',
    'assets/noto-nastaliq-urdu-arabic-400-normal-FFFF6666.woff2',
    'assets/bpmn-GGGG7777.woff2',
    'assets/bpmn-HHHH8888.svg',
    'vendor/query-builder/query-builder.standalone.min.js',
    'css/jube-charting.css',
    'favicon.ico',
    'images/photo.png',
    'index.html',
    'build-id.txt',
    'sw.js',
  ]

  const selected = selectPrecache(files)

  it('takes the entry bundle, stylesheet, worker script and vendor files', () => {
    expect(selected).toContain('/assets/index-AAAA1111.js')
    expect(selected).toContain('/assets/index-BBBB2222.css')
    expect(selected).toContain('/assets/maplibre-gl-worker-CCCC3333.js')
    expect(selected).toContain('/vendor/query-builder/query-builder.standalone.min.js')
    expect(selected).toContain('/css/jube-charting.css')
    expect(selected).toContain('/favicon.ico')
  })

  it('takes only the latin and diagram fonts eagerly and leaves other scripts to first use', () => {
    expect(selected).toContain('/assets/ibm-plex-sans-latin-400-normal-DDDD4444.woff2')
    expect(selected).toContain('/assets/ibm-plex-sans-latin-ext-600-normal-DDDD4445.woff2')
    expect(selected).toContain('/assets/bpmn-GGGG7777.woff2')
    expect(selected).not.toContain('/assets/ibm-plex-sans-latin-400-normal-EEEE5555.woff')
    expect(selected).not.toContain('/assets/noto-nastaliq-urdu-arabic-400-normal-FFFF6666.woff2')
    expect(selected).not.toContain('/assets/bpmn-HHHH8888.svg')
  })

  it('never takes the shell, the build id, the worker itself or unrelated images', () => {
    expect(selected).not.toContain('/index.html')
    expect(selected).not.toContain('/build-id.txt')
    expect(selected).not.toContain('/sw.js')
    expect(selected).not.toContain('/images/photo.png')
  })

  it('is sorted and free of duplicates', () => {
    const again = selectPrecache([...files, ...files])
    expect(again).toEqual(selected)
    expect(selected).toEqual([...selected].sort())
  })
})

describe('shellMatchesBuild', () => {
  const html = '<head><meta name="jube-build-id" content="1795210409885"/></head>'

  it('accepts the shell of the same build', () => {
    expect(shellMatchesBuild(html, '1795210409885')).toBe(true)
  })

  it('rejects a shell of another build or without the marker', () => {
    expect(shellMatchesBuild(html, '1795210409886')).toBe(false)
    expect(shellMatchesBuild('<head></head>', '1795210409885')).toBe(false)
  })
})

describe('isCacheable', () => {
  it('stores only a complete same origin response', () => {
    expect(isCacheable(200, null, 'basic')).toBe(true)
    expect(isCacheable(404, null, 'basic')).toBe(false)
    expect(isCacheable(206, null, 'basic')).toBe(false)
    expect(isCacheable(200, null, 'opaque')).toBe(false)
    expect(isCacheable(200, '*', 'basic')).toBe(false)
    expect(isCacheable(200, 'Accept-Encoding', 'basic')).toBe(true)
  })
})
