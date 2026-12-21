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

import { computed, type MaybeRefOrGetter, toValue } from 'vue'
import { useQueries } from '@tanstack/vue-query'
import { integrityApi } from '../integrity/api'
import type { PendingRow } from '../integrity/types'
import { modelOverrideArea, ruleOverrideArea } from './forceApproval'

const overrideKinds = [modelOverrideArea.approval.kind, ruleOverrideArea.approval.kind]

export function useOverridesAwaiting(enabled: MaybeRefOrGetter<boolean>) {
  const results = useQueries({
    queries: computed(() =>
      overrideKinds.map((kind) => ({
        queryKey: ['override', 'pending', kind],
        queryFn: () => integrityApi.pendingByKind(kind),
        enabled: toValue(enabled),
        retry: false,
      })),
    ),
  })

  const rows = computed<PendingRow[]>(() => results.value.flatMap((result) => result.data ?? []))

  return { rows }
}
