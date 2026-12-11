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
import { computed, ref, watch } from 'vue'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import { Link2, X } from 'lucide-vue-next'
import { RouterLink } from 'vue-router'
import { describeApiError } from '../../api/problems'
import { queryKeys } from '../../api/queryKeys'
import { ApiError } from '../../api/useApi'
import PanelCard from '../../components/PanelCard.vue'
import { useToasts } from '../../stores/toasts'
import { caseLabel } from '../labels'
import { caseSubtitle } from './caseSubtitle'
import DecideDialog from './DecideDialog.vue'
import { linksApi, linksKey, maximumReason, parseCaseNumber } from './linksApi'
import type { CaseDetail } from './types'

const props = defineProps<{ open: boolean; detail: CaseDetail }>()

const emit = defineEmits<{ close: [] }>()

const { t } = useI18n()
const toasts = useToasts()
const client = useQueryClient()

const links = useQuery({
  queryKey: computed(() => linksKey(props.detail.id)),
  queryFn: () => linksApi.list(props.detail.id),
  staleTime: 15_000,
  retry: false,
})

const number = ref('')
const reason = ref('')
const problem = ref('')
const target = computed(() => parseCaseNumber(number.value))
const ready = computed(() => target.value !== null && target.value !== props.detail.id)
const dirty = computed(() => number.value.trim() !== '' || reason.value.trim() !== '')
const subtitle = computed(() =>
  caseSubtitle(props.detail.id, props.detail.caseKey, props.detail.caseKeyValue),
)

watch(
  () => props.open,
  (open) => {
    if (!open) return

    number.value = ''
    reason.value = ''
    problem.value = ''
  },
)

function refresh(): void {
  void client.invalidateQueries({ queryKey: queryKeys.service('CaseLink') })
}

function refused(error: unknown): void {
  if (error instanceof ApiError && error.kind === 'conflict')
    problem.value = t('caseDetail.links.already')
  else if (error instanceof ApiError && error.kind === 'notFound')
    problem.value = t('caseDetail.links.notFound')
  else
    problem.value =
      describeApiError(error, {
        failed: t('caseDetail.decide.refused'),
        refused: t('caseDetail.decide.refused'),
      })[0] ?? ''
}

const link = useMutation({
  mutationFn: () =>
    linksApi.link(props.detail.id, target.value as number, reason.value.trim() || null),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('caseDetail.links.linked'))
    refresh()
    emit('close')
  },
  onError: refused,
})

const unlink = useMutation({
  mutationFn: (otherCaseId: number) => linksApi.unlink(props.detail.id, otherCaseId),
  onMutate: () => {
    problem.value = ''
  },
  onSuccess: () => {
    toasts.success(t('caseDetail.links.unlinked'))
    refresh()
  },
  onError: refused,
})

function submit(): void {
  if (ready.value && !link.isPending.value) link.mutate()
}
</script>

<template>
  <DecideDialog
    :open="open"
    size="sm"
    :title="t('caseDetail.links.title')"
    :subtitle="subtitle"
    :problem="problem"
    :dirty="dirty"
    :loading="links.isPending.value"
    autofocus="[data-testid=case-links-number]"
    :icon="Link2"
    testid="case-links-dialog"
    @close="emit('close')"
  >
    <p class="text-sm text-base-content/70">{{ t('caseDetail.links.hint') }}</p>
    <p v-if="links.isError.value" key="failed" role="alert" class="text-sm">
      {{ t('caseDetail.links.failed') }}
    </p>
    <template v-else>
      <p
        v-if="(links.data.value ?? []).length === 0"
        key="empty"
        class="text-sm text-base-content/70"
        data-testid="case-links-empty"
      >
        {{ t('caseDetail.links.empty') }}
      </p>
      <ul v-else class="flex min-w-0 flex-col gap-1" data-testid="case-links-list">
        <li
          v-for="entry in links.data.value"
          :key="entry.otherCaseId"
          class="flex min-w-0 items-center gap-2 text-sm"
          :data-testid="`case-link-${entry.otherCaseId}`"
        >
          <RouterLink class="link" :to="`/cases/${entry.otherCaseId}`"
            ><bdi>{{ caseLabel(entry.otherCaseId) }}</bdi>
          </RouterLink>
          <span class="min-w-0 grow truncate" dir="auto" :title="entry.reason ?? ''">
            {{ entry.caseKeyValue ?? '' }}
            <span v-if="entry.reason" class="text-base-content/70">- {{ entry.reason }}</span>
          </span>
          <span v-if="entry.closedStatusId === 3" class="badge badge-ghost badge-sm">{{
            t('caseDetail.links.closed')
          }}</span>
          <button
            type="button"
            class="btn btn-ghost btn-xs btn-circle"
            :aria-label="t('caseDetail.links.unlink', { id: caseLabel(entry.otherCaseId) })"
            :disabled="unlink.isPending.value"
            :data-testid="`case-link-remove-${entry.otherCaseId}`"
            @click="unlink.mutate(entry.otherCaseId)"
          >
            <X class="size-3" aria-hidden="true" />
          </button>
        </li>
      </ul>

      <form id="case-links-form" class="flex min-w-0 flex-col" @submit.prevent="submit">
        <PanelCard compact class="min-w-0" :title="t('caseDetail.links.link')">
          <div class="flex min-w-0 flex-col gap-2">
            <input
              v-model="number"
              type="text"
              inputmode="numeric"
              class="input input-sm w-full"
              :placeholder="t('caseDetail.links.number')"
              :aria-label="t('caseDetail.links.number')"
              data-testid="case-links-number"
            />
            <input
              v-model="reason"
              type="text"
              class="input input-sm w-full"
              dir="auto"
              :maxlength="maximumReason"
              :placeholder="t('caseDetail.links.reason')"
              :aria-label="t('caseDetail.links.reason')"
              data-testid="case-links-reason"
            />
          </div>
        </PanelCard>
      </form>
    </template>

    <template #footer="{ dismiss }">
      <button type="button" class="btn btn-sm" data-testid="case-links-cancel" @click="dismiss">
        {{ t('caseDetail.decide.cancel') }}
      </button>
      <button
        type="submit"
        form="case-links-form"
        class="btn btn-sm btn-primary"
        :disabled="!ready || link.isPending.value"
        data-testid="case-links-add"
      >
        {{ t('caseDetail.links.link') }}
      </button>
    </template>
  </DecideDialog>
</template>
