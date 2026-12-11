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
import {
  mountWith,
  stubApi,
  type Harness,
  type StubRoute,
} from '../../cases/checklist/__tests__/support'
import { minutesOf, newPeriod, workingHoursIssues, type WorkingCalendar } from '../workingHoursApi'
import WorkingHoursPage from '../WorkingHoursPage.vue'

const me = vi.fn()

vi.mock('../../auth/me', async (original) => ({
  ...(await original<typeof import('../../auth/me')>()),
  meQueryOptions: { queryKey: ['me-hours-test'], queryFn: () => me() },
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  harness = undefined
  api?.restore()
  api = undefined
  vi.clearAllMocks()
})

const saved: WorkingCalendar = {
  timeZoneId: 'Europe/London',
  isDefault: false,
  days: [
    { dayOfWeek: 1, start: '08:30', end: '12:30' },
    { dayOfWeek: 1, start: '13:30', end: '17:30' },
    { dayOfWeek: 2, start: '09:00', end: '17:00' },
  ],
  holidays: [{ date: '2026-12-25', name: 'Christmas Day' }],
}

function routes(calendar: WorkingCalendar = saved, extra: StubRoute[] = []): StubRoute[] {
  return [...extra, ['GET', /\/api\/WorkingCalendar$/, () => ({ status: 200, body: calendar })]]
}

async function click(testId: string): Promise<void> {
  const element = harness!.byTestId(testId) as HTMLElement

  expect(element, testId).not.toBeNull()
  element.click()
  await harness!.settle()
}

async function type(element: Element, value: string): Promise<void> {
  const input = element as HTMLInputElement

  input.value = value
  input.dispatchEvent(new Event('input', { bubbles: true }))
  await harness!.settle()
}

describe('WorkingHoursPage', () => {
  it('denies someone without permission 85 and loads nothing', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [82], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(WorkingHoursPage, {})

    expect(harness.byTestId('hours-denied')).not.toBeNull()
    expect(api.calls.filter((c) => c.path.startsWith('/api/WorkingCalendar'))).toEqual([])
  })

  it('shows the saved zone, periods by weekday and holidays', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(routes())
    harness = await mountWith(WorkingHoursPage, {})

    expect((harness.byTestId('hours-zone') as HTMLInputElement).value).toBe('Europe/London')
    expect(
      harness.byTestId('hours-day-1')?.querySelectorAll('[data-testid="hours-start"]').length,
    ).toBe(2)
    expect(
      harness.byTestId('hours-day-2')?.querySelectorAll('[data-testid="hours-start"]').length,
    ).toBe(1)
    expect(harness.byTestId('hours-day-0')?.textContent).toContain('Not a working day')
    expect((harness.byTestId('hours-holiday-name') as HTMLInputElement).value).toBe('Christmas Day')
    expect(harness.byTestId('hours-default')).toBeNull()
  })

  it('offers the default provision button of the calendar area only with permission 96', async () => {
    const state = {
      areaId: 4,
      provisioned: true,
      templateCount: 1,
      pristineCount: 1,
      editedCount: 0,
      missingCount: 0,
    }
    const withState = routes(saved, [
      ['GET', /\/api\/DefaultProvision\/4$/, () => ({ status: 200, body: state })],
    ])

    me.mockResolvedValue({ userName: 'x', permissions: [85, 96], landlord: false })
    api = stubApi(withState)
    harness = await mountWith(WorkingHoursPage, {})
    expect(harness.byTestId('default-reset-4')).not.toBeNull()
    harness.unmount()
    api.restore()

    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(withState)
    harness = await mountWith(WorkingHoursPage, {})
    expect(harness.byTestId('default-reset-4')).toBeNull()
  })

  it('says so when the tenant is still on the built in calendar', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(routes({ ...saved, timeZoneId: 'UTC', isDefault: true }))
    harness = await mountWith(WorkingHoursPage, {})

    expect(harness.byTestId('hours-default')?.textContent).toContain(
      'Monday to Friday 09:00 to 17:00 UTC',
    )
  })

  it('adds a period with the usual hours and a holiday, and saves the calendar as drawn', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(
      routes(saved, [['PUT', /\/api\/WorkingCalendar$/, () => ({ status: 200, body: saved })]]),
    )
    harness = await mountWith(WorkingHoursPage, {})

    await click('hours-add-3')
    await click('hours-add-holiday')

    const dates = harness.root.querySelectorAll('[data-testid="hours-holiday-date"]')
    const names = harness.root.querySelectorAll('[data-testid="hours-holiday-name"]')

    await type(dates[1]!, '2026-12-28')
    await type(names[1]!, 'Boxing Day observed')
    await click('hours-save')

    const put = api.calls.find((c) => c.method === 'PUT')

    expect(put?.body).toMatchObject({ timeZoneId: 'Europe/London' })
    expect((put?.body as WorkingCalendar).days).toContainEqual({
      dayOfWeek: 3,
      start: '09:00',
      end: '17:00',
    })
    expect((put?.body as WorkingCalendar).holidays.map((h) => h.date)).toEqual([
      '2026-12-25',
      '2026-12-28',
    ])
  })

  it('removes a period and refuses to save when it leaves nothing, an overlap, a bad time or a repeated holiday', async () => {
    me.mockResolvedValue({ userName: 'x', permissions: [85], landlord: false })
    api = stubApi(
      routes({ ...saved, days: [{ dayOfWeek: 1, start: '09:00', end: '17:00' }] }, [
        ['PUT', /\/api\/WorkingCalendar$/, () => ({ status: 200, body: saved })],
      ]),
    )
    harness = await mountWith(WorkingHoursPage, {})

    await click('hours-remove-period')
    await click('hours-save')

    expect(harness.byTestId('hours-issue-none')).not.toBeNull()

    await click('hours-add-1')
    await click('hours-add-1')
    await click('hours-save')

    expect(harness.byTestId('hours-issue-overlap')).not.toBeNull()

    await type(harness.root.querySelectorAll('[data-testid="hours-start"]')[0]!, '9am')
    await click('hours-save')

    expect(harness.byTestId('hours-issue-time')).not.toBeNull()

    await click('hours-add-holiday')
    await click('hours-add-holiday')
    await click('hours-save')

    expect(harness.byTestId('hours-issue-holidayDate')).not.toBeNull()
    expect(harness.byTestId('hours-issue-holidayName')).not.toBeNull()
    expect(api.calls.some((c) => c.method === 'PUT')).toBe(false)
  })
})

