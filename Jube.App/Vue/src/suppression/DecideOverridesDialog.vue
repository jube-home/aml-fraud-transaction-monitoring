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
import { useDiscardAsk } from '../composables/useDiscardAsk'
import { computed, ref, shallowRef, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { ShieldCheck } from 'lucide-vue-next'
import DecideDialog from '../cases/detail/DecideDialog.vue'
import type { CaseDetail } from '../cases/detail/types'
import { caseLabel } from '../cases/labels'
import PanelCard from '../components/PanelCard.vue'
import { useFormat } from '../composables/useFormat'
import { suppressionApi } from './api'
import { isolate } from './state'
import SuppressionRequestDetail from './SuppressionRequestDetail.vue'
import SuppressionStanding from './SuppressionStanding.vue'
import SuppressRequestWizard from './SuppressRequestWizard.vue'
import type { SuppressWizardControls } from './SuppressWizardControls'
import type { CaseSuppression } from './types'

const props = withDefaults(
  defineProps<{
    open: boolean
    detail: CaseDetail
    canRequest: boolean
    canForce: boolean
    start?: 'requests' | 'new'
    initialId?: number | null
    held?: boolean
    blocked?: boolean
    blockedReason?: string
  }>(),
  { start: 'requests', initialId: null, held: false, blocked: false, blockedReason: '' },
)

const emit = defineEmits<{ close: []; takeOver: [] }>()

const { t } = useI18n()
const { dateTime } = useFormat()

const view = ref<'requests' | 'new'>('requests')
const chosen = ref<number | null | undefined>(undefined)
const controls = shallowRef<SuppressWizardControls | null>(null)
const resubmitDirty = ref(false)

watch(
  () => [props.open, props.start, props.initialId] as const,
  ([open, start]) => {
    if (!open) return

    view.value = start === 'new' && props.canRequest ? 'new' : 'requests'
    chosen.value = undefined
    controls.value = null
    resubmitDirty.value = false
  },
  { immediate: true },
)

const requests = useQuery({
  queryKey: computed(() => ['service', 'CaseSuppression', 'byCase', props.detail.id] as const),
  queryFn: () => suppressionApi.listByCase(props.detail.id),
  enabled: computed(() => props.open),
  staleTime: 15_000,
  retry: false,
})

const rows = computed(() => (Array.isArray(requests.data.value) ? requests.data.value : []))

const expanded = computed(() =>
  chosen.value !== undefined
    ? chosen.value
    : (props.initialId ??
      rows.value.find((row) => row.canDecide || row.canRetract || row.canResubmit)?.id ??
      null),
)

const discard = useDiscardAsk()
const dirty = computed(() =>
  view.value === 'new' ? (controls.value?.dirty.value ?? false) : resubmitDirty.value,
)

async function backToRequests(): Promise<void> {
  if (dirty.value && !(await discard())) return

  controls.value = null
  view.value = 'requests'
}

async function toggle(id: number): Promise<void> {
  if (resubmitDirty.value && !(await discard())) return

  resubmitDirty.value = false
  chosen.value = expanded.value === id ? null : id
}

function kinds(row: CaseSuppression): number[] {
  return [...new Set(row.targets.map((target) => target.overrideKindId))]
}

function add(): void {
  if (props.held) {
    emit('takeOver')

    return
  }

  controls.value = null
  view.value = 'new'
}

function requested(id: number): void {
  view.value = 'requests'
  controls.value = null
  chosen.value = id
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="lg"
    :title="t('suppression.overrides.title')"
    :subtitle="caseLabel(detail.id)"
    :icon="ShieldCheck"
    :dirty="dirty"
    testid="case-overrides-dialog"
    @close="emit('close')"
  >
    <PanelCard
      v-if="view === 'requests'"
      key="requests"
      compact
      class="min-w-0"
      :title="t('suppression.overrides.requests')"
      data-testid="overrides-requests"
    >
      <template #actions>
        <button
          v-if="canRequest"
          key="new"
          type="button"
          class="btn btn-sm btn-primary ms-auto"
          :disabled="blocked"
          :title="blockedReason || undefined"
          data-testid="overrides-new"
          @click="add()"
        >
          {{ t('suppression.overrides.new') }}
        </button>
      </template>
      <div v-if="requests.isPending.value" key="loading" class="skeleton h-16 w-full" role="status">
        <span class="sr-only">{{ t('cases.loading') }}</span>
      </div>
      <p v-else-if="requests.isError.value" key="failed" role="alert" class="text-sm text-error">
        {{ t('suppression.section.failed') }}
      </p>
      <p
        v-else-if="rows.length === 0"
        key="empty"
        class="text-sm text-base-content/70"
        data-testid="overrides-empty"
      >
        {{ t('suppression.overrides.empty') }}
      </p>
      <ul v-else key="list" class="flex min-w-0 flex-col gap-2">
        <li
          v-for="row in rows"
          :key="row.id"
          class="flex min-w-0 flex-col gap-3 rounded-box border border-base-300 p-2"
        >
          <button
            type="button"
            class="btn btn-ghost h-auto min-h-0 w-full flex-wrap justify-start gap-2 py-2 text-start font-normal"
            :aria-expanded="expanded === row.id"
            :data-testid="`overrides-row-${row.id}`"
            @click="toggle(row.id)"
          >
            <span class="min-w-0 break-all font-mono text-sm font-semibold">
              {{
                t('suppression.pair', {
                  key: isolate(row.overrideKey),
                  value: isolate(row.overrideKeyValue),
                })
              }}
            </span>
            <span v-for="kind in kinds(row)" :key="kind" class="badge badge-ghost badge-sm">
              {{ kind === 1 ? t('override.kind.force') : t('override.kind.suppress') }}
            </span>
            <span class="font-mono text-xs text-base-content/70">
              {{ t('suppression.card.until', { date: dateTime(row.expiryDate) }) }}
            </span>
            <span class="ms-auto"><SuppressionStanding :standing="row.standingId" /></span>
          </button>
          <SuppressionRequestDetail
            v-if="expanded === row.id"
            :id="row.id"
            key="detail"
            @dirty="(next: boolean) => (resubmitDirty = next)"
            @leave="emit('close')"
            @decided="emit('close')"
          />
        </li>
      </ul>
    </PanelCard>

    <SuppressRequestWizard
      v-else
      key="wizard"
      :detail="detail"
      :can-force="canForce"
      @controls="(value: SuppressWizardControls) => (controls = value)"
      @requested="requested"
    />

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="overrides-cancel" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        v-if="view === 'new'"
        key="list"
        type="button"
        class="btn btn-sm"
        data-testid="overrides-back-to-list"
        @click="backToRequests"
      >
        {{ t('suppression.overrides.requests') }}
      </button>
      <button
        v-if="view === 'new' && controls?.showBack.value"
        key="back"
        type="button"
        class="btn btn-sm"
        data-testid="suppress-back"
        @click="controls?.back()"
      >
        {{ t('suppression.back') }}
      </button>
      <button
        v-if="view === 'new' && controls?.showNext.value"
        key="next"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!controls?.canNext.value"
        data-testid="suppress-next"
        @click="controls?.next()"
      >
        {{ t('suppression.next') }}
      </button>
      <button
        v-if="view === 'new' && controls?.showRequest.value"
        key="request"
        type="button"
        class="btn btn-sm btn-primary"
        :disabled="!controls?.canRequest.value"
        data-testid="suppress-request"
        @click="controls?.request()"
      >
        {{ t('suppression.request') }}
      </button>
    </template>
  </DecideDialog>
</template>
