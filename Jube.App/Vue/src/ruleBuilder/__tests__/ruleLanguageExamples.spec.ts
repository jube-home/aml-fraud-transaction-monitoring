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

import { readFileSync, writeFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { filtersFromCompletions } from '../filters'
import { formatRuleText } from '../format'
import { localProblems } from '../intellisense/diagnostics'
import { buildVocabulary } from '../intellisense/typeResolver'
import { ruleText, validateRules } from '../ruleText'
import type { BuilderGroup, BuilderOperator, Completion, FieldDataType, RuleWord } from '../types'
import catalogue from './operatorCatalogue.snapshot.json'
import words from './ruleWords.snapshot.json'

interface Example {
  key: string
  kind: string
  form: 'builder' | 'coder'
  builderJson?: BuilderGroup
  text: string
}

const fixturesDirectory = resolve(process.cwd(), '..', '..', 'Jube.Tests', 'RuleParser', 'Fixtures')
const fixturePath = resolve(fixturesDirectory, 'rule-language-examples.json')
const document = JSON.parse(readFileSync(fixturePath, 'utf8')) as { entries: Example[] }
const model = JSON.parse(
  readFileSync(resolve(fixturesDirectory, 'example-model-vocabulary.json'), 'utf8'),
) as {
  payload: Record<string, string>
  inlineFunctions: Record<string, string>
  lists: string[]
  ttlCounters: string[]
  abstractions: string[]
  abstractionCalculations: string[]
  dictionaries: string[]
  sanctions: string[]
  activationRules: string[]
}

if (process.env.JubeRuleLanguageExamplesCapture === '1') {
  for (const entry of document.entries) {
    if (entry.form === 'coder') entry.text = formatRuleText(entry.text)
  }

  writeFileSync(fixturePath, `${JSON.stringify(document, null, 2)}\n`)
}

function completion(name: string, dataType: string): Completion {
  return {
    name,
    value: name,
    meta: dataType,
    score: 1,
    dataType: dataType as FieldDataType,
    group: name.split('.')[0]!,
  }
}

const fields: Completion[] = [
  ...Object.entries({ ...model.payload, ...model.inlineFunctions }).map(([name, type]) =>
    completion(`Payload.${name}`, type),
  ),
  ...model.lists.map((name) => completion(`List.${name}`, 'list')),
  ...model.ttlCounters.map((name) => completion(`TTLCounter.${name}`, 'double')),
  ...model.abstractions.map((name) => completion(`Abstraction.${name}`, 'double')),
  ...model.abstractionCalculations.map((name) =>
    completion(`AbstractionCalculation.${name}`, 'double'),
  ),
  ...model.dictionaries.map((name) => completion(`Dictionary.${name}`, 'double')),
  ...model.sanctions.map((name) => completion(`Sanction.${name}`, 'double')),
  ...model.activationRules.map((name) => completion(`Activation.${name}`, 'boolean')),
]

const builderContext = filtersFromCompletions(fields, catalogue as BuilderOperator[]).context
const general = buildVocabulary(words.general as RuleWord[])
const abstraction = buildVocabulary(words.abstraction as RuleWord[])
const builders = document.entries.filter((entry) => entry.form === 'builder')
const coders = document.entries.filter((entry) => entry.form === 'coder')

describe('rule language examples', () => {
  it('holds builder and coder entries', () => {
    expect(builders.length).toBeGreaterThanOrEqual(47)
    expect(coders.length).toBeGreaterThanOrEqual(51)
  })

  it.each(builders.map((entry) => [entry.key, entry] as const))(
    '%s renders in the browser exactly as stored',
    (_, entry) => {
      expect(validateRules(builderContext, entry.builderJson!)).toBeNull()
      expect(ruleText(builderContext, entry.builderJson!)).toBe(entry.text)
    },
  )

  it.each(coders.map((entry) => [entry.key, entry] as const))(
    '%s is already formatted',
    (_, entry) => {
      expect(formatRuleText(entry.text)).toBe(entry.text)
    },
  )

  it.each(document.entries.map((entry) => [entry.key, entry] as const))(
    '%s raises no local problem',
    (_, entry) => {
      const vocabulary = entry.kind === 'abstraction' ? abstraction : general

      expect(localProblems(entry.text, fields, vocabulary)).toEqual([])
    },
  )
})
