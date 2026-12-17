<!--  Copyright (C) 2022-present Jube Holdings Limited.

  This file is part of Jube™ software.

  Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
  as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
  Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
  of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

  You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
  see <https://www.gnu.org/licenses/>.
 -->

<script setup vapor lang="ts">
import DataGrid from '../components/DataGrid.vue'
import GridSection from '../components/GridSection.vue'
import type { GridColumn } from '../components/dataGridTypes'
import { directionFor } from '../i18n'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import { useFormat } from '../composables/useFormat'
import { changedPaths } from './drift'
import { confidenceTone, toneClass } from './format'
import { provenance, sectionIds, sectionLabels } from './sections'
import type { DriftEntry, IpRecord, SvirfdNarrativeGroup } from './types'
import { modeKeys } from './labels'
import PanelCard from '../components/PanelCard.vue'
import SvirfdFacts from './SvirfdFacts.vue'
import SvirfdMap from './SvirfdMap.vue'

const props = withDefaults(
  defineProps<{
    record: IpRecord
    headline?: string | null
    narrative?: SvirfdNarrativeGroup[]
    modeId?: number
    stored?: IpRecord | null
    storedAt?: string | null
    drift?: DriftEntry[] | null
    showMap?: boolean
    explainEmpty?: boolean
    rttChartSvg?: string | null
  }>(),
  { showMap: true, narrative: () => [] },
)

const { t, locale } = useI18n()
const { dateTime } = useFormat()

const brand = 'Svirfd'

const changed = computed(() => changedPaths(props.drift))

const privacyBadges = computed(() => {
  const { privacy, connection } = props.record

  return [
    { key: 'vpn', on: privacy.vpn === true, label: 'VPN' },
    { key: 'tor', on: privacy.tor === true, label: 'Tor' },
    { key: 'relay', on: privacy.relay === true, label: 'Relay' },
    {
      key: 'hosting',
      on: privacy.hosting === true || connection.hosting === true,
      label: 'Hosting',
    },
    { key: 'bogon', on: props.record.bogon, label: 'Bogon' },
  ].filter((badge) => badge.on)
})

const sectionSet: ReadonlySet<string> = new Set(sectionIds)

const orphans = computed(() => props.narrative.filter((group) => !sectionSet.has(group.id)))

function paragraphsOf(section: string): string[] {
  return props.narrative.filter((group) => group.id === section).flatMap((g) => g.paragraphs)
}

const chipClass: Record<string, string> = {
  measured: 'badge-primary badge-soft',
  prior: 'badge-accent badge-soft',
  plain: 'badge-ghost',
}

const direction = computed(() => directionFor(locale.value))
const dash = (value: unknown) => String(value ?? '–')
const driftColumns = computed<GridColumn[]>(() => [
  { field: 'path', title: t('svirfd.driftPath'), mono: true },
  { field: 'stored', title: t('svirfd.driftStored'), format: dash },
  { field: 'fresh', title: t('svirfd.driftFresh'), format: dash },
])
</script>

