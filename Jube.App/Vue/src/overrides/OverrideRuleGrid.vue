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
import { directionFor } from '../i18n'
import { overrideApi } from './api'
import { choiceCell, expiryCell, switchCell } from './cells'
import { ruleOverrideArea } from './forceApproval'
import { useOverrideApprovals } from './useOverrideApprovals'
import { kindKey, offeredKinds } from './state'
import type { OverrideSelection } from './selection'
import type { OverrideActions } from './useOverrideActions'
import type { OverrideRule, OverrideScope } from './types'
import DataGrid from '../components/DataGrid.vue'
import ProblemAlert from '../components/ProblemAlert.vue'
import type { GridColumn } from '../components/dataGridTypes'

const props = withDefaults(
  defineProps<{
    scope: OverrideScope
    entityAnalysisModelGuid: string
    actions: OverrideActions
    canForce?: boolean
    selection?: OverrideSelection
  }>(),
  { canForce: true },
)

const { t, locale } = useI18n()

const direction = computed(() => directionFor(locale.value))

const isolate = (cell: unknown) => (cell == null ? '' : `\u2068${String(cell)}\u2069`)

const rules = useQuery({
  queryKey: computed(() => queryKeys.overrideRules(props.scope, props.entityAnalysisModelGuid)),
  queryFn: () => overrideApi.rules(props.scope, props.entityAnalysisModelGuid),
  retry: false,
})

const baseRows = computed(() =>
  (rules.data.value ?? []).map((rule) => ({
    ...rule,
    hasOverride: props.selection
      ? props.selection.hasRule(rule.entityAnalysisModelGuid, rule.name)
      : rule.hasOverride,
    overrideKind: props.selection
      ? props.selection.kindOfRule(rule.entityAnalysisModelGuid, rule.name)
      : rule.overrideKind,
    id: rule.entityAnalysisModelActivationRuleOverrideId || rule.name,
  })),
)

const approvals = useOverrideApprovals(
  ruleOverrideArea,
  baseRows,
  () => props.selection !== undefined,
)

const rows = approvals.rows
const awaiting = approvals.awaiting

function draw(field: 'switch' | 'kind' | 'expiry') {
  return (row: object): Element => {
    const rule = row as OverrideRule

    if (field === 'switch') {
      return switchCell(
        rule.hasOverride,
        `${t('override.col.override')}: ${isolate(rule.name)}`,
        (active) => props.actions.setRule(rule.entityAnalysisModelGuid, rule.name, active),
        rule.pendingRemoval,
      )
    }

    if (field === 'kind') {
      return choiceCell(
        rule.overrideKind,
        offeredKinds(rule.overrideKind, rule.enableForce && props.canForce).map((value) => ({
          value,
          label:
            kindKey(value) === 'force' ? t('override.kind.force') : t('override.kind.suppress'),
        })),
        !rule.hasOverride || rule.pendingRemoval,
        `${t('override.col.kind')}: ${isolate(rule.name)}`,
        (kind) =>
          props.actions.setRuleKind(rule.entityAnalysisModelGuid, rule.name, kind === 1 ? 1 : 0),
      )
    }

    return expiryCell(
      rule.deleteExpiryDate,
      !rule.hasOverride || rule.pendingRemoval,
      `${t('override.col.expiry')}: ${isolate(rule.name)}`,
      props.actions.reportTooEarly,
      (expiry) => props.actions.setRuleExpiry(rule.entityAnalysisModelGuid, rule.name, expiry),
    )
  }
}

const columns = computed<GridColumn[]>(() => [
  { field: 'hasOverride', title: t('override.col.override'), width: 110, draw: draw('switch') },
  { field: 'overrideKind', title: t('override.col.kind'), width: 150, draw: draw('kind') },
  ...(props.selection
    ? []
    : [
        {
          field: 'deleteExpiryDate',
          title: t('override.col.expiry'),
          width: 230,
          draw: draw('expiry'),
        },
      ]),
  { field: 'name', title: t('override.col.rule'), minWidth: 200, format: isolate },
  ...approvals.columns.value,
])
</script>

<template>
  <div class="min-w-0" :data-testid="`override-rules-${entityAnalysisModelGuid}`">
    <p v-if="rules.isError.value" key="failed" role="alert" class="text-sm text-error">
      {{ t('override.failed') }}
    </p>
    <template v-else>
      <p
        v-if="awaiting > 0"
        key="awaiting"
        class="mb-2 text-sm"
        data-testid="override-rules-awaiting"
      >
        {{ t('override.approval.awaiting', awaiting) }}
      </p>
      <ProblemAlert
        v-if="approvals.reasons.value.length > 0"
        key="refused"
        :reasons="approvals.reasons.value"
      />
      <DataGrid
        key="grid"
        :columns="columns"
        :rows="rows"
        :direction="direction"
        :empty-text="t('override.noRules')"
        :label="t('override.rulesLabel')"
        @action="approvals.onAction"
        @input="approvals.onInput"
      />
    </template>
  </div>
</template>
