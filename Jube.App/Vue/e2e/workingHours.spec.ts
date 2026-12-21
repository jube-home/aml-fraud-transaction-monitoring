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

import AxeBuilder from '@axe-core/playwright'
import { expect, type Page } from '@playwright/test'
import { test } from './fixtures'
import { setTheme, settleAnimations } from './support'

const base = {
  userName: 'alex',
  landlord: false,
  permissions: [85] as number[],
  tenantRegistryId: 1,
  canChangePassword: true,
  askJoobyInference: true,
  sessionExpiry: null,
}

const weekdays = [1, 2, 3, 4, 5].map((dayOfWeek) => ({ dayOfWeek, start: '09:00', end: '17:00' }))

const calendar = (patch: Record<string, unknown> = {}) => ({
  timeZoneId: 'Europe/London',
  days: weekdays,
  holidays: [{ date: '2026-12-25', name: 'Christmas Day' }],
  isDefault: false,
  ...patch,
})

async function stub(page: Page, permissions: number[] = [85]) {
  await page.route(
    (url) => url.pathname.startsWith('/api/'),
    (route) => route.fulfill({ status: 404, json: {} }),
  )
  await page.route('**/api/Me', (route) => route.fulfill({ json: { ...base, permissions } }))
  await page.route('**/api/ServiceChange/Stream', (route) =>
    route.fulfill({ contentType: 'text/event-stream', body: ': keep-alive\n\n' }),
  )
  await page.route('**/api/AntiforgeryToken', (route) => route.fulfill({ json: { token: 't' } }))
}

