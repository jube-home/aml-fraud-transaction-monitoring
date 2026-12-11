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

import { readFileSync } from 'node:fs'
import { join } from 'node:path'

import type { Plugin } from 'vite'

export const clientRouteManifestPath = join(
  import.meta.dirname,
  'src',
  'router',
  'clientRoutes.json',
)

const literalSegment = /^[^:()*?+{}\\]+$/
const parameterSegment = /^:[A-Za-z_][A-Za-z0-9_]*(?:\(.+\))?$/

export function invalidClientRoutes(paths: string[]): string[] {
  return paths.filter((path) => {
    if (!path.startsWith('/')) return true
    if (path === '/') return false

    return path
      .slice(1)
      .split('/')
      .some((segment) => !literalSegment.test(segment) && !parameterSegment.test(segment))
  })
}

export function clientRouteManifest(): Plugin {
  return {
    name: 'jube-client-route-manifest',
    apply: 'build',
    generateBundle() {
      const source = readFileSync(clientRouteManifestPath, 'utf8')
      const paths = JSON.parse(source) as unknown

      if (!Array.isArray(paths) || paths.some((path) => typeof path !== 'string')) {
        this.error(`${clientRouteManifestPath} must be a JSON array of route paths`)
      }

      const invalid = invalidClientRoutes(paths as string[])

      if (invalid.length > 0) {
        this.error(
          `the server cannot match these client routes, so it would answer them 404: ${invalid.join(', ')}`,
        )
      }

      this.emitFile({ type: 'asset', fileName: 'client-routes.json', source })
    },
  }
}
