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
import { useQuery } from '@tanstack/vue-query'
import { queryKeys } from '../api/queryKeys'
import { approvalApi } from '../approval/api'
import type { ApprovalChange, ChangeLine } from '../approval/model'
import { useFormat } from '../composables/useFormat'
import { factValueOfText } from '../formModel/recordFacts'
import type { FormField } from '../formModel/types'
import { useFormModels } from '../formModel/useFormModels'
import { useLookupNames } from '../formModel/useLookupNames'
import DataGrid from './DataGrid.vue'
import type { GridColumn } from './dataGridTypes'
import { wrappedCell } from './gridCells'
import GridSection from './GridSection.vue'
import { directionFor } from '../i18n'

const props = defineProps<{ kind: number; entityId: number; version: number }>()

const { t, locale } = useI18n()
const { dateTime } = useFormat()
const forms = useFormModels()

const target = computed(() => ({
  endpoint: '',
  kind: { kind: props.kind, historyRoute: '' },
  entityId: props.entityId,
}))

const status = useQuery({
  queryKey: computed(() => queryKeys.approvalStatus(props.kind, props.entityId)),
  queryFn: () => approvalApi.status(target.value),
  retry: false,
})

const against = computed(() => {
  const running = status.data.value?.effectiveVersion

  return running !== null && running !== undefined && running < props.version ? running : null
})

const changes = useQuery({
  queryKey: computed(() =>
    queryKeys.approvalChanges(props.kind, props.entityId, props.version, against.value),
  ),
  queryFn: () => approvalApi.changes(target.value, props.version, against.value),
  enabled: computed(() => status.isSuccess.value),
  retry: false,
})

const model = computed(() =>
  forms.withApproval.value.find((candidate) => candidate.approval?.kind === props.kind),
)

const fieldOf = (name: string): FormField | undefined =>
  model.value?.fields.find((candidate) => candidate.name.toLowerCase() === name.toLowerCase())

const roles = computed(() =>
  (model.value?.editors ?? [])
    .filter((editor) => editor.kind === 'ruleBuilder')
    .flatMap((editor) =>
      Object.entries(editor.roles).map(([role, name]) => ({ role, name: name.toLowerCase() })),
    ),
)

function roleOf(change: ApprovalChange): string | undefined {
  return roles.value.find((entry) => entry.name === change.field.toLowerCase())?.role
}

const scripts = computed(() =>
  (changes.data.value?.changes ?? [])
    .filter((change) => ['coder', 'builder'].includes(roleOf(change) ?? ''))
    .map((change) => ({
      key: change.field,
      title: roleOf(change) === 'coder' ? t('ruleBuilder.coder') : t('ruleBuilder.builder'),
      lines:
        change.lines.length > 0
          ? change.lines
          : (
              [
                { kind: 'Removed', text: change.before },
                { kind: 'Added', text: change.after },
              ] as ChangeLine[]
            ).filter((line) => line.text !== ''),
    })),
)

const shownChanges = computed(() =>
  (changes.data.value?.changes ?? []).filter((change) =>
    model.value ? fieldOf(change.field) !== undefined && roleOf(change) === undefined : true,
  ),
)

const valueRows = computed(() =>
  (['before', 'after'] as const).map((side) =>
    Object.fromEntries(
      shownChanges.value.map((change) => [fieldOf(change.field)?.name ?? '', change[side]]),
    ),
  ),
)

const names = useLookupNames(
  () => model.value,
  () => valueRows.value,
  () => new Set<string>(),
)

const format = { yes: t('crud.yes'), no: t('crud.no'), dateTime }

const rows = computed(() =>
  shownChanges.value.map((change) => {
    const field = fieldOf(change.field)

    if (!field)
      return {
        name: change.field,
        label: change.field,
        group: '',
        before: change.before,
        after: change.after,
      }

    const structured = field.type === 'json'
    const side = (text: string, index: number) =>
      structured
        ? t('approval.changes.edited')
        : factValueOfText(field, text, format, names.value[index]?.[field.name])

    return {
      name: field.name,
      label: field.label,
      group: model.value!.groups.find((group) => group.path === field.group)?.label ?? '',
      before: side(change.before, 0),
      after: side(change.after, 1),
    }
  }),
)

