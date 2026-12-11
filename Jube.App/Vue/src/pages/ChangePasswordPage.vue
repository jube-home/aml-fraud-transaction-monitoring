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
import { computed, reactive, ref } from 'vue'
import { useI18n } from 'vue-i18n'
import { useQuery } from '@tanstack/vue-query'
import { changePassword, readWirePasswordHash } from '../auth/authentication'
import { meQueryOptions } from '../auth/me'
import { readSignInMethods } from '../auth/methods'
import { failedPasswordRules } from '../auth/passwordPolicy'
import PasswordChecklist from '../auth/PasswordChecklist.vue'
import PasswordField from '../auth/PasswordField.vue'
import ApiAlert from '../components/ApiAlert.vue'
import PanelCard from '../components/PanelCard.vue'
import { pauseAppEvents } from '../events/appEvents'

type Problem =
  | { kind: 'mismatch' | 'weak' | 'invalid' | 'unavailable' }
  | { kind: 'rejected'; messages: string[] }

const { t } = useI18n()
const { data: me } = useQuery(meQueryOptions)

const form = reactive({ password: '', newPassword: '', repeatNewPassword: '' })
const busy = ref(false)
const done = ref(false)
const problem = ref<Problem>()

const scheme = useQuery({
  queryKey: computed(() => ['wirePasswordHash', me.value?.userName]),
  queryFn: () => readWirePasswordHash(me.value!.userName),
  enabled: computed(() => me.value?.canChangePassword === true),
  gcTime: 0,
})

const hashed = computed(() => scheme.data.value === true)
const failedRules = computed(() => failedPasswordRules(form.newPassword))
const complete = computed(
  () => form.password !== '' && form.newPassword !== '' && form.repeatNewPassword !== '',
)

const problemText = computed(() => {
  switch (problem.value?.kind) {
    case 'mismatch':
      return t('login.errors.mismatch')
    case 'weak':
      return t('login.errors.weak')
    case 'invalid':
      return t('changePassword.invalid')
    case 'rejected':
      return t('login.errors.rejected')
    default:
      return t('changePassword.unavailable')
  }
})

const messages = computed(() => (problem.value?.kind === 'rejected' ? problem.value.messages : []))

async function submit(): Promise<void> {
  if (busy.value || !complete.value || !me.value) return

  problem.value = undefined
  done.value = false

  if (form.newPassword !== form.repeatNewPassword) {
    problem.value = { kind: 'mismatch' }
    return
  }

  busy.value = true

  try {
    const userName = me.value.userName
    const wirePasswordHash = await readWirePasswordHash(userName)

    if (wirePasswordHash && failedRules.value.length > 0) {
      problem.value = { kind: 'weak' }
      return
    }

    const { passwordPublicKey } = await readSignInMethods()
    const resume = pauseAppEvents()

    try {
      const outcome = await changePassword(
        { userName, password: form.password, newPassword: form.newPassword },
        wirePasswordHash,
        passwordPublicKey,
      )

      if (outcome.kind === 'changed') {
        form.password = ''
        form.newPassword = ''
        form.repeatNewPassword = ''
        done.value = true
      } else if (outcome.kind === 'rejected') {
        problem.value = { kind: 'rejected', messages: outcome.messages }
      } else {
        problem.value = { kind: outcome.kind === 'invalid' ? 'invalid' : 'unavailable' }
      }
    } finally {
      resume()
    }
  } catch {
    problem.value = { kind: 'unavailable' }
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="mx-auto flex w-full max-w-xl flex-col gap-4">
    <h1 class="sr-only">{{ t('changePassword.title') }}</h1>
    <PanelCard :title="t('changePassword.title')">
      <ApiAlert
        v-if="me && !me.canChangePassword"
        kind="info"
        data-testid="change-password-unavailable"
      >
        {{ t('changePassword.notOffered') }}
      </ApiAlert>
      <form v-else class="flex flex-col gap-4" @submit.prevent="submit">
        <div
          v-if="problem"
          role="alert"
          class="alert alert-error alert-vertical items-start"
          data-testid="change-password-problem"
        >
          <span>{{ problemText }}</span>
          <ul v-if="messages.length" class="list-disc ps-5">
            <li v-for="message in messages" :key="message">{{ message }}</li>
          </ul>
        </div>
        <div
          v-if="done"
          role="status"
          class="alert alert-success"
          data-testid="change-password-done"
        >
          <span>{{ t('changePassword.done') }}</span>
        </div>
        <fieldset class="fieldset gap-4 p-0" :disabled="busy">
          <PasswordField
            id="change-existing"
            v-model="form.password"
            :label="t('changePassword.existing')"
            autocomplete="current-password"
          />
          <PasswordField
            id="change-new"
            v-model="form.newPassword"
            :label="t('login.change.newPassword')"
            autocomplete="new-password"
          />
          <PasswordChecklist
            v-if="hashed"
            :failed="failedRules"
            :touched="form.newPassword.length > 0"
          />
          <PasswordField
            id="change-repeat"
            v-model="form.repeatNewPassword"
            :label="t('login.change.repeatPassword')"
            autocomplete="new-password"
          />
        </fieldset>
        <button
          type="submit"
          class="btn btn-primary btn-sm self-end"
          :disabled="busy || !complete"
          data-testid="change-password-submit"
        >
          <span v-if="busy" class="loading loading-spinner loading-xs" aria-hidden="true"></span>
          {{ t('changePassword.submit') }}
        </button>
      </form>
    </PanelCard>
  </div>
</template>
