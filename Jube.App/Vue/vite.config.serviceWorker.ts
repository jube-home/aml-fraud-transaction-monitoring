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

import { existsSync, readdirSync, statSync } from 'node:fs'
import { join, relative, sep } from 'node:path'
import { fileURLToPath } from 'node:url'

import { build, type Plugin, type ResolvedConfig } from 'vite'

import { selectPrecache } from './src/serviceWorker/precacheManifest.ts'

const chartingStylesheet = fileURLToPath(
  new URL('../wwwroot/css/jube-charting.css', import.meta.url),
)

function walk(directory: string): string[] {
  if (!existsSync(directory)) return []

  return readdirSync(directory).flatMap((name) => {
    const full = join(directory, name)
    return statSync(full).isDirectory() ? walk(full) : [full]
  })
}

export function jubeServiceWorker(buildId: string): Plugin {
  let resolved: ResolvedConfig
  const emitted = new Set<string>()

  return {
    name: 'jube-service-worker',
    apply: 'build',
    configResolved(config) {
      resolved = config
    },
    generateBundle(_, bundle) {
      for (const name of Object.keys(bundle)) emitted.add(name)
    },
    async closeBundle() {
      if (resolved.build.lib) return

      const outDir = resolved.build.outDir
      const publicFiles = walk(resolved.publicDir).map((file) =>
        relative(resolved.publicDir, file).split(sep).join('/'),
      )
      const stylesheet = existsSync(chartingStylesheet) ? ['css/jube-charting.css'] : []
      const precache = selectPrecache([...emitted, ...publicFiles, ...stylesheet])

      await build({
        configFile: false,
        logLevel: 'warn',
        publicDir: false,
        define: {
          __JUBE_BUILD_ID__: JSON.stringify(buildId),
          __JUBE_PRECACHE__: JSON.stringify(precache),
        },
        build: {
          outDir,
          emptyOutDir: false,
          copyPublicDir: false,
          minify: true,
          lib: {
            entry: fileURLToPath(new URL('./src/serviceWorker/sw.ts', import.meta.url)),
            formats: ['iife'],
            name: 'JubeServiceWorker',
            fileName: () => 'sw.js',
          },
        },
      })
    },
  }
}
