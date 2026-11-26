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

import { describe, expect, it, vi } from 'vitest'

import { registerServiceWorker } from '../register'

function container(register = vi.fn().mockResolvedValue({})) {
  return { register } as unknown as ServiceWorkerContainer
}

describe('registerServiceWorker', () => {
  it('registers the root worker without the HTTP cache in a secure production context', async () => {
    const serviceWorker = container()
    const result = await registerServiceWorker({
      production: true,
      secureContext: true,
      serviceWorker,
    })
    expect(result).toBe(true)
    expect(serviceWorker.register).toHaveBeenCalledWith('/sw.js', {
      scope: '/',
      updateViaCache: 'none',
    })
  })

  it('does not register in development', async () => {
    const serviceWorker = container()
    expect(
      await registerServiceWorker({ production: false, secureContext: true, serviceWorker }),
    ).toBe(false)
    expect(serviceWorker.register).not.toHaveBeenCalled()
  })

  it('does not register over plain HTTP', async () => {
    const serviceWorker = container()
    expect(
      await registerServiceWorker({ production: true, secureContext: false, serviceWorker }),
    ).toBe(false)
    expect(serviceWorker.register).not.toHaveBeenCalled()
  })

  it('does nothing where service workers are unavailable', async () => {
    expect(
      await registerServiceWorker({
        production: true,
        secureContext: true,
        serviceWorker: undefined,
      }),
    ).toBe(false)
  })

  it('swallows a rejected registration so the application still starts', async () => {
    const serviceWorker = container(vi.fn().mockRejectedValue(new Error('blocked')))
    expect(
      await registerServiceWorker({ production: true, secureContext: true, serviceWorker }),
    ).toBe(false)
  })
})