const marks: Record<ChangeLine['kind'], string> = {
  Added: '+',
  Removed: '-',
  Same: ' ',
  Gap: '…',
}

const tones: Record<ChangeLine['kind'], string> = {
  Added: 'bg-success/15',
  Removed: 'bg-error/15',
  Same: '',
  Gap: 'text-secondary',
}

const spoken = computed<Record<ChangeLine['kind'], string>>(() => ({
  Added: t('approval.changes.added'),
  Removed: t('approval.changes.removed'),
  Same: '',
  Gap: '',
}))

const failed = computed(() => status.isError.value || changes.isError.value)
const outcome = computed(() => changes.data.value?.outcome)

function dash(value: string): string {
  return value === '' ? '—' : value
}

const direction = computed(() => directionFor(locale.value))

type ChangeRow = (typeof rows.value)[number]

function sideColumn(field: 'before' | 'after', title: string): GridColumn {
  return { field, title, draw: (row) => wrappedCell(dash((row as ChangeRow)[field])) }
}

const changeColumns = computed<GridColumn[]>(() => [
  {
    field: 'label',
    title: t('approval.col.field'),
    draw: (data) => {
      const row = data as ChangeRow

      return wrappedCell(row.label, row.group, 'font-medium')
    },
  },
  sideColumn('before', t('approval.col.earlier')),
  sideColumn('after', t('approval.col.thisVersion')),
])

function changeTestId(row: object): string {
  return `approval-change-${(row as ChangeRow).name}`
}
</script>

<template>
  <GridSection
    :level="3"
    :title="t('approval.whatChanged')"
    :data-testid="`approval-changes-${version}`"
  >
    <div v-if="failed" key="failed" class="text-sm" role="alert">
      {{ t('approval.changesFailed') }}
    </div>
    <div v-else-if="!outcome" key="loading" class="skeleton h-16 w-full"></div>
    <p
      v-else-if="outcome === 'Created'"
      key="created"
      class="text-sm"
      data-testid="approval-created"
    >
      {{ t('approval.changes.created') }}
    </p>
    <p
      v-else-if="outcome === 'Deleted'"
      key="deleted"
      class="text-sm"
      data-testid="approval-deleted"
    >
      {{ t('approval.changes.deleted') }}
    </p>
    <template v-else>
      <p class="text-xs text-secondary">
        <span v-if="outcome === 'Restored'" key="restored" data-testid="approval-restored"
          >{{ t('approval.changes.restored') }}
        </span>
        {{ t('approval.changes.against', { version: changes.data.value!.against }) }}
      </p>
      <p
        v-if="rows.length === 0 && scripts.length === 0"
        key="none"
        class="text-sm"
        data-testid="approval-no-change"
      >
        {{ t('approval.changesEmpty') }}
      </p>
      <div v-if="rows.length > 0" key="fields" class="min-w-0">
        <DataGrid
          auto-height
          :columns="changeColumns"
          :rows="rows"
          :direction="direction"
          :empty-text="t('approval.changesEmpty')"
          :label="t('approval.whatChanged')"
          row-key="name"
          :row-test-id="changeTestId"
        />
      </div>
      <section
        v-for="script in scripts"
        :key="script.key"
        class="flex min-w-0 flex-col gap-1"
        :aria-label="script.title"
        :data-testid="`approval-script-${script.key}`"
      >
        <h4 class="text-xs font-semibold text-secondary">{{ script.title }}</h4>
        <div class="overflow-x-auto rounded-box border border-base-300" dir="ltr">
          <div
            v-for="(line, index) in script.lines"
            :key="index"
            class="flex min-w-max gap-2 px-3 font-mono text-xs whitespace-pre"
            :class="tones[line.kind]"
            :data-kind="line.kind"
          >
            <span aria-hidden="true" class="select-none">{{ marks[line.kind] }}</span>
            <span v-if="spoken[line.kind]" class="sr-only">{{ spoken[line.kind] }}</span>
            <span>{{ line.text }}</span>
          </div>
        </div>
      </section>
    </template>
  </GridSection>
</template>
