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
import {computed} from 'vue'
import {useI18n} from 'vue-i18n'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {Hourglass} from 'lucide-vue-next'
import {meQueryOptions} from '../../auth/me'
import {useToasts} from '../../stores/toasts'
import {formatWhen} from '../../process/instanceApi'
import {administerPermission, decisionAllKey, decisionApi, decisionKey} from './decisionApi'

const props = defineProps<{ caseId: number; userName: string }>()

const {t, locale} = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const pending = useQuery({
  queryKey: computed(() => decisionKey(props.caseId)),
  queryFn: () => decisionApi.pending(props.caseId),
  staleTime: 10_000,
  retry: false,
})

const rows = computed(() => (Array.isArray(pending.data.value) ? pending.data.value : []))

const administrator = computed(() => {
  const permissions = me.data.value?.permissions

  return Array.isArray(permissions) && permissions.includes(administerPermission)
})

function mayWithdraw(requester: string): boolean {
  return requester === props.userName || administrator.value
}

const withdraw = useMutation({
  mutationFn: (id: number) => decisionApi.withdraw(id, null),
  onSuccess: () => {
    toasts.success(t('caseDetail.decision.withdrawn'))
    void client.invalidateQueries({queryKey: decisionKey(props.caseId)})
    void client.invalidateQueries({queryKey: ['service', 'Case']})
    void client.invalidateQueries({queryKey: decisionAllKey(props.caseId)})
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <section v-if="rows.length > 0" class="flex flex-col gap-2" data-testid="decision-banner">
    <div
      v-for="request in rows"
      :key="request.id"
      class="alert alert-info alert-soft flex items-start gap-3"
      role="status"
      data-testid="decision-pending"
    >
      <Hourglass class="mt-0.5 size-5 shrink-0" aria-hidden="true"/>
      <div class="flex min-w-0 flex-1 flex-col gap-1">
        <span class="text-sm font-medium">
          {{ t('caseDetail.decision.banner', {kind: t(`caseDetail.decision.kinds.${request.kind}`)}) }}
        </span>
        <span class="text-xs">
          {{
            t('caseDetail.decision.askedBy', {
              user: request.requester,
              when: formatWhen(request.createdDate, locale),
            })
          }}
        </span>
      </div>
      <button
        v-if="mayWithdraw(request.requester)"
        type="button"
        class="btn btn-sm"
        :disabled="withdraw.isPending.value"
        data-testid="decision-withdraw"
        @click="withdraw.mutate(request.id)"
      >
        {{ t('caseDetail.decision.withdraw') }}
      </button>
    </div>
  </section>
</template>
