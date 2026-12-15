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

import { describe, expect, it } from 'vitest'
import { baseCompile } from '@intlify/message-compiler'
import { readdirSync, readFileSync, statSync } from 'node:fs'
import { join } from 'node:path'

const localeDirectory = import.meta.dirname.replace(/__tests__$/, '')
const srcDirectory = join(localeDirectory, '..')

function flatten(value: unknown, prefix = ''): string[] {
  if (typeof value !== 'object' || value === null) return [prefix]

  return Object.entries(value).flatMap(([key, child]) =>
    flatten(child, prefix ? `${prefix}.${key}` : key),
  )
}

function sourceFiles(directory: string): string[] {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)

    if (statSync(path).isDirectory()) {
      return name === '__tests__' || name === 'locales' ? [] : sourceFiles(path)
    }

    return /\.(vue|ts)$/.test(name) ? [path] : []
  })
}

const locales = readdirSync(localeDirectory)
  .filter((name) => name.endsWith('.json'))
  .map((name) => ({
    name: name.replace('.json', ''),
    keys: flatten(JSON.parse(readFileSync(join(localeDirectory, name), 'utf8'))).sort(),
  }))

const english = locales.find((locale) => locale.name === 'en')!
const source = sourceFiles(srcDirectory)
  .map((path) => readFileSync(path, 'utf8'))
  .join('\n')

