<!-- Copyright (C) 2022-present Jube Holdings Limited.

 This file is part of Jube™ software.

 Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 see <https://www.gnu.org/licenses/>.
-->

<script setup vapor lang="ts">
import {computed, ref, watch} from 'vue'
import {useI18n} from 'vue-i18n'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {hasPermission, meQueryOptions} from '../auth/me'
import {useToasts} from '../stores/toasts'
import {
  bindingApi,
  bindingKey,
  bindingPermission,
  blankBinding,
  kindStatus,
  type Binding,
} from './bindingApi'

const props = defineProps<{ kind: number; guid: string; decision: number }>()

const {t} = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)
const allowed = computed(() => hasPermission(me.data.value, bindingPermission))
const present = computed(() => props.guid !== undefined && props.guid !== '')

const found = useQuery({
  queryKey: computed(() => [...bindingKey, props.kind, props.guid, props.decision] as const),
  queryFn: () => bindingApi.get(props.kind, props.guid, props.decision),
  enabled: computed(() => allowed.value && present.value),
  retry: false,
})

const draft = ref<Binding>(blankBinding(props.kind, props.guid, props.decision))

watch(
  () => [found.data.value, props.kind, props.guid, props.decision] as const,
  ([binding]) => {
    draft.value = binding ? {...binding} : blankBinding(props.kind, props.guid, props.decision)
  },
  {immediate: true},
)

const deciding = computed(() => props.decision !== 0)
const approval = computed(() => props.decision === 9)
const exists = computed(() => (found.data.value?.id ?? 0) > 0)
const valid = computed(() => draft.value.definitionKey.trim().length > 0)

const save = useMutation({
  mutationFn: () =>
    bindingApi.save({
      ...draft.value,
      definitionKey: draft.value.definitionKey.trim(),
      expireAfterHours: approval.value
        ? null
        : typeof draft.value.expireAfterHours === 'number'
          ? draft.value.expireAfterHours
          : null,
      requiredApprovers: Math.min(10, Math.max(1, Number(draft.value.requiredApprovers) || 1)),
      allowOutside: approval.value ? draft.value.allowOutside : true,
    }),
  onSuccess: () => {
    toasts.success(t('processBinding.saved'))
    void client.invalidateQueries({queryKey: bindingKey})
    void client.invalidateQueries({queryKey: ['service', 'ProcessHook']})
  },
  onError: (error) => toasts.apiError(error),
})

const remove = useMutation({
  mutationFn: () => bindingApi.remove(props.kind, props.guid, props.decision),
  onSuccess: () => {
    toasts.success(t('processBinding.removed'))
    void client.invalidateQueries({queryKey: bindingKey})
    void client.invalidateQueries({queryKey: ['service', 'ProcessHook']})
  },
  onError: (error) => toasts.apiError(error),
})
</script>

<template>
  <section v-if="allowed && present" class="flex min-w-0 flex-col gap-2" data-testid="binding-panel">
    <h3 class="text-sm font-semibold">
      {{ deciding ? t('processBinding.decideTitle') : t('processBinding.title') }}
    </h3>
    <p v-if="deciding" class="text-base-content/70 text-sm">
      {{ t('processBinding.decideHint', {action: t(`processBinding.decideAction.${decision}`)}) }}
    </p>
    <p v-else class="text-base-content/70 text-sm">{{ t(`processBinding.hint.${kind}`) }}</p>

    <form class="flex max-w-xl flex-col gap-2" @submit.prevent="save.mutate()">
      <input v-model="draft.definitionKey" type="text" class="input input-sm" maxlength="64"
             :placeholder="t('processBinding.process')" :aria-label="t('processBinding.process')"
             data-testid="binding-process"/>

      <label class="flex items-center gap-2 text-sm">
        <input v-model="draft.enabled" type="checkbox" class="checkbox checkbox-sm" data-testid="binding-enabled"/>
        {{ t('processBinding.enabled') }}
      </label>

      <label v-if="!deciding" class="flex flex-col gap-1 text-sm">
        {{ t('processBinding.policyLabel') }}
        <select v-model.number="draft.completionPolicy" class="select select-sm w-72" data-testid="binding-policy">
          <option :value="0">{{ t('processBinding.policy.0') }}</option>
          <option :value="1">{{ t('processBinding.policy.1') }}</option>
          <option v-if="kind === kindStatus" :value="2">{{ t('processBinding.policy.2') }}</option>
        </select>
      </label>

      <label v-if="deciding" class="flex flex-col gap-1 text-sm">
        {{ t('processBinding.requiredLabel') }}
        <input v-model.number="draft.requiredApprovers" type="number" min="1" max="10" class="input input-sm w-24"
               data-testid="binding-required"/>
      </label>

      <label v-if="approval" class="flex items-center gap-2 text-sm">
        <input v-model="draft.allowOutside" type="checkbox" class="checkbox checkbox-sm"
               data-testid="binding-outside"/>
        {{ t('processBinding.outsideLabel') }}
      </label>

      <label v-if="deciding && !approval" class="flex flex-col gap-1 text-sm">
        {{ t('processBinding.expireLabel') }}
        <input v-model.number="draft.expireAfterHours" type="number" min="1" max="8760" class="input input-sm w-40"
               :placeholder="t('processBinding.expireHint')" data-testid="binding-expire"/>
      </label>

      <label v-if="!deciding" class="flex items-center gap-2 text-sm">
        <input v-model="draft.reEntrant" type="checkbox" class="checkbox checkbox-sm" data-testid="binding-reentrant"/>
        {{ t('processBinding.reEntrant') }}
      </label>

      <div class="flex gap-2">
        <button type="submit" class="btn btn-sm btn-primary" :disabled="!valid || save.isPending.value"
                data-testid="binding-save">
          {{ t('processBinding.save') }}
        </button>
        <button v-if="exists" type="button" class="btn btn-sm btn-error" :disabled="remove.isPending.value"
                data-testid="binding-remove" @click="remove.mutate()">
          {{ t('processBinding.remove') }}
        </button>
      </div>
    </form>
  </section>
</template>
