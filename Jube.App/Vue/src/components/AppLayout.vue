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
import { computed, defineAsyncComponent, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import { RouterLink, RouterView, useRoute, useRouter } from 'vue-router'
import { useI18n } from 'vue-i18n'
import { useQuery, useQueryClient } from '@tanstack/vue-query'
import { Menu } from 'lucide-vue-next'
import { hasPermission, meQueryOptions } from '../auth/me'
import { useSessionActions } from '../auth/session'
import { useSessionWarning } from '../auth/useSessionWarning'
import { startAppEvents, stopAppEvents } from '../events/appEvents'
import { notificationApi, notificationKeys } from '../notifications/api'
import { fromServer } from '../notifications/fromServer'
import { parseNotification, useNotificationStore } from '../notifications/notifications'
import { visibleMenu } from '../layout/menu'
import { platformHeld } from '../platformHold/platformHoldState'
import { usePlatformHoldWatch } from '../platformHold/usePlatformHoldWatch'
import { useJoobyContextStore } from '../stores/joobyContext'
import { noteSessionExpiry, sessionExpiresAt } from '../auth/sessionExpiry'
import AccountMenu from './AccountMenu.vue'
import SideMenuItem from './SideMenuItem.vue'
import NotificationBell from './NotificationBell.vue'
import TenantSwitcher from './TenantSwitcher.vue'
import CommandPalette from '../hotkeys/CommandPalette.vue'
import { openHotkeyHelp } from '../hotkeys/dispatcher'
import HotkeyHost from '../hotkeys/HotkeyHost.vue'
import { useCommands } from '../hotkeys/useHotkey'
import { useTypeModelPrefetch } from '../api/useTypeModelPrefetch'
import { useDashboardPrefetch } from '../dashboard/prefetchDashboards'
import { queryKeys } from '../api/queryKeys'
import { formModelApi } from '../formModel/api'
import { useFormModels } from '../formModel/useFormModels'
import { modelArea } from '../story/path'
import { dashboardApi } from '../dashboard/api'
import { graphApi } from '../graph/api'
import { paletteUsed } from '../hotkeys/commands'
import { useSlots } from '../hotkeys/slots'
import { innerTargets, modelPageTargets, viewTargets } from '../layout/innerTargets'
import { navigationTargets } from '../layout/navigationTargets'
import { documentationAddress } from '../layout/documentation'
import { legalHolder, legalRegistered } from '../layout/legalNotice'

const loadLauncher = () => import('../askjooby/JoobyLauncher.vue')
const loadWidget = () => import('../askjooby/JoobyWidget.vue')
const JoobyLauncher = defineAsyncComponent({ loader: loadLauncher, onError: () => undefined })
const JoobyWidget = defineAsyncComponent({ loader: loadWidget, onError: () => undefined })

const { t } = useI18n()
const { expire } = useSessionActions()
const { data: me } = useQuery(meQueryOptions)
const route = useRoute()
const router = useRouter()
const client = useQueryClient()
const notifications = useNotificationStore()
const joobyContext = useJoobyContextStore()
const session = useSessionWarning()
const registeredMark = '®'
const sessionMinutes = computed(() =>
  session.remainingMs.value === undefined
    ? undefined
    : Math.ceil(session.remainingMs.value / 60_000),
)

const platformHold = usePlatformHoldWatch()

const held = computed(() => platformHeld.value)
const signedIn = computed(() => me.value !== undefined && platformHold.clear.value && !held.value)
useTypeModelPrefetch(signedIn)
useDashboardPrefetch(computed(() => signedIn.value && hasPermission(me.value, 28, 1)))

const showWidget = computed(
  () => me.value !== undefined && route.name !== 'askJooby' && !held.value,
)
const pageLabel = computed(() => {
  const key = route.meta.titleKey

  return key ? t(key) : ''
})

watch(
  showWidget,
  (visible) => {
    if (!visible) return
    const preload = () => {
      void loadLauncher().catch(() => undefined)
      void loadWidget().catch(() => undefined)
    }
    if (typeof requestIdleCallback === 'function') requestIdleCallback(preload)
    else setTimeout(preload, 0)
  },
  { immediate: true },
)

watch(
  () => [route.fullPath, route.name] as const,
  ([, name], previous) => {
    if (route.name === 'askJooby') return

    joobyContext.setRoute(
      {
        routeName: String(route.name ?? 'default'),
        path: route.path,
        title: pageLabel.value || undefined,
        params: Object.keys(route.params).length > 0 ? { ...route.params } : undefined,
        query: Object.keys(route.query).length > 0 ? { ...route.query } : undefined,
      },
      previous === undefined || previous[1] !== name,
    )
  },
  { immediate: true },
)

watch(
  pageLabel,
  (label) => {
    document.title = label ? `${label} - ${t('app.name')}` : t('app.name')
  },
  { immediate: true },
)

const serverNotifications = useQuery({
  queryKey: notificationKeys.all,
  queryFn: notificationApi.list,
  enabled: computed(() => !held.value),
  refetchInterval: 60_000,
  refetchOnWindowFocus: true,
})

watch(
  () => serverNotifications.data.value,
  (list) => {
    if (list) notifications.replace(list.map((item) => fromServer(item, t)))
  },
  { immediate: true },
)

onMounted(() => {
  startAppEvents({
    client,
    onNotification: (payload) => {
      const notification = parseNotification(payload)

      if (notification) notifications.receive(notification)
    },
    onRevoked: () => void expire(),
  })
})

const items = computed(() => visibleMenu(me.value))

const { slots } = useSlots()
const reaches = (routeName: string) =>
  !held.value && items.value.some((item) => item.routeName === routeName)
const recordsWanted = computed(
  () =>
    paletteUsed.value ||
    Object.values(slots.value).some((slot) =>
      /^go\.(models|visualisation|graph)\./.test(slot?.id ?? ''),
    ),
)

const { models: formModels } = useFormModels(() => recordsWanted.value && reaches('models'))
const modelForm = computed(() => formModels.value.find((candidate) => candidate.area === modelArea))
const modelRows = useQuery({
  queryKey: queryKeys.formRecords(modelArea, undefined),
  queryFn: () => formModelApi.records(modelForm.value!, undefined),
  enabled: computed(
    () => recordsWanted.value && reaches('models') && modelForm.value !== undefined,
  ),
  retry: false,
})
const dashboards = useQuery({
  queryKey: queryKeys.visualisationDirectory(),
  queryFn: () => dashboardApi.directory(),
  enabled: computed(() => recordsWanted.value && reaches('visualisation')),
  retry: false,
})
const graphs = useQuery({
  queryKey: queryKeys.graphDirectory(),
  queryFn: () => graphApi.directory(),
  enabled: computed(() => recordsWanted.value && reaches('graph')),
  retry: false,
})

function recordPages() {
  const rows = modelRows.data.value

  return [
    ...(me.value && modelForm.value && reaches('models') && Array.isArray(rows)
      ? modelPageTargets(modelForm.value, rows, me.value)
      : []),
    ...(reaches('visualisation')
      ? viewTargets(
          'visualisation',
          'visualisationView',
          'nav.visualisation',
          dashboards.data.value,
        )
      : []),
    ...(reaches('graph') ? viewTargets('graph', 'graphView', 'nav.graph', graphs.data.value) : []),
  ]
}

useCommands(() => [
  {
    id: 'documentation',
    title: t('shell.documentation'),
    group: t('palette.group.navigate'),
    run: () => void window.open(documentationAddress, '_blank', 'noopener'),
  },
  {
    id: 'shortcuts',
    title: t('hotkeys.help'),
    group: t('hotkeys.group.global'),
    hotkey: '?',
    run: openHotkeyHelp,
  },
  ...pageCommands(),
])

function pageCommands() {
  const pages = navigationTargets(items.value, me.value)
  const inner = [
    ...innerTargets(
      pages.map((target) => target.routeName),
      me.value,
    ),
    ...recordPages(),
  ]

  return [
    ...pages.map((target) => ({
      id: `go.${target.routeName}`,
      title: t('palette.goTo', {
        name: target.labelKey ? t(target.labelKey) : (target.label ?? target.routeName),
      }),
      group: t('palette.group.navigate'),
      run: () => void router.push({ name: target.routeName }),
    })),
    ...inner.map((target) => ({
      id: `go.${target.id}`,
      title: t('palette.goTo', {
        name: [
          ...target.titleKeys.map((key) => t(key)),
          ...(target.names ?? []),
          ...(target.nameKey ? [t(target.nameKey)] : []),
        ].join(': '),
      }),
      searchOnly: target.searchOnly,
      group: t('palette.group.navigate'),
      keywords: target.keywordKeys?.map((key) => t(key)).join(' '),
      run: () =>
        void router.push({ name: target.routeName, query: target.query, params: target.params }),
    })),
  ]
}

const sidebarKey = 'jube.sidebar'
const readSidebar = (): boolean => {
  try {
    return localStorage.getItem(sidebarKey) !== 'closed'
  } catch {
    return true
  }
}
const sidebarOpen = ref(readSidebar())
const mobileOpen = ref(false)

function toggleSidebar(): void {
  if (typeof matchMedia === 'function' && matchMedia('(min-width: 64rem)').matches) {
    sidebarOpen.value = !sidebarOpen.value

    try {
      localStorage.setItem(sidebarKey, sidebarOpen.value ? 'open' : 'closed')
    } catch {
      return
    }

    return
  }

  mobileOpen.value = !mobileOpen.value
}

watch(
  () => route.fullPath,
  () => {
    mobileOpen.value = false
  },
)
const maxTimer = 2 ** 31 - 1

let timer: ReturnType<typeof setTimeout> | undefined

watch(
  me,
  (value) => {
    noteSessionExpiry(value?.sessionExpiry)
  },
  { immediate: true },
)

watch(
  sessionExpiresAt,
  (at) => {
    clearTimeout(timer)

    if (at === undefined) return

    timer = setTimeout(() => void expire(), Math.min(Math.max(at - Date.now(), 0), maxTimer))
  },
  { immediate: true },
)

onBeforeUnmount(() => {
  clearTimeout(timer)
  stopAppEvents()
})
</script>

<template>
  <div class="drawer" :class="{ 'lg:drawer-open': sidebarOpen }" @keydown.esc="mobileOpen = false">
    <input
      id="app-drawer"
      type="checkbox"
      class="drawer-toggle"
      aria-hidden="true"
      tabindex="-1"
      :checked="mobileOpen"
      @change="mobileOpen = ($event.target as HTMLInputElement).checked"
    />
    <div class="drawer-content flex h-dvh min-h-0 min-w-0 flex-col bg-base-200 text-base-content">
      <a
        href="#main"
        class="btn btn-primary btn-sm absolute -translate-y-full focus:translate-y-0 focus:z-50"
      >
        {{ t('app.skipToContent') }}
      </a>
      <header
        class="navbar relative gap-1 border-b-2 border-accent bg-base-100 px-2 sm:gap-2 sm:px-4"
      >
        <div class="navbar-start w-auto flex-none gap-1">
          <button
            type="button"
            class="btn btn-ghost btn-sm btn-square"
            :aria-label="t('shell.toggleMenu')"
            :aria-expanded="mobileOpen || sidebarOpen"
            aria-controls="app-sidebar"
            data-testid="sidebar-toggle"
            @click="toggleSidebar"
          >
            <Menu aria-hidden="true" class="size-5" />
          </button>
          <RouterLink :to="{ name: 'askJooby' }" class="px-1 py-2">
            <span
              role="img"
              :aria-label="t('app.name')"
              class="block aspect-[1640/616] h-6 bg-(--color-logo) mask-[url(/jube-wordmark.png)] mask-contain mask-center mask-no-repeat"
            ></span>
          </RouterLink>
          <span
            class="-ms-1 shrink-0 -translate-y-1.5 cursor-default text-xs leading-none text-base-content"
            dir="ltr"
            translate="no"
            role="img"
            :title="legalRegistered"
            :aria-label="legalRegistered"
            data-testid="legal-mark"
            >{{ registeredMark }}</span
          >
        </div>
        <span
          v-if="pageLabel"
          class="badge badge-soft badge-primary hidden font-mono md:inline-flex"
          data-testid="page-label"
          >{{ pageLabel }}</span
        >
        <JoobyLauncher v-if="showWidget" />
        <div class="navbar-end flex-1 gap-0 sm:gap-1">
          <CommandPalette v-if="!held" />
          <NotificationBell v-if="!held" />
          <AccountMenu v-if="me" :me="me" />
          <TenantSwitcher v-if="me?.landlord" :current="me.tenantRegistryId" />
        </div>
      </header>
      <div class="relative flex min-h-0 min-w-0 flex-1">
        <main id="main" class="min-h-0 min-w-0 flex-1 overflow-y-auto p-4">
          <RouterView />
        </main>
        <JoobyWidget v-if="showWidget" />
      </div>
      <footer
        class="flex min-h-7 flex-none items-center justify-between gap-3 border-t border-base-300 bg-base-100 px-4 text-xs text-base-content/80"
        data-testid="shell-footer"
      >
        <span class="truncate" dir="ltr" translate="no" data-testid="legal-holder">{{
          legalHolder
        }}</span>
        <span
          v-if="sessionMinutes !== undefined"
          class="flex shrink-0 items-center gap-2"
          :class="{ 'font-medium text-warning-content': session.warning.value }"
          :role="session.warning.value ? 'alert' : undefined"
          data-testid="session-remaining"
        >
          <span
            class="rounded px-1.5 py-0.5"
            :class="{ 'bg-warning': session.warning.value }"
            data-testid="session-countdown"
            >{{
              sessionMinutes <= 1
                ? t('shell.sessionRemainingUnderMinute')
                : t('shell.sessionRemaining', { minutes: sessionMinutes })
            }}</span
          >
          <button
            v-if="session.warning.value"
            type="button"
            class="btn btn-warning btn-xs"
            data-testid="session-extend"
            :disabled="session.extending.value"
            @click="session.extend()"
          >
            {{ t('shell.extendSession') }}
          </button>
        </span>
      </footer>
    </div>
    <div class="drawer-side z-40 transition-none **:transition-none">
      <div
        v-show="mobileOpen"
        class="drawer-overlay"
        aria-hidden="true"
        @click="mobileOpen = false"
      ></div>
      <aside id="app-sidebar" class="min-h-full w-72 border-e border-base-300 bg-base-100">
        <nav :aria-label="t('nav.label')">
          <ul class="menu w-full p-2">
            <SideMenuItem v-for="node in items" :key="node.key" :node="node" />
          </ul>
        </nav>
      </aside>
    </div>
    <HotkeyHost />
  </div>
</template>
