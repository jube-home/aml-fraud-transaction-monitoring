/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

import {useApi} from '../api/useApi'

export const mapPermission = 82

export interface MapNode {
  id: string
  kind: string
  name: string
  detail: string | null
  enabled: boolean
  running: number
  runs24Hours: number
}

export interface MapEdge {
  from: string
  to: string
  label: string | null
}

export interface MapHost {
  hostKind: string
  hostName: string
  workflowName: string | null
  starts: string
  processKey: string
  enabled: boolean
  running: number
  runs24Hours: number
}

export interface ProcessMap {
  nodes: MapNode[]
  edges: MapEdge[]
  hosts: MapHost[]
}

export interface CaseState {
  caseId: number
  running: number
  waitingOnMe: boolean
}

export const mapKey = ['service', 'ProcessMap'] as const

export const mapApi = {
  get: (modelGuid?: string) =>
    useApi<ProcessMap>('/api/ProcessMap', {query: modelGuid ? {modelGuid} : undefined}),
  caseStates: (caseIds: number[]) =>
    useApi<CaseState[]>('/api/ProcessMap/CaseStates', {method: 'POST', body: caseIds}),
}

const tiers: Record<string, number> = {
  model: 0,
  workflow: 1,
  status: 2,
  form: 2,
  macro: 2,
  action: 2,
  hook: 2,
  process: 3,
}

export interface Placed extends MapNode {
  x: number
  y: number
}

export interface Layout {
  nodes: Placed[]
  edges: {from: Placed; to: Placed; label: string | null}[]
  width: number
  height: number
}

export const nodeWidth = 190
export const nodeHeight = 44
const columnGap = 70
const rowGap = 14

export function connectedNodes(map: ProcessMap): MapNode[] {
  const byId = new Map(map.nodes.map((node) => [node.id, node]))
  const keep = new Set<string>()

  for (const edge of map.edges) {
    if (byId.get(edge.to)?.kind === 'process' && byId.has(edge.from)) {
      keep.add(edge.from)
      keep.add(edge.to)
    }
  }

  let grew = true

  while (grew) {
    grew = false

    for (const edge of map.edges) {
      if (keep.has(edge.to) && !keep.has(edge.from) && byId.has(edge.from)) {
        keep.add(edge.from)
        grew = true
      }
    }
  }

  return map.nodes.filter((node) => keep.has(node.id))
}

export function layoutMap(map: ProcessMap, connectedOnly = true): Layout {
  const columns: MapNode[][] = [[], [], [], []]

  for (const node of connectedOnly ? connectedNodes(map) : map.nodes) columns[tiers[node.kind] ?? 2]!.push(node)

  const placed = new Map<string, Placed>()

  columns.forEach((column, tier) => {
    column.sort((a, b) => a.kind.localeCompare(b.kind) || a.name.localeCompare(b.name))
    column.forEach((node, row) => {
      placed.set(node.id, {
        ...node,
        x: tier * (nodeWidth + columnGap),
        y: row * (nodeHeight + rowGap),
      })
    })
  })

  const edges = map.edges.flatMap((edge) => {
    const from = placed.get(edge.from)
    const to = placed.get(edge.to)

    return from && to ? [{from, to, label: edge.label}] : []
  })

  const rows = Math.max(1, ...columns.map((column) => column.length))

  return {
    nodes: [...placed.values()],
    edges,
    width: 4 * nodeWidth + 3 * columnGap,
    height: rows * (nodeHeight + rowGap),
  }
}

export interface TreeLink {
  label: string
  process: string
  enabled: boolean
}

export interface TreeItem {
  id: string
  name: string
  links: TreeLink[]
}

export interface TreeGroup {
  kind: string
  items: TreeItem[]
}

export interface TreeWorkflow {
  id: string
  name: string
  attached: number
  groups: TreeGroup[]
}

export interface TreeModel {
  id: string
  name: string
  links: TreeLink[]
  workflows: TreeWorkflow[]
}

const groupOrder = ['status', 'form', 'macro', 'action', 'hook']

function linkOf(label: string | null, process: MapNode): TreeLink {
  const off = (label ?? '').endsWith(' (off)')

  return {label: (label ?? '').replace(/ \(off\)$/, ''), process: process.name, enabled: !off}
}

export function treeOf(map: ProcessMap, attachedOnly: boolean): TreeModel[] {
  const byId = new Map(map.nodes.map((node) => [node.id, node]))
  const out = new Map<string, {to: MapNode; label: string | null}[]>()

  for (const edge of map.edges) {
    const to = byId.get(edge.to)

    if (!to || !byId.has(edge.from)) continue
    if (!out.has(edge.from)) out.set(edge.from, [])
    out.get(edge.from)!.push({to, label: edge.label})
  }

  const linksOf = (id: string) =>
    (out.get(id) ?? []).filter((e) => e.to.kind === 'process').map((e) => linkOf(e.label, e.to))

  return map.nodes
    .filter((node) => node.kind === 'model')
    .map((model) => ({
      id: model.id,
      name: model.name,
      links: linksOf(model.id),
      workflows: (out.get(model.id) ?? [])
        .filter((e) => e.to.kind === 'workflow')
        .map((e) => {
          const children = (out.get(e.to.id) ?? []).filter((c) => groupOrder.includes(c.to.kind))
          const groups = groupOrder
            .map((kind) => ({
              kind,
              items: children
                .filter((c) => c.to.kind === kind)
                .map((c) => ({id: c.to.id, name: c.to.name, links: linksOf(c.to.id)}))
                .filter((item) => !attachedOnly || item.links.length > 0)
                .sort((a, b) => a.name.localeCompare(b.name)),
            }))
            .filter((group) => group.items.length > 0)

          return {
            id: e.to.id,
            name: e.to.name,
            attached: groups.reduce((n, g) => n + g.items.filter((i) => i.links.length > 0).length, 0),
            groups,
          }
        })
        .filter((workflow) => !attachedOnly || workflow.groups.length > 0),
    }))
}
