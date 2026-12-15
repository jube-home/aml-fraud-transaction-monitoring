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
import { QueryClient, VueQueryPlugin } from '@tanstack/vue-query'
import { createApp, defineComponent, h, ref, type App } from 'vue'
import { createQueryClient } from '../../api/queryClient'
import { queryKeys } from '../../api/queryKeys'
import { ApiError } from '../../api/useApi'
import type { FormModel, RecordValues } from '../types'
import { useRecordForm } from '../useRecordForm'

const record = vi.hoisted(() => vi.fn())
const update = vi.hoisted(() => vi.fn())

vi.mock('../api', () => ({ formModelApi: { record, update } }))

const model: FormModel = {
  area: 'Thing',
  endpoint: '/api/Thing',
  operations: ['list', 'read', 'create', 'update', 'delete'],
  keys: { id: 'id', parent: null, naturalKey: 'name' },
  approval: null,
  roles: null,
  values: null,
  editors: [],
  children: [],
  lockFields: [],
  groups: [],
  fields: [],
  listColumns: [],
}

let app: App | undefined

afterEach(() => {
  app?.unmount()
  app = undefined
  record.mockReset()
  update.mockReset()
})

function mounted(
  failures: unknown[],
  client: QueryClient = new QueryClient(),
): ReturnType<typeof useRecordForm> {
  let form: ReturnType<typeof useRecordForm> | undefined

  const host = defineComponent({
    setup() {
      form = useRecordForm({
        model: ref(model),
        parentId: ref(undefined),
        refused: () => 'refused',
        numberProblem: () => 'number',
        onSaved: () => {},
        onDeleted: () => {},
        onFailure: (error) => failures.push(error),
      })

      return () => h('div')
    },
  })

  app = createApp(host).use(VueQueryPlugin, { queryClient: client })
  app.mount(document.createElement('div'))

  return form!
}

function deferred(): { promise: Promise<RecordValues>; resolve: (value: RecordValues) => void } {
  let resolve!: (value: RecordValues) => void
  const promise = new Promise<RecordValues>((done) => {
    resolve = done
  })

  return { promise, resolve }
}

describe('useRecordForm open', () => {
  it('shows the record asked for last when the answers arrive out of order', async () => {
    const failures: unknown[] = []
    const form = mounted(failures)
    const first = deferred()
    const second = deferred()

    record.mockReturnValueOnce(first.promise).mockReturnValueOnce(second.promise)

    const opening = [form.open(1), form.open(2)]

    second.resolve({ id: 2, name: 'second' })
    first.resolve({ id: 1, name: 'first' })
    await Promise.all(opening)

    expect(form.id.value).toBe(2)
    expect(form.values.value.name).toBe('second')
    expect(failures).toEqual([])
  })

  it('never opens a record after the form was closed or started new while it loaded', async () => {
    const form = mounted([])
    const late = deferred()

    record.mockReturnValueOnce(late.promise)

    const opening = form.open(1)

    form.startNew()
    late.resolve({ id: 1, name: 'late' })
    await opening

    expect(form.mode.value).toBe('new')
  })

  it('reports a refused or missing record to the caller of the failure hook and leaves the form as it was', async () => {
    const failures: unknown[] = []
    const form = mounted(failures)

    record.mockRejectedValueOnce(new ApiError(403, undefined))

    await expect(form.open(1)).resolves.toBeUndefined()

    expect(form.mode.value).toBe('idle')
    expect(failures).toHaveLength(1)
    expect(failures[0]).toBeInstanceOf(ApiError)
  })

  it('treats an empty answer to the read of a record as a record that is gone', async () => {
    const failures: unknown[] = []
    const form = mounted(failures)

    record.mockResolvedValueOnce(undefined)

    await form.open(1)

    expect(form.mode.value).toBe('idle')
    expect(failures).toHaveLength(1)
    expect(failures[0]).toBeInstanceOf(ApiError)
    expect((failures[0] as ApiError).status).toBe(404)
  })
})

