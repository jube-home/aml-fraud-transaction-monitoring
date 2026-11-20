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
import {computed, ref} from 'vue'
import {useI18n} from 'vue-i18n'
import {useMutation, useQuery, useQueryClient} from '@tanstack/vue-query'
import {Lock, SlidersHorizontal} from 'lucide-vue-next'
import {ApiError} from '../api/useApi'
import {hasPermission, meQueryOptions} from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import {useToasts} from '../stores/toasts'
import {
  askJoobySettingsApi,
  draftIssue,
  groupByCategory,
  isOverridden,
  matchesFilter,
  readSettingsPermission,
  settingsKey,
  versionsKey,
  writeSettingsPermission,
  type AskJoobySetting,
  type AskJoobySettingVersion,
} from './askJoobySettingsApi'

const {t, locale} = useI18n()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const allowed = computed(
  () => hasPermission(me.data.value, readSettingsPermission) || hasPermission(me.data.value, writeSettingsPermission),
)
const landlord = computed(() => me.data.value?.landlord === true)

const tenantText = ref('')
const tenant = computed<number | null>(() => {
  const parsed = Number.parseInt(tenantText.value, 10)

  return landlord.value && Number.isInteger(parsed) && parsed > 0 ? parsed : null
})

const loaded = useQuery({
  queryKey: computed(() => settingsKey(tenant.value)),
  queryFn: () => askJoobySettingsApi.list(tenant.value),
  enabled: allowed,
  retry: false,
})

const filter = ref('')
const drafts = ref<Record<string, string>>({})
const notes = ref<Record<string, string>>({})
const errors = ref<Record<string, string>>({})
const attempted = ref<Record<string, boolean>>({})
const historyKey = ref<string | null>(null)

const groups = computed(() =>
  groupByCategory((loaded.data.value?.settings ?? []).filter((setting) => matchesFilter(setting, filter.value))),
)
const overridden = computed(() => (loaded.data.value?.settings ?? []).filter(isOverridden).length)
const canWrite = computed(() => loaded.data.value?.canWrite === true)

const history = useQuery({
  queryKey: computed(() => versionsKey(tenant.value, historyKey.value ?? '')),
  queryFn: () => askJoobySettingsApi.versions(tenant.value, historyKey.value!),
  enabled: computed(() => historyKey.value !== null),
  retry: false,
})
const versions = computed<AskJoobySettingVersion[]>(() => history.data.value ?? [])

function draftOf(setting: AskJoobySetting): string {
  return drafts.value[setting.key] ?? setting.effectiveValue ?? ''
}

function issueOf(setting: AskJoobySetting) {
  return attempted.value[setting.key] ? draftIssue(setting, draftOf(setting)) : null
}

function failure(setting: AskJoobySetting, error: unknown): void {
  if (error instanceof ApiError && (error.kind === 'validation' || error.kind === 'conflict') && typeof error.body === 'string') {
    errors.value = {...errors.value, [setting.key]: error.body}

    return
  }

  toasts.apiError(error)
}

function done(setting: AskJoobySetting, message: string): void {
  toasts.success(message)
  errors.value = {...errors.value, [setting.key]: ''}
  drafts.value = {...drafts.value, [setting.key]: ''}
  notes.value = {...notes.value, [setting.key]: ''}
  attempted.value = {...attempted.value, [setting.key]: false}
  void client.invalidateQueries({queryKey: ['service', 'AskJoobySetting']})
}

const save = useMutation({
  mutationFn: (setting: AskJoobySetting) =>
    askJoobySettingsApi.set(tenant.value, setting.key, draftOf(setting).trim(), notes.value[setting.key] ?? '', setting.latestVersion),
  onSuccess: (_, setting) => done(setting, t('askJoobySettings.saved')),
  onError: (error, setting) => failure(setting, error),
})

const reset = useMutation({
  mutationFn: (setting: AskJoobySetting) =>
    askJoobySettingsApi.reset(tenant.value, setting.key, notes.value[setting.key] ?? '', setting.latestVersion),
  onSuccess: (_, setting) => done(setting, t('askJoobySettings.resetDone')),
  onError: (error, setting) => failure(setting, error),
})

const revert = useMutation({
  mutationFn: ({setting, version}: {setting: AskJoobySetting; version: number}) =>
    askJoobySettingsApi.revert(tenant.value, setting.key, version, notes.value[setting.key] ?? '', setting.latestVersion),
  onSuccess: (_, {setting}) => done(setting, t('askJoobySettings.revertDone')),
  onError: (error, {setting}) => failure(setting, error),
})

function submit(setting: AskJoobySetting): void {
  attempted.value = {...attempted.value, [setting.key]: true}

  if (draftIssue(setting, draftOf(setting)) === null) save.mutate(setting)
}

