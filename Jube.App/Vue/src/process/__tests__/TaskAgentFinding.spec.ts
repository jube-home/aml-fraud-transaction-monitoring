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

import { afterEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, h } from 'vue'
import { mountWith, stubApi, type Harness } from '../../cases/checklist/__tests__/support'
import TaskAgentFinding from '../TaskAgentFinding.vue'

vi.mock('vue-router', () => ({
  RouterLink: defineComponent({
    props: { to: { type: [Object, String], default: '' } },
    setup:
      (_props, { slots }) =>
      () =>
        h('a', slots.default?.()),
  }),
}))

let harness: Harness | undefined
let api: ReturnType<typeof stubApi> | undefined

afterEach(() => {
  harness?.unmount()
  api?.restore()
  harness = undefined
  api = undefined
})

function detail(variables: { name: string; type: string; value: string }[]) {
  return {
    instance: {
      instanceId: 7,
      definitionKey: 'platform-health-review',
      businessKey: '3141',
      state: 'ACTIVE',
    },
    diagramXml: null,
    versionNumber: 1,
    activities: [],
    incidents: [],
    steps: [],
    variables,
    engineReachable: true,
  }
}

async function mountFor(variables: { name: string; type: string; value: string }[]) {
  api = stubApi([
    ['GET', /\/api\/ProcessInstance\/7$/, () => ({ status: 200, body: detail(variables) })],
  ])
  harness = await mountWith(TaskAgentFinding, { instanceId: 7 })
}

describe('TaskAgentFinding', () => {
  it('shows what the agent step answered and a link to its run', async () => {
    await mountFor([
      { name: 'assess_agentStatus', type: 'String', value: 'Completed' },
      {
        name: 'assess_answer',
        type: 'String',
        value: 'VERDICT: DEGRADED\nOne container keeps restarting.',
      },
      { name: 'assess_rootRunId', type: 'Integer', value: '39' },
    ])

    expect(harness!.byTestId('task-agent-answer')?.textContent).toContain(
      'One container keeps restarting.',
    )
    expect(harness!.byTestId('task-agent-run')).not.toBeNull()
    expect(harness!.byTestId('task-agent-unavailable')).toBeNull()
  })

  it('says plainly that Ask Jooby was not available when the step took the error route', async () => {
    await mountFor([
      { name: 'assess_agentStatus', type: 'String', value: 'Unavailable' },
      {
        name: 'assess_answer',
        type: 'String',
        value: 'Ask Jooby is not switched on for this installation, so an agent step cannot run.',
      },
    ])

    expect(harness!.byTestId('task-agent-unavailable')?.textContent).toContain(
      'Ask Jooby was not available',
    )
    expect(harness!.byTestId('task-agent-answer')).toBeNull()
  })

  it('warns that the agent did not finish when it wrapped up or ran out of budget', async () => {
    await mountFor([
      { name: 'assess_agentStatus', type: 'String', value: 'BudgetExhausted' },
      { name: 'assess_answer', type: 'String', value: 'Partial.' },
    ])

    expect(harness!.byTestId('task-agent-incomplete')?.textContent).toContain('BudgetExhausted')
    expect(harness!.byTestId('task-agent-answer')?.textContent).toContain('Partial.')
  })

  it('shows nothing for a process that had no agent step', async () => {
    await mountFor([{ name: 'score', type: 'Integer', value: '7' }])

    expect(harness!.byTestId('task-agent-finding')).toBeNull()
  })
})