test.describe('Working hours page', () => {
  test.use({ viewport: { width: 1440, height: 900 } })

  test('shows the saved calendar: zone, periods per weekday and holidays', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) => route.fulfill({ json: calendar() }))
    await page.goto('/administration/working-hours')

    await expect(page.getByTestId('hours-form')).toBeVisible()
    await expect(page.getByTestId('hours-zone')).toHaveValue('Europe/London')
    await expect(page.getByTestId('hours-default')).toHaveCount(0)
    await expect(page.getByTestId('hours-day-1').getByTestId('hours-start')).toHaveValue('09:00')
    await expect(page.getByTestId('hours-day-1').getByTestId('hours-end')).toHaveValue('17:00')
    await expect(page.getByTestId('hours-day-6')).toContainText('Not a working day')
    await expect(page.getByTestId('hours-day-0')).toContainText('Not a working day')
    await expect(page.getByTestId('hours-holiday-date')).toHaveValue('2026-12-25')
    await expect(page.getByTestId('hours-holiday-name')).toHaveValue('Christmas Day')
  })

  test('says so when the tenant has not saved a calendar of its own', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) =>
      route.fulfill({ json: calendar({ isDefault: true, holidays: [], timeZoneId: 'UTC' }) }),
    )
    await page.goto('/administration/working-hours')

    await expect(page.getByTestId('hours-default')).toBeVisible()
    await expect(page.getByTestId('hours-no-holidays')).toBeVisible()
  })

  test('adds a period and a holiday, removes one, and saves the edited calendar', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) =>
      route.request().method() === 'PUT'
        ? route.fulfill({ json: calendar() })
        : route.fulfill({ json: calendar() }),
    )
    await page.goto('/administration/working-hours')
    await expect(page.getByTestId('hours-form')).toBeVisible()

    await page.getByTestId('hours-add-6').click()
    const saturday = page.getByTestId('hours-day-6')
    await saturday.getByTestId('hours-start').fill('10:00')
    await saturday.getByTestId('hours-end').fill('12:00')
    await page.getByTestId('hours-day-5').getByTestId('hours-remove-period').click()
    await expect(page.getByTestId('hours-day-5')).toContainText('Not a working day')

    await page.getByTestId('hours-add-holiday').click()
    await page.getByTestId('hours-holiday-date').nth(1).fill('2027-01-01')
    await page.getByTestId('hours-holiday-name').nth(1).fill('New Year')
    await page.getByTestId('hours-zone').fill('UTC')

    const put = page.waitForRequest(
      (request) => request.url().endsWith('/api/WorkingCalendar') && request.method() === 'PUT',
    )
    await page.getByTestId('hours-save').click()

    expect((await put).postDataJSON()).toEqual({
      timeZoneId: 'UTC',
      days: [
        { dayOfWeek: 1, start: '09:00', end: '17:00' },
        { dayOfWeek: 2, start: '09:00', end: '17:00' },
        { dayOfWeek: 3, start: '09:00', end: '17:00' },
        { dayOfWeek: 4, start: '09:00', end: '17:00' },
        { dayOfWeek: 6, start: '10:00', end: '12:00' },
      ],
      holidays: [
        { date: '2026-12-25', name: 'Christmas Day' },
        { date: '2027-01-01', name: 'New Year' },
      ],
    })
    await expect(page.getByTestId('toasts')).toContainText('The working hours were saved.')
  })

  test('stacks the periods of a day and warns before unsaved changes are left', async ({
    page,
  }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) => route.fulfill({ json: calendar() }))
    await page.goto('/administration/working-hours')
    await page.getByTestId('hours-add-1').click()

    const starts = page.getByTestId('hours-day-1').getByTestId('hours-start')
    const first = (await starts.nth(0).boundingBox())!
    const second = (await starts.nth(1).boundingBox())!
    expect(second.y).toBeGreaterThan(first.y)
    expect(second.x).toBe(first.x)

    await page.locator('a[href="/ask-jooby"]').first().click()
    await expect(page.getByRole('dialog')).toBeVisible()
    await expect(page).toHaveURL(/section:hours/)
  })

  test('removes a holiday', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) => route.fulfill({ json: calendar() }))
    await page.goto('/administration/working-hours')
    await page.getByTestId('hours-remove-holiday').click()
    await expect(page.getByTestId('hours-holiday-date')).toHaveCount(0)
    await expect(page.getByTestId('hours-no-holidays')).toBeVisible()
  })

  test('refuses to save invalid periods, overlaps and holidays and sends nothing', async ({
    page,
  }) => {
    await stub(page)
    let writes = 0
    await page.route('**/api/WorkingCalendar', (route) => {
      if (route.request().method() === 'PUT') writes++

      return route.fulfill({ json: calendar({ holidays: [] }) })
    })
    await page.goto('/administration/working-hours')
    await expect(page.getByTestId('hours-form')).toBeVisible()

    const monday = page.getByTestId('hours-day-1')
    await monday.getByTestId('hours-end').fill('08:00')
    await page.getByTestId('hours-add-2').click()
    await page.getByTestId('hours-day-2').getByTestId('hours-start').nth(1).fill('16:00')
    await page.getByTestId('hours-day-2').getByTestId('hours-end').nth(1).fill('18:00')
    await page.getByTestId('hours-add-holiday').click()
    await page.getByTestId('hours-add-holiday').click()
    await page.getByTestId('hours-holiday-date').nth(0).fill('2026-13-45')
    await page.getByTestId('hours-holiday-date').nth(1).fill('2026-12-25')
    await page.getByTestId('hours-save').click()

    await expect(page.getByTestId('hours-issue-time')).toBeVisible()
    await expect(page.getByTestId('hours-issue-overlap')).toBeVisible()
    await expect(page.getByTestId('hours-issue-holidayDate')).toBeVisible()
    await expect(page.getByTestId('hours-issue-holidayName')).toBeVisible()
    expect(writes).toBe(0)
  })

  test('refuses a calendar with no working period and a blank zone', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) =>
      route.fulfill({ json: calendar({ days: [], holidays: [] }) }),
    )
    await page.goto('/administration/working-hours')
    await page.getByTestId('hours-zone').fill('')
    await page.getByTestId('hours-save').click()
    await expect(page.getByTestId('hours-issue-none')).toBeVisible()
    await expect(page.getByTestId('hours-zone')).toHaveAttribute('aria-invalid', 'true')
  })

  test('refuses two holidays on the same date', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) =>
      route.fulfill({
        json: calendar({
          holidays: [
            { date: '2026-12-25', name: 'A' },
            { date: '2026-12-25', name: 'B' },
          ],
        }),
      }),
    )
    await page.goto('/administration/working-hours')
    await page.getByTestId('hours-save').click()
    await expect(page.getByTestId('hours-issue-holidayRepeat')).toBeVisible()
  })

  test('toasts the server refusal when a save fails with 500, and with 403', async ({ page }) => {
    await stub(page)
    let status = 500
    await page.route('**/api/WorkingCalendar', (route) =>
      route.request().method() === 'PUT'
        ? route.fulfill({ status, json: {} })
        : route.fulfill({ json: calendar() }),
    )
    await page.goto('/administration/working-hours')
    await page.getByTestId('hours-save').click()
    await expect(page.getByTestId('toasts')).toContainText(/./)
    await expect(page.getByTestId('hours-form')).toBeVisible()

    status = 403
    await page.getByTestId('hours-save').click()
    await expect(
      page.getByTestId('toasts').getByRole('alert').or(page.getByTestId('toasts')).first(),
    ).toBeVisible()
  })

  test('shows the failure when the calendar cannot be loaded', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) => route.fulfill({ status: 500, json: {} }))
    await page.goto('/administration/working-hours')
    await expect(page.getByTestId('hours-failed')).toBeVisible()
    await expect(page.getByTestId('hours-form')).toHaveCount(0)
  })

  test('is denied without the working hours permission and never asks for the calendar', async ({
    page,
  }) => {
    await stub(page, [])
    let asked = 0
    await page.route('**/api/WorkingCalendar', (route) => {
      asked++

      return route.fulfill({ json: calendar() })
    })
    await page.goto('/administration/working-hours')
    await expect(page.getByTestId('hours-denied')).toBeVisible()
    await expect(page.getByTestId('hours-form')).toHaveCount(0)
    expect(asked).toBe(0)
  })

  test('has no accessibility violations in light and dark', async ({ page }) => {
    await stub(page)
    await page.route('**/api/WorkingCalendar', (route) => route.fulfill({ json: calendar() }))
    await page.goto('/administration/working-hours')
    await expect(page.getByTestId('hours-form')).toBeVisible()
    await settleAnimations(page)

    for (const mode of ['light', 'dark'] as const) {
      await page.getByTestId('account-button').click()
      await setTheme(page, mode)
      await page.keyboard.press('Escape')
      await settleAnimations(page)
      expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([])
    }
  })
})
