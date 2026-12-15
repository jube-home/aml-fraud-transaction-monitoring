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
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join, relative, sep } from 'node:path'
import { describe, expect, it } from 'vitest'

const root = join(__dirname, '..', '..', '..')
const source = join(root, 'src')
const e2e = join(root, 'e2e')

const skipped = new Set(['__tests__', 'generated', 'test-support'])

interface SourceFile {
  path: string
  text: string
}

function walk(directory: string, skip: Set<string>): string[] {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)

    if (statSync(path).isDirectory()) return skip.has(name) ? [] : walk(path, skip)

    return name.endsWith('.ts') || name.endsWith('.vue') ? [path] : []
  })
}

function read(base: string, prefix: string, skip: Set<string>): SourceFile[] {
  return walk(base, skip).map((path) => ({
    path: prefix + relative(base, path).split(sep).join('/'),
    text: readFileSync(path, 'utf8'),
  }))
}

const guardSpec = 'api/__tests__/typeModelGuard.spec.ts'

const production = read(source, '', skipped)

const everywhere = [
  ...read(source, '', new Set(['generated'])).filter((file) => file.path !== guardSpec),
  ...read(e2e, 'e2e/', new Set()),
]

function filesWith(needle: string, files: SourceFile[] = production): string[] {
  return files
    .filter((file) => file.text.includes(needle))
    .map((file) => file.path)
    .sort()
}

describe('the type model and wire schema calls', () => {
  it('finds the source it is guarding', () => {
    expect(production.length).toBeGreaterThan(300)
    expect(everywhere.length).toBeGreaterThan(production.length)
  })

  it('names the form model route only in the form model api module', () => {
    expect(filesWith('/api/FormModel')).toEqual(['formModel/api.ts'])
  })

  it('names the grid model route only in the grid model api module', () => {
    expect(filesWith('/api/GridModel')).toEqual(['gridModel/api.ts'])
  })

  it('names the wire schema route only in the wire module', () => {
    expect(filesWith('/api/WireSchema')).toEqual(['api/wire.ts'])
  })

  it('calls the form model list only from the form models composable', () => {
    expect(filesWith('formModelApi.models')).toEqual(['formModel/useFormModels.ts'])
  })

  it('calls the grid model only from the grid model composable', () => {
    expect(filesWith('gridModelApi.model(')).toEqual(['gridModel/useGridModel.ts'])
  })

  it('imports the type model cache policy only into the two composables', () => {
    const importers = production
      .filter((file) => /import[^;]*typeModelCache/.test(file.text))
      .map((file) => file.path)
      .sort()

    expect(importers).toEqual(['formModel/useFormModels.ts', 'gridModel/useGridModel.ts'])
  })

  it('writes the type model key family only in the query keys module', () => {
    expect(filesWith("'typeModel'")).toEqual(['api/queryKeys.ts'])
  })

  it.each([
    'WireSchema/Head',
    'WireSchema/Shapes',
    'loadWireHead',
    'ensureWireShape',
    'queryKeys.formModel(',
  ])('has no use of the removed %s anywhere in the source or the end to end specs', (removed) => {
    expect(filesWith(removed, everywhere)).toEqual([])
  })
})
