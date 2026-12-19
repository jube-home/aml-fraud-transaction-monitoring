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

const precachedExtensions = ['.js', '.css']
const eagerFont = /\/assets\/(bpmn-|[a-z-]+-latin(-ext)?-\d+-normal-)[^/]*\.woff2$/
const precachedRoots = ['/assets/', '/vendor/', '/css/']
const extraFiles = [
  '/boot-retry.js',
  '/favicon.ico',
  '/favicon-32.png',
  '/apple-touch-icon.png',
  '/jube-wordmark.png',
]

export const shellPath = '/'

export function toUrlPath(file: string): string {
  return '/' + file.replace(/^\/+/, '')
}

export function selectPrecache(files: readonly string[]): string[] {
  const selected = new Set<string>()

  for (const file of files) {
    const path = toUrlPath(file)
    const inRoot = precachedRoots.some((root) => path.startsWith(root))
    const extensionOk =
      precachedExtensions.some((extension) => path.endsWith(extension)) || eagerFont.test(path)

    if ((inRoot && extensionOk) || extraFiles.includes(path)) selected.add(path)
  }

  return [...selected].sort()
}

export function shellMatchesBuild(html: string, buildId: string): boolean {
  const match = /<meta name="jube-build-id" content="([^"]+)"/.exec(html)
  return match !== null && match[1] === buildId
}

export function isCacheable(status: number, vary: string | null, type: string): boolean {
  return status === 200 && type !== 'opaque' && (vary ?? '').trim() !== '*'
}
