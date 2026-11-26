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
import { computed, ref } from 'vue'
import { useFormat } from '../composables/useFormat'
import { useI18n } from 'vue-i18n'
import { useMutation, useQuery, useQueryClient } from '@tanstack/vue-query'
import {
  History,
  ListFilter,
  Lock,
  RotateCcw,
  Save,
  ShieldAlert,
  SlidersHorizontal,
} from 'lucide-vue-next'
import { ApiError } from '../api/useApi'
import { validationReasons } from '../api/problems'
import { hasPermission, meQueryOptions } from '../auth/me'
import FieldHelp from '../components/FieldHelp.vue'
import PromptAdditionsPanel from './PromptAdditionsPanel.vue'
import PanelCard from '../components/PanelCard.vue'
import { useToasts } from '../stores/toasts'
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
  settingActionKeys,
  settingType,
} from './askJoobySettingsApi'
import ApiAlert from '../components/ApiAlert.vue'
import { queryKeys } from '../api/queryKeys'

const { t } = useI18n()
const { dateTime } = useFormat()
const toasts = useToasts()
const client = useQueryClient()
const me = useQuery(meQueryOptions)

const allowed = computed(
  () =>
    hasPermission(me.data.value, readSettingsPermission) ||
    hasPermission(me.data.value, writeSettingsPermission),
)
const landlord = computed(() => me.data.value?.landlord === true)

const view = ref<'settings' | 'additions'>('settings')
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
  groupByCategory(
    (loaded.data.value?.settings ?? []).filter((setting) => matchesFilter(setting, filter.value)),
  ),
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
  if (error instanceof ApiError && (error.kind === 'validation' || error.kind === 'conflict')) {
    const reason = error.kind === 'validation' ? validationReasons(error, '')[0] : error.body

    if (typeof reason === 'string' && reason !== '') {
      errors.value = { ...errors.value, [setting.key]: reason }

      return
    }
  }

  toasts.apiError(error)
}

function done(setting: AskJoobySetting, message: string): void {
  toasts.success(message)
  errors.value = { ...errors.value, [setting.key]: '' }
  drafts.value = { ...drafts.value, [setting.key]: '' }
  notes.value = { ...notes.value, [setting.key]: '' }
  attempted.value = { ...attempted.value, [setting.key]: false }
  void client.invalidateQueries({ queryKey: queryKeys.service('AskJoobySetting') })
}

const save = useMutation({
  mutationFn: (setting: AskJoobySetting) =>
    askJoobySettingsApi.set(
      tenant.value,
      setting.key,
      draftOf(setting).trim(),
      notes.value[setting.key] ?? '',
      setting.latestVersion,
    ),
  onSuccess: (_, setting) => done(setting, t('askJoobySettings.saved')),
  onError: (error, setting) => failure(setting, error),
})

const reset = useMutation({
  mutationFn: (setting: AskJoobySetting) =>
    askJoobySettingsApi.reset(
      tenant.value,
      setting.key,
      notes.value[setting.key] ?? '',
      setting.latestVersion,
    ),
  onSuccess: (_, setting) => done(setting, t('askJoobySettings.resetDone')),
  onError: (error, setting) => failure(setting, error),
})

const revert = useMutation({
  mutationFn: ({ setting, version }: { setting: AskJoobySetting; version: number }) =>
    askJoobySettingsApi.revert(
      tenant.value,
      setting.key,
      version,
      notes.value[setting.key] ?? '',
      setting.latestVersion,
    ),
  onSuccess: (_, { setting }) => done(setting, t('askJoobySettings.revertDone')),
  onError: (error, { setting }) => failure(setting, error),
})

function submit(setting: AskJoobySetting): void {
  attempted.value = { ...attempted.value, [setting.key]: true }

  if (draftIssue(setting, draftOf(setting)) === null) save.mutate(setting)
}

function toggleHistory(setting: AskJoobySetting): void {
  historyKey.value = historyKey.value === setting.key ? null : setting.key
}

function when(value: string | null): string {
  if (value === null) return ''

  const date = new Date(value)

  return Number.isNaN(date.getTime()) ? value : dateTime(date)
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
  if (setting.secret)
    return setting.isSet ? t('askJoobySettings.secretSet') : t('askJoobySettings.secretNotSet')

  return setting.effectiveValue ?? t('askJoobySettings.notSet')
}
</script>

