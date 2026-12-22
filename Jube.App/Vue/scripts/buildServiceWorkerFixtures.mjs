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

import {spawnSync} from 'node:child_process'
import {cpSync, mkdirSync, rmSync} from 'node:fs'
import {join} from 'node:path'
import process from 'node:process'

const root = join(process.cwd(), 'test-results', 'sw-builds')
rmSync(root, {recursive: true, force: true})

for (const name of ['a', 'b']) {
  const result = spawnSync('npx', ['vite', 'build', '--outDir', join(root, name), '--emptyOutDir'], {
    stdio: 'inherit',
    shell: process.platform === 'win32',
  })
  if (result.status !== 0) process.exit(result.status ?? 1)
  mkdirSync(join(root, name, 'css'), {recursive: true})
  cpSync(join(process.cwd(), '..', 'wwwroot', 'css', 'jube-charting.css'), join(root, name, 'css', 'jube-charting.css'))
  await new Promise((resolve) => setTimeout(resolve, 20))
}
