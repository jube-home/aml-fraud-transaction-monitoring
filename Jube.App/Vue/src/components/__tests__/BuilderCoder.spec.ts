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
import { afterEach, describe, expect, it, vi } from 'vitest'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'

vi.mock('../RuleBuilderIsland.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-island', ['ready', 'change']),
)
vi.mock('../RuleCoder.vue', async () =>
  (await import('./editorFieldStubs')).editorStub('stub-coder', ['update:modelValue']),
)

import BuilderCoder from '../BuilderCoder.vue'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

async function open(ruleType: number, ruleTextCoder: string): Promise<Harness> {
  api = stubApi([['POST', /./, () => ({ status: 200, body: { errorSpans: [] } })]])
  harness = await mountWith(BuilderCoder, {
    parseType: 5,
    entityAnalysisModelId: 1,
    initialValue: { ruleType, ruleTextCoder },
  })

  return harness
}

afterEach(() => {
  harness?.unmount()
  api?.restore()
})

describe('BuilderCoder', () => {
  it('shows the builder while the builder is in control', async () => {
    const opened = await open(1, '')

    expect(opened.byTestId('builder-pane')?.style.display).toBe('')
    expect(opened.byTestId('builder-locked')).toBeNull()
  })

  it('hides the builder, and offers the reset, when a coder rule has taken over', async () => {
    const opened = await open(2, 'Return True')

    expect(opened.byTestId('builder-pane')?.style.display).toBe('none')
    expect(opened.byTestId('builder-reset')).not.toBeNull()
  })

  it('is read only for a builder rule, with the generated script collapsed and no controls', async () => {
    api = stubApi([['GET', /./, () => ({ status: 200, body: [] })]])
    harness = await mountWith(BuilderCoder, {
      parseType: 5,
      entityAnalysisModelId: 1,
      readonly: true,
      initialValue: { ruleType: 1, ruleTextBuilder: 'Return True', ruleTextCoder: 'Return True' },
    })
    await harness.settle()

    expect(harness.byTestId('builder-section')).not.toBeNull()
    expect(harness.byTestId('generated-script')?.hasAttribute('open')).toBe(false)
    expect(harness.byTestId('coder-beautify')).toBeNull()
    expect(harness.byTestId('builder-locked')).toBeNull()
  })

  it('shows only the coder for a coder rule when read only', async () => {
    api = stubApi([['GET', /./, () => ({ status: 200, body: [] })]])
    harness = await mountWith(BuilderCoder, {
      parseType: 5,
      entityAnalysisModelId: 1,
      readonly: true,
      initialValue: { ruleType: 2, ruleTextCoder: 'Return True' },
    })
    await harness.settle()

    expect(harness.byTestId('builder-section')).toBeNull()
    expect(harness.byTestId('generated-script')).toBeNull()
    expect(harness.byTestId('stub-coder')).not.toBeNull()
  })

  it('keeps the coder readable when frozen: read only and not inert, with the builder and beautify out of reach', async () => {
    api = stubApi([['POST', /./, () => ({ status: 200, body: { errorSpans: [] } })]])
    harness = await mountWith(BuilderCoder, {
      parseType: 5,
      entityAnalysisModelId: 1,
      frozen: true,
      initialValue: { ruleType: 1, ruleTextCoder: '' },
    })
    await harness.settle()

    const coder = harness.byTestId('stub-coder')!

    expect(coder.getAttribute('data-readonly')).toBe('true')
    expect(coder.closest('[inert]')).toBeNull()
    expect(harness.byTestId('builder-section')?.hasAttribute('inert')).toBe(true)
    expect((harness.byTestId('coder-beautify') as HTMLButtonElement).disabled).toBe(true)
    expect(harness.byTestId('builder-coder')?.hasAttribute('inert')).toBe(false)
  })

  it('leaves the coder editable and the builder in reach when it is not frozen', async () => {
    const opened = await open(1, '')

    expect(opened.byTestId('stub-coder')?.getAttribute('data-readonly')).toBe('false')
    expect(opened.byTestId('builder-section')?.hasAttribute('inert')).toBe(false)
    expect((opened.byTestId('coder-beautify') as HTMLButtonElement).disabled).toBe(false)
  })
})