<template>
  <section class="flex min-w-0 flex-col gap-4" data-testid="adminAskJoobySettings-page">
    <h1 class="flex items-center gap-2 text-lg font-semibold">
      <SlidersHorizontal class="size-4" aria-hidden="true" />
      {{ t('askJoobySettings.title') }}
      <FieldHelp :label="t('askJoobySettings.title')" :text="t('askJoobySettings.hint')" />
    </h1>

    <div
      v-if="me.isPending.value"
      key="loading"
      class="flex flex-col gap-3"
      role="status"
      data-testid="settings-loading"
    >
      <span class="sr-only">{{ t('crud.loading') }}</span>
      <div class="skeleton h-24 w-full"></div>
      <div class="skeleton h-64 w-full"></div>
    </div>

    <div
      v-else-if="me.isSuccess.value && !allowed"
      key="denied"
      role="alert"
      class="alert alert-error"
      data-testid="settings-denied"
    >
      <ShieldAlert class="size-5" aria-hidden="true" />
      <span>{{ t('askJoobySettings.denied') }}</span>
    </div>

    <div v-if="allowed" role="tablist" class="tabs tabs-border" data-testid="settings-tabs">
      <button
        type="button"
        role="tab"
        class="tab"
        :class="{ 'tab-active': view === 'settings' }"
        :aria-selected="view === 'settings'"
        data-testid="settings-tab-settings"
        @click="view = 'settings'"
      >
        {{ t('askJoobySettings.tabSettings') }}
      </button>
      <button
        type="button"
        role="tab"
        class="tab"
        :class="{ 'tab-active': view === 'additions' }"
        :aria-selected="view === 'additions'"
        data-testid="settings-tab-additions"
        @click="view = 'additions'"
      >
        {{ t('promptAdditions.tab') }}
      </button>
    </div>

    <div v-if="allowed && view === 'additions'" key="additions" class="flex min-w-0 flex-col gap-4">
      <label v-if="landlord" class="flex flex-col gap-1">
        <span class="label text-xs">{{ t('askJoobySettings.tenant') }}</span>
        <input
          v-model="tenantText"
          type="text"
          inputmode="numeric"
          class="input input-sm w-56"
          :placeholder="t('promptAdditions.ownTenant')"
          data-testid="settings-tenant"
        />
      </label>
      <PromptAdditionsPanel :tenant="tenant" />
    </div>

    <div v-else-if="allowed" key="settings" class="flex min-w-0 flex-col gap-4">
      <PanelCard :title="t('payloadGrid.filters')" :level="2" compact>
        <template #icon>
          <ListFilter class="size-4" />
        </template>
        <template #actions>
          <span
            v-if="loaded.data.value"
            class="badge badge-sm badge-primary ms-auto"
            data-testid="settings-differ"
          >
            {{ t('askJoobySettings.differ', { count: overridden }) }}
          </span>
        </template>
        <div class="flex flex-wrap items-end gap-4">
          <label v-if="landlord" class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('askJoobySettings.tenant') }}</span>
            <input
              v-model="tenantText"
              type="text"
              inputmode="numeric"
              class="input input-sm w-56"
              :placeholder="t('askJoobySettings.everyTenant')"
              data-testid="settings-tenant"
            />
          </label>
          <label class="flex flex-col gap-1">
            <span class="label text-xs">{{ t('askJoobySettings.filter') }}</span>
            <input
              v-model="filter"
              type="search"
              class="input input-sm w-64"
              data-testid="settings-filter"
            />
          </label>
        </div>
        <p
          v-if="loaded.data.value"
          class="text-sm text-base-content/70"
          data-testid="settings-scope"
        >
          {{
            loaded.data.value.scope === 'Global'
              ? t('askJoobySettings.scopeGlobal')
              : t('askJoobySettings.scopeTenant', { tenant: loaded.data.value.tenantRegistryId })
          }}
          {{ t('askJoobySettings.takesEffect', { seconds: loaded.data.value.cacheSeconds }) }}
        </p>
      </PanelCard>

      <ApiAlert v-if="loaded.isError.value" key="failed" data-testid="settings-failed">
        {{ t('askJoobySettings.failed') }}
      </ApiAlert>

      <div
        v-else-if="loaded.isLoading.value"
        key="loading"
        class="skeleton h-64 w-full"
        role="status"
        :aria-label="t('crud.loading')"
        data-testid="settings-list-loading"
      ></div>

      <div v-else-if="loaded.data.value" key="groups" class="flex min-w-0 flex-col gap-4">
        <PanelCard
          v-for="group in groups"
          :key="group.category"
          :title="t(`askJoobySettings.categories.${group.category}`)"
          :level="2"
          flush
          :data-testid="`settings-group-${group.category}`"
        >
          <template #icon>
            <SlidersHorizontal class="size-4" />
          </template>
          <template #actions>
            <span class="badge badge-sm font-mono tabular-nums">{{ group.items.length }}</span>
          </template>

          <div
            v-for="setting in group.items"
            :key="setting.key"
            class="flex flex-col gap-2 border-t border-base-300 px-3 py-4 first:border-t-0"
            :data-testid="`settings-row-${setting.key}`"
          >
            <div class="flex flex-wrap items-center gap-2">
              <span
                v-if="isOverridden(setting)"
                class="size-2 rounded-full bg-primary"
                :title="t('askJoobySettings.overridden')"
                :data-testid="`settings-dot-${setting.key}`"
              ></span>
              <span :id="`settings-name-${setting.key}`" class="font-semibold">{{
                setting.label
              }}</span>
              <code class="font-mono text-xs text-base-content/70">{{ setting.key }}</code>
              <span
                class="badge badge-sm"
                :class="chipClass(setting.source)"
                :data-testid="`settings-source-${setting.key}`"
              >
                {{ t(`askJoobySettings.sources.${setting.source}`) }}
              </span>
              <span class="font-mono text-sm" :data-testid="`settings-value-${setting.key}`">{{
                shown(setting)
              }}</span>
              <Lock
                v-if="!setting.editable"
                class="size-3"
                aria-hidden="true"
                :data-testid="`settings-lock-${setting.key}`"
              />
              <span
                v-if="setting.restartRequired"
                class="badge badge-sm badge-outline"
                :data-testid="`settings-restart-${setting.key}`"
              >
                {{ t('askJoobySettings.restart') }}
              </span>
            </div>

            <p class="text-sm text-base-content/80">{{ setting.description }}</p>

            <p class="flex flex-wrap gap-x-3 gap-y-1 text-xs text-base-content/70">
              <span v-if="setting.default !== null">{{
                t('askJoobySettings.defaultIs', { value: setting.default })
              }}</span>
              <span v-if="rangeText(setting)">{{
                t('askJoobySettings.range', { range: rangeText(setting) })
              }}</span>
              <span
                v-if="setting.ceiling !== null"
                :data-testid="`settings-ceiling-${setting.key}`"
                >{{ t('askJoobySettings.ceiling', { value: setting.ceiling }) }}</span
              >
            </p>

            <p
              v-if="setting.note !== 'None'"
              role="alert"
              class="text-xs text-warning"
              :data-testid="`settings-note-${setting.key}`"
            >
              {{ t(`askJoobySettings.notes.${setting.note}`) }}
            </p>

            <div v-if="setting.editable" class="flex flex-wrap items-end gap-2">
              <label class="flex flex-col gap-1">
                <span :id="`settings-value-label-${setting.key}`" class="label text-xs">{{
                  t('ruleBuilder.value')
                }}</span>
                <select
                  v-if="setting.typeId === settingType.bool"
                  key="flag"
                  class="select select-sm w-32"
                  :value="draftOf(setting)"
                  :aria-labelledby="`settings-name-${setting.key} settings-value-label-${setting.key}`"
                  :data-testid="`settings-input-${setting.key}`"
                  @change="
                    drafts = {
                      ...drafts,
                      [setting.key]: ($event.target as HTMLSelectElement).value,
                    }
                  "
                >
                  <option v-for="flag in ['True', 'False']" :key="flag" :value="flag">
                    {{ flag }}
                  </option>
                </select>
                <input
                  v-else
                  key="text"
                  type="text"
                  class="input input-sm w-44"
                  :value="draftOf(setting)"
                  :aria-labelledby="`settings-name-${setting.key} settings-value-label-${setting.key}`"
                  :aria-invalid="issueOf(setting) !== null"
                  :data-testid="`settings-input-${setting.key}`"
                  @input="
                    drafts = { ...drafts, [setting.key]: ($event.target as HTMLInputElement).value }
                  "
                />
              </label>
              <label class="flex flex-col gap-1">
                <span class="label text-xs">{{ t('askJoobySettings.note') }}</span>
                <input
                  type="text"
                  maxlength="500"
                  class="input input-sm w-64"
                  :value="notes[setting.key] ?? ''"
                  :placeholder="t('askJoobySettings.notePlaceholder')"
                  :data-testid="`settings-note-input-${setting.key}`"
                  @input="
                    notes = { ...notes, [setting.key]: ($event.target as HTMLInputElement).value }
                  "
                />
              </label>
              <button
                type="button"
                class="btn btn-sm btn-primary"
                :disabled="!canWrite || save.isPending.value"
                :data-testid="`settings-save-${setting.key}`"
                @click="submit(setting)"
              >
                <Save class="size-4" aria-hidden="true" />
                {{ t('askJoobySettings.save') }}
              </button>
              <button
                v-if="isOverridden(setting)"
                type="button"
                class="btn btn-sm"
                :disabled="!canWrite || reset.isPending.value"
                :data-testid="`settings-reset-${setting.key}`"
                @click="reset.mutate(setting)"
              >
                <RotateCcw class="size-4" aria-hidden="true" />
                {{ t('askJoobySettings.reset') }}
              </button>
              <button
                type="button"
                class="btn btn-sm btn-ghost"
                :aria-expanded="historyKey === setting.key"
                :data-testid="`settings-history-${setting.key}`"
                @click="toggleHistory(setting)"
              >
                <History class="size-4" aria-hidden="true" />
                {{ t('askJoobySettings.history') }}
              </button>
            </div>

            <p
              v-if="issueOf(setting) !== null"
              role="alert"
              class="text-xs text-error"
              :data-testid="`settings-issue-${setting.key}`"
            >
              {{
                t(`askJoobySettings.issues.${issueOf(setting)}`, {
                  min: setting.min,
                  max: setting.max,
                  ceiling: setting.ceiling,
                })
              }}
            </p>
            <p
              v-if="errors[setting.key]"
              role="alert"
              class="text-xs text-error"
              :data-testid="`settings-error-${setting.key}`"
            >
              {{ errors[setting.key] }}
            </p>

            <div
              v-if="historyKey === setting.key"
              class="flex flex-col gap-1 rounded-field bg-base-200 p-3 text-sm"
              :data-testid="`settings-versions-${setting.key}`"
            >
              <p v-if="versions.length === 0" class="text-xs text-base-content/70">
                {{ t('askJoobySettings.noHistory') }}
              </p>
              <div
                v-for="version in versions"
                :key="version.version"
                class="flex flex-wrap items-center gap-2"
                :data-testid="`settings-version-${setting.key}-${version.version}`"
              >
                <span class="font-mono text-xs">{{ `v${version.version}` }}</span>
                <span class="badge badge-sm badge-outline">{{
                  t(settingActionKeys[version.actionId] ?? settingActionKeys[1]!)
                }}</span>
                <span>{{ version.value ?? t('askJoobySettings.defaultValue') }}</span>
                <span class="text-xs text-base-content/70">{{ version.createdUser }}</span>
                <span class="text-xs text-base-content/70">{{ when(version.createdDate) }}</span>
                <span v-if="version.revertedFromVersion !== null" class="text-xs">{{
                  t('askJoobySettings.revertedFrom', { version: version.revertedFromVersion })
                }}</span>
                <span v-if="version.changeNote" class="text-xs italic">{{
                  version.changeNote
                }}</span>
                <button
                  v-if="canWrite && setting.editable && version.value !== null"
                  type="button"
                  class="btn btn-xs"
                  :disabled="revert.isPending.value"
                  :data-testid="`settings-revert-${setting.key}-${version.version}`"
                  @click="revert.mutate({ setting, version: version.version })"
                >
                  {{ t('askJoobySettings.revert') }}
                </button>
              </div>
            </div>
          </div>
        </PanelCard>
      </div>
    </div>
  </section>
</template>