describe('locale files', () => {
  it.each(locales.filter((locale) => locale.name !== 'en'))(
    '$name has exactly the keys of en',
    ({ keys }) => {
      expect(keys.filter((key) => !english.keys.includes(key))).toEqual([])
      expect(english.keys.filter((key) => !keys.includes(key))).toEqual([])
    },
  )

  it.each(['en', 'pl', 'ar', 'ka', 'id', 'sv', 'ur', 'hi', 'fr', 'es'])(
    '%s has messages that all compile',
    (name) => {
      const messages = JSON.parse(
        readFileSync(join(localeDirectory, `${name}.json`), 'utf8'),
      ) as unknown
      const broken: string[] = []

      function walk(value: unknown, prefix: string): void {
        if (typeof value === 'string') {
          baseCompile(value, {
            onError: (error) => {
              broken.push(`${prefix}: ${error.message}`)
            },
          })

          return
        }

        if (typeof value === 'object' && value !== null) {
          for (const [key, child] of Object.entries(value))
            walk(child, prefix ? `${prefix}.${key}` : key)
        }
      }

      walk(messages, '')

      expect(broken).toEqual([])
    },
  )

  it('uses every key in en somewhere in the source', () => {
    const dynamicPrefixes = [
      'locale.',
      'graph.pattern.kind.',
      'adminHub.kinds.',
      'ruleBuilder.operators.',
      'ruleBuilder.groups.',
      'ruleBuilder.arguments.',
      'ruleTools.status.',
      'integrity.approvalKind.',
      'permissions.names.',
      'caseDetail.decide.closeReasons.',
      'cases.bulk.skip.',
      'notifications.dimensions.',
      'notifications.kinds.',
      'caseDetail.reports.states.',
      'erasure.states.',
      'erasure.refusals.',
      'governance.kinds.',
      'governance.tiers.',
      'governance.statuses.',
      'process.kinds.',
      'process.types.',
      'process.typeHints.',
      'processInstances.states.',
      'processSearch.state.',
      'processSearch.rowStates.',
      'processSearch.waiting.',
      'processDiagram.kinds.',
      'processDiagram.topics.',
      'processHooks.modes.',
      'processStatus.durations.',
      'processStatus.emissionStatuses.',
      'caseDetail.decision.kinds.',
      'caseDetail.decision.states.',
      'caseDetail.decision.outcome.',
      'caseDetail.decision.failed.',
      'caseDetail.decision.waiting',
      'processStatus.eventKinds.',
      'processMap.kinds.',
      'processMap.groups.',
      'processInstances.stepStatuses.',
      'process.statuses.',
      'process.do.',
      'process.done.',
      'environmentSettings.sources.',
      'archiveKeys.findings.severities.',
      'archiveKeys.states.',
      'archiveKeys.kinds.',
      'archiveKeys.requestKinds.',
      'archiveKeys.tile.',
      'firstResponder.states.',
      'firstResponder.severities.',
      'firstResponder.families.',
      'firstResponder.comparisons.',
      'firstResponder.verdicts.',
      'firstResponder.sources.',
      'firstResponder.units.',
      'firstResponder.start.choices.',
      'firstResponder.start.contrastChoices.',
      'firstResponder.departures.',
      'firstResponder.departureMeanings.',
      'firstResponder.thresholds.issues.',
      'firstResponder.thresholds.actions.',
      'replay.states.',
      'replay.verdicts.',
      'replay.outcomes.',
      'replay.dispositions.',
      'replay.advice.finding.',
      'replay.advice.action.',
      'replay.guide.',
      'replay.better.',
      'resolution.decisions.',
      'resolution.sources.',
      'entityRisk.tiers.',
      'entityRisk.sources.',
      'entityRisk.factors.',
      'governance.drifts.',
      'caseDetail.reports.kinds.',
      'caseDetail.agent.outcome.',
      'caseDetail.decide.sourceProblem.',
      'editor.kinds.',
      'editor.lint.',
      'editor.palette.',
      'editor.units.',
      'editor.outcomeIssue.',
      'editor.variableIssue.',
      'editor.tools.sources.',
      'editor.tools.types.',
      'askJoobySettings.categories.',
      'askJoobySettings.sources.',
      'askJoobySettings.notes.',
      'askJoobySettings.issues.',
      'askJoobySettings.actions.',
      'askJoobyBenchmark.areas.',
      'askJoobyBenchmark.dialects.',
      'askJoobyBenchmark.kinds.',
      'askJoobyBenchmark.outcomes.',
      'askJoobyBenchmark.recommendation.notes.',
      'askJoobyBenchmark.roles.',
      'askJoobyBenchmark.states.',
      'askJoobyBenchmark.tiers.',
      'askJoobyConversations.origins.',
      'askJoobyConversations.states.',
      'askJoobyConversations.runs.verdicts.',
      'askJoobyRuns.states.',
      'askJoobyRuns.stopReasons.',
      'askJoobyRuns.stages.',
      'askJoobyRuns.health.',
      'askJoobyRuns.healthExplain.',
      'askJoobyRuns.alignment.',
      'askJoobyRuns.tabs.',
      'askJoobyRuns.path.status.',
      'askJoobyRuns.path.reasons.',
      'askJoobyRuns.path.refusals.',
      'askJoobyRuns.path.kinds.',
      'askJoobyRuns.events.',
      'askJoobyRuns.control.result.',
      'turnHealth.levels.',
      'turnHealth.efforts.',
      'turnHealth.advice.',
      'turnHealth.meters.',
      'turnHealth.measures.',
      'turnHealth.reasons.',
      'reprocessing.interval.',
      'reprocessing.status.',
      'reprocessing.record.',
      'caseRisk.setting.',
      'models.holds.requestFilter.',
      'extractionSource.dataTypes.',
      'extractionSource.composition.kinds.',
      'extractionSource.composition.operators.',
      'extractionSource.composition.kindHelp.',
      'extractionSource.composition.missing.',
      'extractionSource.valueTypes.',
    ]

    const unused = english.keys.filter(
      (key) =>
        !source.includes(`'${key}'`) &&
        !dynamicPrefixes.some((prefix) => key.startsWith(prefix)) &&
        !(key.startsWith('askJooby.') && source.includes(`say('${key.slice(9)}'`)),
    )

    expect(unused).toEqual([])
  })

  it('declares a locale option for every locale file', () => {
    expect(locales.map((locale) => locale.name).sort()).toEqual(
      english.keys
        .filter((key) => key.startsWith('locale.'))
        .map((key) => key.slice(7))
        .sort(),
    )
  })

  it('references only keys that exist in en', () => {
    const referenced = [...source.matchAll(/\bt\('([a-zA-Z0-9_.]+)'/g)].map((match) => match[1]!)

    expect(referenced.filter((key) => !english.keys.includes(key))).toEqual([])
  })
})