describe('workingHoursIssues', () => {
  const good: WorkingCalendar = { ...saved, holidays: [] }

  it('accepts a sound calendar and the end of day', () => {
    expect(workingHoursIssues(good)).toEqual([])
    expect(
      workingHoursIssues({ ...good, days: [{ dayOfWeek: 2, start: '08:30', end: '24:00' }] }),
    ).toEqual([])
  })

  it('reports each kind of problem once', () => {
    expect(workingHoursIssues({ ...good, timeZoneId: ' ' })).toEqual(['zone'])
    expect(workingHoursIssues({ ...good, days: [] })).toEqual(['none'])
    expect(
      workingHoursIssues({ ...good, days: [{ dayOfWeek: 1, start: '17:00', end: '09:00' }] }),
    ).toEqual(['time'])
    expect(workingHoursIssues({ ...good, days: [newPeriod(1), newPeriod(1)] })).toEqual(['overlap'])
    expect(
      workingHoursIssues({
        ...good,
        holidays: [
          { date: '25/12/2026', name: '' },
          { date: '25/12/2026', name: 'x' },
        ],
      }).sort(),
    ).toEqual(['holidayDate', 'holidayName', 'holidayRepeat'])
  })

  it('reads times strictly', () => {
    expect(minutesOf('09:00')).toBe(540)
    expect(minutesOf('24:00')).toBeNull()
    expect(minutesOf('24:00', true)).toBe(1440)
    expect(minutesOf('9:00')).toBeNull()
    expect(minutesOf('09:60')).toBeNull()
  })
})
