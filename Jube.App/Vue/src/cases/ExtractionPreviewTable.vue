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
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useFormat } from '../composables/useFormat'
import type { SourcePreview } from './extractionSourceApi'
import TablePort from '../components/TablePort.vue'

const props = defineProps<{ preview: SourcePreview }>()

const { t } = useI18n()
const format = useFormat()

const rows = computed(() => [
  ...(props.preview.result ? [{ ...props.preview.result, result: true }] : []),
  ...props.preview.members.map((member) => ({ ...member, result: false })),
])

function dataType(id: number): string {
  return t(`extractionSource.dataTypes.${id}`)
}
</script>

<template>
  <div class="min-w-0" data-testid="extraction-source-preview">
    <p class="pb-2 text-xs text-secondary">
      {{ t('extractionSource.rows', { count: format.number(preview.rowCount) }) }}
    </p>
    <p v-if="preview.rowCount === 0" class="text-sm text-secondary">
      {{ t('extractionSource.noRows') }}
    </p>
    <TablePort v-else>
      <table class="table table-sm table-zebra table-pin-rows jube-table">
        <thead>
          <tr>
            <th>{{ t('extractionSource.member') }}</th>
            <th>{{ t('extractionSource.coverage') }}</th>
            <th>{{ t('extractionSource.samples') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr
            v-for="member in rows"
            :key="member.result ? 'result' : `${member.guid}:${member.memberId}`"
            :class="member.result ? 'bg-base-200' : ''"
            :data-testid="member.result ? 'extraction-source-result' : 'extraction-source-member'"
          >
            <td class="min-w-64">
              <span class="flex flex-col">
                <span v-if="member.result" class="font-semibold">
                  {{ t('extractionSource.composition.result') }}
                </span>
                <span v-else dir="auto">{{ member.memberName }}</span>
                <span
                  v-if="member.path"
                  class="font-mono text-xs wrap-anywhere text-secondary"
                  dir="ltr"
                >
                  {{ member.path }}
                </span>
                <span class="text-xs text-secondary">{{ dataType(member.dataTypeId) }}</span>
              </span>
            </td>
            <td class="whitespace-nowrap">
              <span class="flex flex-col gap-1">
                <span class="font-mono tabular-nums">
                  {{
                    t('extractionSource.of', {
                      count: format.number(member.coverage),
                      total: format.number(preview.rowCount),
                    })
                  }}
                </span>
                <progress
                  class="progress w-20"
                  :value="member.coverage"
                  :max="preview.rowCount"
                  aria-hidden="true"
                ></progress>
              </span>
            </td>
            <td>
              <span v-if="member.masked" class="text-xs text-secondary">
                {{ t('extractionSource.masked') }}
              </span>
              <span v-else-if="member.samples.length === 0" class="text-xs text-secondary">
                {{ t('extractionSource.noSamples') }}
              </span>
              <span v-else class="flex flex-wrap gap-1">
                <span
                  v-for="sample in member.samples"
                  :key="sample"
                  class="badge badge-ghost badge-sm max-w-64 truncate font-mono"
                  :title="sample"
                  dir="auto"
                  >{{ sample }}</span
                >
              </span>
            </td>
          </tr>
        </tbody>
      </table>
    </TablePort>
  </div>
</template>
