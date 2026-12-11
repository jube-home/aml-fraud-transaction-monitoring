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

import { fileURLToPath } from 'node:url'
import { mergeConfig, defineConfig, configDefaults } from 'vitest/config'
import viteConfig from './vite.config.ts'

export default mergeConfig(
  viteConfig,
  defineConfig({
    resolve: {
      alias: [
        {
          find: /^@vue\/(runtime-core|runtime-dom|runtime-vapor|reactivity|shared)$/,
          replacement: fileURLToPath(
            new URL('./node_modules/@vue/$1/dist/$1.esm-bundler.js', import.meta.url),
          ),
        },
        {
          find: /^vue$/,
          replacement: fileURLToPath(
            new URL('./node_modules/vue/dist/vue.runtime.esm-bundler.js', import.meta.url),
          ),
        },
      ],
    },
    test: {
      environment: 'jsdom',
      setupFiles: ['./src/test-support/wireSchema.ts', './src/test-support/adoptedStyleSheets.ts'],
      exclude: [...configDefaults.exclude, 'e2e/**', 'e2e-sw/**', 'e2e-stack/**', 'docs-shots/**'],
      root: fileURLToPath(new URL('./', import.meta.url)),
      server: { deps: { inline: true } },
      testTimeout: 60_000,
      hookTimeout: 60_000,
    },
  }),
)