function toggleHistory(setting: AskJoobySetting): void {
  historyKey.value = historyKey.value === setting.key ? null : setting.key
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value)

  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale.value, {dateStyle: 'medium', timeStyle: 'short', timeZone: 'UTC'}).format(date)
}

function chipClass(source: AskJoobySetting['source']): string {
  return {
    Tenant: 'badge-primary',
    Global: 'badge-secondary',
    Environment: 'badge-accent',
    Default: 'badge-ghost',
  }[source]
}

function rangeText(setting: AskJoobySetting): string {
  if (setting.min === null || setting.max === null) return ''

  return `${setting.min} - ${setting.max}${setting.unit ? ` ${setting.unit}` : ''}`
}

function shown(setting: AskJoobySetting): string {
  if (setting.secret) return setting.isSet ? t('askJoobySettings.secretSet') : t('askJoobySettings.secretNotSet')

  return setting.effectiveValue ?? t('askJoobySettings.notSet')
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobySettings-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <SlidersHorizontal class="size-4" aria-hidden="true"/>
      {{ t('askJoobySettings.title') }}
      <FieldHelp :label="t('askJoobySettings.title')" :text="t('askJoobySettings.hint')"/>
    </h1>

    <p v-if="me.isSuccess.value && !allowed" role="alert" class="text-sm" data-testid="settings-denied">
      {{ t('askJoobySettings.denied') }}
    </p>

    <template v-else-if="allowed">
      <p v-if="loaded.isError.value" role="alert" class="alert alert-error text-sm" data-testid="settings-failed">
        {{ t('askJoobySettings.failed') }}
      </p>

      <template v-else-if="loaded.data.value">
        <div class="flex flex-wrap items-end gap-4">
          <label v-if="landlord" class="flex flex-col gap-1 text-sm">
            {{ t('askJoobySettings.tenant') }}
            <input v-model="tenantText" type="text" inputmode="numeric" class="input input-sm w-40"
                   :placeholder="t('askJoobySettings.everyTenant')" data-testid="settings-tenant"/>
          </label>
          <label class="flex flex-col gap-1 text-sm">
            {{ t('askJoobySettings.filter') }}
            <input v-model="filter" type="search" class="input input-sm w-64" data-testid="settings-filter"/>
          </label>
        </div>

        <p class="text-base-content/70 text-sm" data-testid="settings-scope">
          {{ loaded.data.value.scope === 'Global' ? t('askJoobySettings.scopeGlobal') : t('askJoobySettings.scopeTenant', {tenant: loaded.data.value.tenantRegistryId}) }}
          {{ t('askJoobySettings.takesEffect', {seconds: loaded.data.value.cacheSeconds}) }}
        </p>

        <p class="text-sm font-medium" data-testid="settings-differ">
          {{ t('askJoobySettings.differ', {count: overridden}) }}
        </p>

        <section v-for="group in groups" :key="group.category" class="flex flex-col gap-3" :data-testid="`settings-group-${group.category}`">
          <h2 class="border-base-300 border-b pb-1 text-base font-semibold">{{ t(`askJoobySettings.categories.${group.category}`) }}</h2>

          <article v-for="setting in group.items" :key="setting.key"
                   class="border-base-300 flex flex-col gap-2 rounded-lg border p-3" :data-testid="`settings-row-${setting.key}`">
            <div class="flex flex-wrap items-center gap-2">
              <span v-if="isOverridden(setting)" class="bg-primary size-2 rounded-full" :title="t('askJoobySettings.overridden')"
                    :data-testid="`settings-dot-${setting.key}`"></span>
              <span class="font-medium">{{ setting.label }}</span>
              <code class="text-base-content/70 text-xs">{{ setting.key }}</code>
              <span class="badge badge-sm" :class="chipClass(setting.source)" :data-testid="`settings-source-${setting.key}`">
                {{ t(`askJoobySettings.sources.${setting.source}`) }}
              </span>
              <span class="text-sm" :data-testid="`settings-value-${setting.key}`">{{ shown(setting) }}</span>
              <Lock v-if="!setting.editable" class="size-3" aria-hidden="true" :data-testid="`settings-lock-${setting.key}`"/>
              <span v-if="setting.restartRequired" class="badge badge-sm badge-outline" :data-testid="`settings-restart-${setting.key}`">
                {{ t('askJoobySettings.restart') }}
              </span>
            </div>

            <p class="text-base-content/80 text-sm">{{ setting.description }}</p>

            <p class="text-base-content/70 text-xs">
              <span v-if="setting.default !== null">{{ t('askJoobySettings.defaultIs', {value: setting.default}) }}</span>
              <span v-if="rangeText(setting)" class="ms-3">{{ t('askJoobySettings.range', {range: rangeText(setting)}) }}</span>
              <span v-if="setting.ceiling !== null" class="ms-3" :data-testid="`settings-ceiling-${setting.key}`">{{ t('askJoobySettings.ceiling', {value: setting.ceiling}) }}</span>
            </p>

            <p v-if="setting.note !== 'None'" role="alert" class="text-warning text-xs" :data-testid="`settings-note-${setting.key}`">
              {{ t(`askJoobySettings.notes.${setting.note}`) }}
            </p>

            <div v-if="setting.editable" class="flex flex-wrap items-end gap-2">
              <select v-if="setting.type === 'Bool'" class="select select-sm w-32" :value="draftOf(setting)"
                      :aria-label="setting.label" :data-testid="`settings-input-${setting.key}`"
                      @change="drafts = {...drafts, [setting.key]: ($event.target as HTMLSelectElement).value}">
                <option v-for="flag in ['True', 'False']" :key="flag" :value="flag">{{ flag }}</option>
              </select>
              <input v-else type="text" class="input input-sm w-44" :value="draftOf(setting)" :aria-label="setting.label"
                     :aria-invalid="issueOf(setting) !== null" :data-testid="`settings-input-${setting.key}`"
                     @input="drafts = {...drafts, [setting.key]: ($event.target as HTMLInputElement).value}"/>
              <input type="text" maxlength="500" class="input input-sm w-64" :value="notes[setting.key] ?? ''"
                     :placeholder="t('askJoobySettings.notePlaceholder')" :aria-label="t('askJoobySettings.note')"
                     :data-testid="`settings-note-input-${setting.key}`"
                     @input="notes = {...notes, [setting.key]: ($event.target as HTMLInputElement).value}"/>
              <button type="button" class="btn btn-sm btn-primary" :disabled="!canWrite || save.isPending.value"
                      :data-testid="`settings-save-${setting.key}`" @click="submit(setting)">
                {{ t('askJoobySettings.save') }}
              </button>
              <button v-if="isOverridden(setting)" type="button" class="btn btn-sm" :disabled="!canWrite || reset.isPending.value"
                      :data-testid="`settings-reset-${setting.key}`" @click="reset.mutate(setting)">
                {{ t('askJoobySettings.reset') }}
              </button>
              <button type="button" class="btn btn-sm btn-ghost" :data-testid="`settings-history-${setting.key}`" @click="toggleHistory(setting)">
                {{ t('askJoobySettings.history') }}
              </button>
            </div>

            <p v-if="issueOf(setting) !== null" role="alert" class="text-error text-xs" :data-testid="`settings-issue-${setting.key}`">
              {{ t(`askJoobySettings.issues.${issueOf(setting)}`, {min: setting.min, max: setting.max, ceiling: setting.ceiling}) }}
            </p>
            <p v-if="errors[setting.key]" role="alert" class="text-error text-xs" :data-testid="`settings-error-${setting.key}`">
              {{ errors[setting.key] }}
            </p>

            <div v-if="historyKey === setting.key" class="bg-base-200 flex flex-col gap-1 rounded p-2 text-sm" :data-testid="`settings-versions-${setting.key}`">
              <p v-if="versions.length === 0" class="text-base-content/70 text-xs">{{ t('askJoobySettings.noHistory') }}</p>
              <div v-for="version in versions" :key="version.version" class="flex flex-wrap items-center gap-2"
                   :data-testid="`settings-version-${setting.key}-${version.version}`">
                <span class="font-mono text-xs">{{ `v${version.version}` }}</span>
                <span class="badge badge-sm badge-outline">{{ t(`askJoobySettings.actions.${version.action}`) }}</span>
                <span>{{ version.value ?? t('askJoobySettings.defaultValue') }}</span>
                <span class="text-base-content/70 text-xs">{{ version.createdUser }}</span>
                <span class="text-base-content/70 text-xs">{{ when(version.createdDate) }}</span>
                <span v-if="version.revertedFromVersion !== null" class="text-xs">{{ t('askJoobySettings.revertedFrom', {version: version.revertedFromVersion}) }}</span>
                <span v-if="version.changeNote" class="text-xs italic">{{ version.changeNote }}</span>
                <button v-if="canWrite && setting.editable && version.value !== null" type="button" class="btn btn-xs"
                        :disabled="revert.isPending.value"
                        :data-testid="`settings-revert-${setting.key}-${version.version}`"
                        @click="revert.mutate({setting, version: version.version})">
                  {{ t('askJoobySettings.revert') }}
                </button>
              </div>
            </div>
          </article>
        </section>
      </template>
    </template>
  </section>
</template>
