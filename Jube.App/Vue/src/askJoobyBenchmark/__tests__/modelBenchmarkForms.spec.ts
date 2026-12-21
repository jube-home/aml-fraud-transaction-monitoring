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

import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import {
  installDialogStubs,
  mountWith,
  stubApi,
  type Harness,
} from '../../cases/checklist/__tests__/support'
import BenchmarkStartForm from '../BenchmarkStartForm.vue'
import LoadResultsTable from '../LoadResultsTable.vue'
import ModelProfileKeyCard from '../ModelProfileKeyCard.vue'

const guid = '0a000000-0000-4000-8000-000000000001'

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

beforeEach(() => installDialogStubs())

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
})

async function click(id: string): Promise<void> {
  ;(harness!.byTestId(id) as HTMLElement).click()
  await harness!.settle()
}

describe('BenchmarkStartForm', () => {
  it('asks for consent first and posts nothing until it is given', async () => {
    api = stubApi([
      ['POST', /AskJoobyBenchmarkInstance$/, () => ({ status: 200, body: { guid: 'run' } })],
    ])
    harness = await mountWith(BenchmarkStartForm, { profileGuid: guid, runKind: 2 }, ['started'])

    await click('benchmark-start')

    expect(api.calls.filter((c) => c.method === 'POST')).toHaveLength(0)
    expect((harness.byTestId('benchmark-egress-confirm') as HTMLButtonElement).disabled).toBe(true)

    await click('benchmark-egress-consent')
    expect((harness.byTestId('benchmark-egress-confirm') as HTMLButtonElement).disabled).toBe(false)

    await click('benchmark-egress-confirm')

    const post = api.calls.find((c) => c.method === 'POST')

    expect(post?.body).toMatchObject({ profileGuid: guid, kindId: 2, confirmExternalEgress: true })
  })

  it('does not post when the confirmation is cancelled', async () => {
    api = stubApi([])
    harness = await mountWith(BenchmarkStartForm, { profileGuid: guid, runKind: 1 }, ['started'])

    await click('benchmark-start')
    await click('benchmark-egress-cancel')

    expect(api.calls.filter((c) => c.method === 'POST')).toHaveLength(0)
  })
})

describe('BenchmarkStartForm load sweep', () => {
  it('posts the requests in flight and the prompt size', async () => {
    api = stubApi([
      ['POST', /AskJoobyBenchmarkInstance$/, () => ({ status: 200, body: { guid: 'run' } })],
    ])
    harness = await mountWith(BenchmarkStartForm, { profileGuid: guid, runKind: 3 }, ['started'])

    await click('benchmark-start')
    await click('benchmark-egress-consent')
    await click('benchmark-egress-confirm')

    expect(api.calls.find((c) => c.method === 'POST')?.body).toMatchObject({
      kindId: 3,
      loadMaxConcurrency: 16,
      loadPromptTokens: 20000,
    })
  })
})

describe('LoadResultsTable', () => {
  it('reads the levels again when the run finishes', async () => {
    const load: unknown[] = []
    api = stubApi([['GET', /\/Summary/, () => ({ status: 200, body: { load } })]])
    harness = await mountWith(LoadResultsTable, { guid, statusId: 2 })

    expect(harness.byTestId('benchmark-load-empty')).not.toBeNull()

    load.push({ concurrency: 1, requests: 4, errored: 0 })
    harness.mounted.setProps({ statusId: 3 })
    await harness.settle()

    expect(harness.byTestId('benchmark-load-table')).not.toBeNull()
  })
})

describe('ModelProfileKeyCard', () => {
  it('sends the key once, clears the field and never renders the key', async () => {
    api = stubApi([['PUT', /\/Key$/, () => ({ status: 200, body: {} })]])
    harness = await mountWith(ModelProfileKeyCard, { guid, keySet: false })

    const input = harness.byTestId('model-profile-key-input') as HTMLInputElement

    input.value = 'sk-secret-value'
    input.dispatchEvent(new Event('input', { bubbles: true }))
    await harness.settle()
    await click('model-profile-key-save')

    expect(api.calls.filter((c) => c.method === 'PUT')).toHaveLength(1)
    expect(api.calls.find((c) => c.method === 'PUT')?.body).toEqual({ apiKey: 'sk-secret-value' })
    expect(input.value).toBe('')
    expect(harness.root.innerHTML).not.toContain('sk-secret-value')
  })

  it('shows the badge for a set key and offers to clear it', async () => {
    api = stubApi([])
    harness = await mountWith(ModelProfileKeyCard, { guid, keySet: true })

    expect(harness.byTestId('model-profile-key-badge')?.textContent).toContain('Key set')
    expect(harness.byTestId('model-profile-key-clear')).not.toBeNull()
    expect((harness.byTestId('model-profile-key-input') as HTMLInputElement).value).toBe('')
  })
})