describe('useRecordForm save', () => {
  it('reports a record deleted by someone else as not found when the write answers with nothing', async () => {
    const failures: unknown[] = []
    const form = mounted(failures)

    record.mockResolvedValueOnce({ id: 1, name: 'one' })
    await form.open(1)
    update.mockResolvedValueOnce(undefined)

    form.save()
    await vi.waitFor(() => expect(failures).toHaveLength(1))

    expect(failures[0]).toBeInstanceOf(ApiError)
    expect((failures[0] as ApiError).status).toBe(404)
  })

  it('reloads the record after a version conflict and keeps the conflict on show', async () => {
    const failures: unknown[] = []
    const form = mounted(failures)

    record
      .mockResolvedValueOnce({ id: 1, name: 'one', version: 1 })
      .mockResolvedValueOnce({ id: 1, name: 'theirs', version: 2 })
    await form.open(1)
    form.setValue('name', 'mine')
    update.mockRejectedValueOnce(
      new ApiError(409, { code: 'VersionConflict', suppliedVersion: 1, currentVersion: 2 }),
    )

    form.save()
    await vi.waitFor(() => expect(form.external.value?.pending).toBe(false))

    expect(record).toHaveBeenCalledTimes(2)
    expect(form.values.value).toMatchObject({ name: 'theirs', version: 2 })
    expect(form.external.value).toMatchObject({ kind: 'conflict', from: 1, to: 2 })
    expect(failures).toEqual([])
  })

  it('keeps the edits and offers a reload when a conflict is not a version conflict', async () => {
    const failures: unknown[] = []
    const form = mounted(failures)

    record.mockResolvedValueOnce({ id: 1, name: 'one', version: 1 })
    await form.open(1)
    form.setValue('name', 'mine')
    update.mockRejectedValueOnce(new ApiError(409, { code: 'InUse', message: 'In use.' }))

    form.save()
    await vi.waitFor(() => expect(form.external.value?.kind).toBe('conflict'))

    expect(form.external.value?.pending).toBe(true)
    expect(form.values.value.name).toBe('mine')
    expect(record).toHaveBeenCalledTimes(1)
    expect(failures).toEqual([])
  })
})

describe('useRecordForm record cache', () => {
  it('serves a record opened again within its stale time from the cache and reads it once', async () => {
    const form = mounted([], createQueryClient())

    record.mockResolvedValue({ id: 1, name: 'one' })

    await form.open(1)
    form.close()
    await form.open(1)

    expect(record).toHaveBeenCalledTimes(1)
    expect(form.values.value.name).toBe('one')
  })

  it('does not let an edit of the opened record change what the cache holds', async () => {
    const form = mounted([], createQueryClient())

    record.mockResolvedValue({ id: 1, name: 'one', tags: ['a'] })

    await form.open(1)
    ;(form.values.value.tags as string[]).push('b')
    form.close()
    await form.open(1)

    expect(form.values.value.tags).toEqual(['a'])
  })

  it('reads the record again once the area has been invalidated', async () => {
    const client = createQueryClient()
    const form = mounted([], client)

    record.mockResolvedValue({ id: 1, name: 'one' })

    await form.open(1)
    form.close()
    await client.invalidateQueries({ queryKey: queryKeys.service('Thing') })
    await form.open(1)

    expect(record).toHaveBeenCalledTimes(2)
  })

  it('reads the record from the server after a save even when a copy is still fresh', async () => {
    const form = mounted([], createQueryClient())

    record
      .mockResolvedValueOnce({ id: 1, name: 'one' })
      .mockResolvedValueOnce({ id: 1, name: 'two' })
    update.mockResolvedValueOnce({ id: 1, name: 'two' })

    await form.open(1)
    form.save()
    await vi.waitFor(() => expect(form.values.value.name).toBe('two'))

    expect(record).toHaveBeenCalledTimes(2)
  })

  it('opens a record straight after its save from the cache, though the save invalidated the area', async () => {
    const form = mounted([], createQueryClient())

    record
      .mockResolvedValueOnce({ id: 1, name: 'one' })
      .mockResolvedValueOnce({ id: 1, name: 'two' })
    update.mockResolvedValueOnce({ id: 1, name: 'two' })

    await form.open(1)
    form.save()
    await vi.waitFor(() => expect(form.saving.value).toBe(false))
    form.close()
    await form.open(1)

    expect(record).toHaveBeenCalledTimes(2)
    expect(form.values.value.name).toBe('two')
  })

  it('does not retry a failed read of a record', async () => {
    const failures: unknown[] = []
    const form = mounted(failures, createQueryClient())

    record.mockRejectedValue(new ApiError(500, undefined))

    await form.open(1)

    expect(record).toHaveBeenCalledTimes(1)
    expect(failures).toHaveLength(1)
  })
})
