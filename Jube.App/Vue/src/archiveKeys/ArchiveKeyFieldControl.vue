<!-- Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 -->

<script setup vapor lang="ts">
import { computed, inject } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { useFormat } from '../composables/useFormat'
import { fieldAreaKey } from '../formModel/fieldControlsKey'
import type { FormField, RecordValues } from '../formModel/types'
import {
  archiveKeyAreaKinds,
  archiveKeyFieldKey,
  archiveKeysApi,
  archiveKeyStatus,
  fieldRefetchInterval,
  isGuid,
} from './archiveKeysApi'

const props = defineProps<{ field: FormField; values: RecordValues; disabled?: boolean }>()

const { t } = useI18n()
const format = useFormat()

const area = inject(fieldAreaKey, '')

const kind = computed(() => archiveKeyAreaKinds[area])
const guid = computed(() => (isGuid(props.values.guid) ? props.values.guid : undefined))
const enabled = computed(() => kind.value !== undefined && guid.value !== undefined)
const flagged = computed(() => props.values[props.field.name] === true)

const status = useQuery({
  queryKey: computed(() => archiveKeyFieldKey(kind.value ?? 0, guid.value ?? '')),
  queryFn: () => archiveKeysApi.byField(kind.value ?? 0, guid.value ?? ''),
  enabled,
  refetchInterval: (query) => fieldRefetchInterval(query.state.data?.statusId),
  retry: false,
})

const line = computed<{ text: string; tone: 'quiet' | 'error' } | undefined>(() => {
  if (!enabled.value || !status.data.value) return undefined

  const found = status.data.value

  if (!found.hasRecord || found.statusId === archiveKeyStatus.none)
    return flagged.value ? { text: t('archiveKeys.field.afterApproval'), tone: 'quiet' } : undefined

  if (found.statusId === archiveKeyStatus.retired) return undefined

  if (found.statusId === archiveKeyStatus.failed)
    return { text: found.errorMessage ?? t('archiveKeys.field.failed'), tone: 'error' }

  if (found.statusId === archiveKeyStatus.indexed)
    return {
      text: found.completedDate
        ? t('archiveKeys.field.written', {
            date: format.date(found.completedDate),
            count: format.number(found.withValue),
          })
        : t('archiveKeys.field.writtenUndated', { count: format.number(found.withValue) }),
      tone: 'quiet',
    }

  const phrase = found.statusPhrase ?? t(`archiveKeys.states.${found.statusId}`)

  return {
    text:
      found.statusId === archiveKeyStatus.running
        ? t('archiveKeys.field.running', {
            phrase,
            percent: format.percent(found.percent / 100),
          })
        : phrase,
    tone: 'quiet',
  }
})
</script>

<template>
  <p
    v-if="line"
    class="text-xs"
    :class="line.tone === 'error' ? 'text-error' : 'text-secondary'"
    :role="line.tone === 'error' ? 'alert' : 'status'"
    dir="auto"
    data-testid="archive-key-status"
  >
    {{ line.text }}
  </p>
</template>