<template>
  <div class="flex min-w-0 flex-col gap-4" data-testid="svirfd-record">
    <header class="flex flex-col gap-2">
      <h2 class="font-mono text-lg font-semibold" data-testid="svirfd-ip">{{ record.ip }}</h2>
      <p v-if="headline" class="text-sm" data-testid="svirfd-headline">{{ headline }}</p>
      <p class="flex flex-wrap items-center gap-2">
        <span
          v-if="record.connection.networkType"
          class="badge badge-sm badge-soft badge-primary"
          >{{ record.connection.networkType }}</span
        >
        <span
          v-for="badge in privacyBadges"
          :key="badge.key"
          class="badge badge-sm badge-warning"
          >{{ badge.label }}</span
        >
        <span v-if="record.cloud" class="badge badge-sm badge-info badge-soft">{{
          record.cloud.provider
        }}</span>
        <span
          :class="['badge badge-sm', toneClass(confidenceTone(record.location.cityConfidence))]"
          >{{ record.location.cityConfidence }}</span
        >
        <span v-if="modeId" class="badge badge-sm badge-ghost">{{
          t('svirfd.answered', { mode: t(modeKeys[modeId] ?? 'svirfd.mode.auto') })
        }}</span>
      </p>
    </header>

    <GridSection v-if="drift" key="drift" :title="t('svirfd.driftTitle')">
      <template #actions>
        <span class="badge ms-auto" data-testid="svirfd-drift-count">{{
          t('svirfd.driftCount', { n: drift.length })
        }}</span>
      </template>
      <p v-if="storedAt" class="text-xs text-secondary">
        {{ t('svirfd.storedAt', { date: dateTime(storedAt) }) }}
      </p>
      <p v-if="drift.length === 0" class="text-sm" data-testid="svirfd-drift-none">
        {{ t('svirfd.driftNone') }}
      </p>
      <div v-else class="min-w-0" data-testid="svirfd-drift">
        <DataGrid
          auto-height
          :columns="driftColumns"
          :rows="drift"
          :direction="direction"
          :empty-text="t('svirfd.driftNone')"
          :label="t('svirfd.driftTitle')"
          row-key="path"
        />
      </div>
    </GridSection>

    <PanelCard v-if="showMap" key="map" :title="t('svirfd.map')" :level="2" compact>
      <SvirfdMap :record="record" :stored="stored ?? null" />
    </PanelCard>

    <PanelCard
      v-if="showMap && rttChartSvg"
      key="rtt"
      :title="t('svirfd.rttChart')"
      :level="2"
      compact
    >
      <img
        :src="`data:image/svg+xml;charset=utf-8,${encodeURIComponent(rttChartSvg)}`"
        :alt="t('svirfd.rttChart')"
        class="h-auto w-full max-w-3xl"
        data-testid="svirfd-rtt"
      />
    </PanelCard>

    <PanelCard
      v-if="orphans.length > 0"
      key="narrative"
      :title="t('svirfd.narrative')"
      :level="2"
      compact
    >
      <div class="flex flex-col gap-3 text-sm" data-testid="svirfd-narrative">
        <section v-for="group in orphans" :key="group.id">
          <h3 class="font-semibold">{{ group.title }}</h3>
          <p v-for="paragraph in group.paragraphs" :key="paragraph" class="mt-1">{{ paragraph }}</p>
        </section>
      </div>
    </PanelCard>

    <div class="grid min-w-0 gap-4 @3xl:grid-cols-2">
      <template v-for="section in sectionIds" :key="section">
        <PanelCard
          :title="t(sectionLabels[section] ?? 'svirfd.section.identity')"
          :level="2"
          compact
        >
          <template v-if="provenance(record, section)" #actions>
            <span
              :class="['badge badge-sm', chipClass[provenance(record, section)!.tone]]"
              :data-testid="`svirfd-chip-${section}`"
              >{{ provenance(record, section)!.label }}</span
            >
          </template>
          <SvirfdFacts :record="record" :section="section" :changed="changed" />
          <ul
            v-if="section === 'addressType' && record.addressType?.evidence?.length"
            class="mt-2 flex flex-col gap-1 border-t border-base-300 pt-2 text-sm"
            data-testid="svirfd-address-evidence"
          >
            <li v-for="item in record.addressType.evidence" :key="item.signal + item.detail">
              <span class="badge badge-ghost badge-sm me-2">{{ item.signal }}</span
              >{{ item.detail }}
              <span class="text-secondary">({{ item.supports }})</span>
            </li>
          </ul>
          <p
            v-if="explainEmpty && section === 'cloud' && !record.cloud"
            class="text-sm text-secondary"
            data-testid="svirfd-no-cloud-signal"
          >
            {{ t('svirfd.noCloudSignal') }}
          </p>
          <div
            v-if="paragraphsOf(section).length > 0"
            class="mt-2 flex flex-col gap-1 border-t border-base-300 pt-2 text-sm"
            :data-testid="`svirfd-narrative-${section}`"
          >
            <p v-for="paragraph in paragraphsOf(section)" :key="paragraph">{{ paragraph }}</p>
          </div>
        </PanelCard>
      </template>
    </div>

    <PanelCard
      v-if="record.location.evidence && record.location.evidence.length > 0"
      key="evidence"
      :title="t('svirfd.evidence')"
      :level="2"
      compact
    >
      <ul class="flex flex-col gap-1 text-sm" data-testid="svirfd-evidence">
        <li v-for="item in record.location.evidence" :key="item.source + item.detail">
          <span class="badge badge-ghost badge-sm me-2">{{ item.source }}</span
          >{{ item.detail }}
        </li>
      </ul>
    </PanelCard>

    <footer class="text-xs text-secondary" data-testid="svirfd-attribution">
      {{ t('svirfd.credit.before') }}
      <a class="link" href="https://svirfd.com" target="_blank" rel="noopener">{{ brand }}</a
      >{{ t('svirfd.credit.between') }}
      <a class="link" href="https://svirfd.com/terms" target="_blank" rel="noopener">{{
        t('svirfd.credit.terms')
      }}</a
      >{{ t('svirfd.credit.after') }}
    </footer>
  </div>
</template>
