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
import {
  activityHtml,
  attachmentsHtml,
  extractSvgBlocks,
  metaHtml,
  neutraliseMarkdownImages,
  parsePlan,
  planHtml,
  svgDiagramHtml,
  unwrapMarkdownBlocks,
  withoutSvgBlocks,
} from '../render'

describe('activityHtml', () => {
  it('escapes the text and the detail', () => {
    const html = activityHtml('Step', '<b>x</b>', '<script>alert(1)</script>', null, null)

    expect(html).not.toContain('<script>')
    expect(html).not.toContain('<b>')
    expect(html).toContain('&lt;script&gt;')
  })

  it('is a disclosure only when there is detail', () => {
    expect(activityHtml('Step', 'a', 'b', null, null)).toContain('<details')
    expect(activityHtml('Step', 'a', null, null, null)).not.toContain('<details')
  })

  it('draws the tool icon when one is known', () => {
    expect(activityHtml('Step', 'a', null, 3, null)).toContain('jooby-tool-icon')
    expect(activityHtml('Step', 'a', null, 99999, null)).not.toContain('jooby-tool-icon')
  })
})

describe('activityHtml agent banners', () => {
  it('gives each boundary kind its own class and glyph', () => {
    expect(activityHtml('Delegation', 'Launching Zubr', null, null, null)).toContain(
      'jooby-banner-avatar',
    )

    for (const kind of ['Handoff', 'Validation', 'Revision', 'Guard'] as const) {
      const html = activityHtml(kind, 'x', null, null, null)

      expect(html).toContain(`jooby-activity-${kind.toLowerCase()}`)
      expect(html).toContain('jooby-banner-glyph')
    }
  })

  it('shows Jadek the same way whether it is checking or asking for a revision', () => {
    const glyphOf = (html: string) => html.match(/<svg class="jooby-banner-glyph".*?<\/svg>/)?.[0]

    expect(glyphOf(activityHtml('Validation', 'x', null, null, null))).toBe(
      glyphOf(activityHtml('Revision', 'x', null, null, null)),
    )
  })

  it('leaves an ordinary step with its tool icon and no banner glyph', () => {
    expect(activityHtml('Step', 'x', null, 3, null)).not.toContain('jooby-banner-glyph')
  })
})

describe('metaHtml pills', () => {
  it('puts the time and each statistic in its own pill', () => {
    const html = metaHtml({
      timestamp: '2026-10-20T10:00:00Z',
      stats: { inputTokens: 5, outputTokens: 7, durationMs: 1500 },
    })

    expect(html.match(/class="jooby-pill"/g)).toHaveLength(4)
    expect(html).toContain('>↑5<')
    expect(html).toContain('>1.5s<')
  })
})

describe('metaHtml', () => {
  it('offers feedback only for a message that can have it', () => {
    expect(metaHtml({ messageId: 7 })).toContain('data-message-id="7"')
    expect(metaHtml({ messageId: null })).not.toContain('jooby-feedback')
  })

  it('offers the not what I asked flag only for a message that can be flagged and escapes its label', () => {
    expect(metaHtml({ messageId: 7 })).toContain('class="jooby-flag" data-message-id="7"')
    expect(metaHtml({ messageId: null })).not.toContain('jooby-flag')
    expect(metaHtml({ messageId: 7, labels: { good: 'g', bad: 'b', flag: '<b>x</b>' } })).toContain(
      '&lt;b&gt;x&lt;/b&gt;',
    )
  })

  it('does not disable the flag when the thumbs are chosen', () => {
    expect(metaHtml({ messageId: 7, chosen: true })).toMatch(
      /class="jooby-flag" data-message-id="7">/,
    )
  })

  it('locks both buttons once an answer is chosen', () => {
    const html = metaHtml({ messageId: 7, chosen: true })

    expect(html.match(/ disabled/g)).toHaveLength(2)
    expect(html).toContain('jooby-feedback-chosen')
  })
})

describe('attachmentsHtml', () => {
  it('escapes names and links to the file endpoint', () => {
    const html = attachmentsHtml([{ id: 4, name: '"><x>.csv' }], (id) => `/files/${id}`)

    expect(html).toContain('href="/files/4"')
    expect(html).not.toContain('"><x>')
  })

  it('draws an image attachment as a linked image with an escaped name', () => {
    const html = attachmentsHtml(
      [{ id: 4, name: '"><script>.png', kind: 'Image' }],
      (id) => `/files/${id}`,
    )

    expect(html).toContain('<img class="jooby-attachment-image" src="/files/4"')
    expect(html).toContain('href="/files/4"')
    expect(html).not.toContain('<script>')
    expect(html).not.toContain('jooby-chip')
  })

  it('keeps a document a chip and an image without an address a chip', () => {
    expect(attachmentsHtml([{ id: 1, name: 'a.pdf', kind: 'Pdf' }], () => '/f')).toContain(
      'jooby-chip',
    )
    expect(attachmentsHtml([{ id: 1, name: 'a.png', kind: 'Image' }])).not.toContain('<img')
  })
})

describe('svgDiagramHtml', () => {
  it('embeds only a whole svg document as an image', () => {
    expect(svgDiagramHtml('d', '<svg viewBox="0 0 1 1"></svg>')).toContain('data:image/svg+xml')
    expect(svgDiagramHtml('d', '<div><svg></svg></div>')).toBeUndefined()
    expect(svgDiagramHtml('d', '<svg>')).toBeUndefined()
  })
})

describe('neutraliseMarkdownImages', () => {
  it('removes inline remote images so a reply cannot make the browser call out', () => {
    const out = neutraliseMarkdownImages('see ![chart](https://evil.example/p.png?d=secret) now')

    expect(out).not.toContain('evil.example')
    expect(out).toContain('[image removed: chart]')
  })

  it('removes reference style, empty alt and data uri images', () => {
    expect(neutraliseMarkdownImages('![a][r]\n\n[r]: https://evil.example/x')).toContain(
      '[image removed: a]',
    )
    expect(neutraliseMarkdownImages('![](http://evil.example/x)')).toBe('[image removed]')
    expect(neutraliseMarkdownImages('![x](data:image/svg+xml;base64,AAAA)')).not.toContain('data:')
  })

  it('keeps images served from this same origin', () => {
    const origin = 'https://jube.example'

    expect(neutraliseMarkdownImages('![c](/api/AskJooby/1/Files/2)', origin)).toBe(
      '![c](/api/AskJooby/1/Files/2)',
    )
    expect(neutraliseMarkdownImages('![c](https://jube.example/images/a.png "t")', origin)).toBe(
      '![c](https://jube.example/images/a.png "t")',
    )
  })

  it('still removes anything that only looks same origin', () => {
    const origin = 'https://jube.example'

    for (const url of [
      '//evil.example/x.png',
      '/\\evil.example/x.png',
      'https://jube.example.evil.example/x.png',
      'https://jube.example@evil.example/x.png',
      'http://jube.example/x.png',
      'javascript:alert',
      'data:image/svg+xml;base64,AAAA',
    ]) {
      expect(neutraliseMarkdownImages(`![x](${url})`, origin)).toBe('[image removed: x]')
    }

    expect(neutraliseMarkdownImages('![x][r]', origin)).toBe('[image removed: x]')
  })

  it('leaves ordinary links and text alone', () => {
    const text = 'a [link](https://example.com) and 1 < 2'

    expect(neutraliseMarkdownImages(text)).toBe(text)
  })
})

describe('svg code blocks', () => {
  const reply = 'Here:\n\n```svg\n<svg viewBox="0 0 1 1"></svg>\n```\n\nDone.'

  it('extracts every complete svg block', () => {
    expect(extractSvgBlocks(reply)).toEqual(['<svg viewBox="0 0 1 1"></svg>'])
    expect(extractSvgBlocks('```svg\n<svg></svg>\n```\n```svg\n<svg/>\n```')).toHaveLength(2)
  })

  it('removes complete blocks from the prose and leaves other fences alone', () => {
    expect(withoutSvgBlocks(reply)).not.toContain('<svg')
    expect(withoutSvgBlocks(reply)).toContain('Done.')
    expect(withoutSvgBlocks('```sql\nselect 1\n```')).toContain('select 1')
  })

  it('hides a block that is still streaming', () => {
    expect(withoutSvgBlocks('Here:\n```svg\n<svg viewBox="0')).toBe('Here:')
    expect(extractSvgBlocks('Here:\n```svg\n<svg viewBox="0')).toEqual([])
  })
})

describe('unwrapMarkdownBlocks', () => {
  it('unwraps a complete markdown fence so the inner markdown renders', () => {
    expect(unwrapMarkdownBlocks('a\n```markdown\n# Title\n- [ ] x\n```\nb')).toBe(
      'a\n# Title\n- [ ] x\nb',
    )
    expect(unwrapMarkdownBlocks('```md\n**hi**\n```')).toBe('**hi**')
  })

  it('keeps a longer fence whole so nested code survives', () => {
    const text = '````markdown\n```sql\nselect 1\n```\n````'

    expect(unwrapMarkdownBlocks(text)).toBe('```sql\nselect 1\n```')
  })

  it('drops the opening fence while the block is still streaming and leaves other fences', () => {
    expect(unwrapMarkdownBlocks('x\n```markdown\n# Ti')).toBe('x\n# Ti')
    expect(unwrapMarkdownBlocks('```sql\nselect 1\n```')).toBe('```sql\nselect 1\n```')
  })
})

const planDetail = JSON.stringify({
  revision: 3,
  reason: 'The first source had <nothing>',
  steps: [
    { number: 1, step: 'Find the counter', status: 'done', specialist: null },
    {
      number: 2,
      step: 'Read <b>its</b> settings',
      status: 'in_progress',
      specialist: 'model-risk',
    },
    { number: 3, step: 'Explain it', status: 'pending', specialist: null },
    { number: 4, step: 'Skip me', status: 'skipped', specialist: null },
    { number: 5, step: 'Stuck', status: 'blocked', specialist: null },
  ],
})

const returnedDetail = JSON.stringify({
  revision: 2,
  steps: [{ number: 1, step: 'Look it up', status: 'returned', specialist: 'model-risk' }],
})

describe('planHtml', () => {
  it('draws a returned step with its own mark and does not count it as done', () => {
    const html = planHtml(returnedDetail)!

    expect(html).toContain('jooby-plan-step-returned')
    expect(html).toContain('aria-label="Reported, to check"')
    expect(html).toContain('0 of 1 steps done')
  })

  it('draws each step with the mark of its status and counts done and skipped as progress', () => {
    const html = planHtml(planDetail)!

    expect(html).toContain('jooby-plan-step-done')
    expect(html).toContain('jooby-plan-step-in_progress')
    expect(html).toContain('jooby-plan-step-pending')
    expect(html).toContain('jooby-plan-step-skipped')
    expect(html).toContain('jooby-plan-step-blocked')
    expect(html).toContain('2 of 5 steps done')
    expect(html).toContain('Revision 3')
    expect(html).toContain('model-risk')
  })

  it('escapes every piece of text the model wrote', () => {
    const html = planHtml(planDetail)!

    expect(html).not.toContain('<b>its</b>')
    expect(html).toContain('Read &lt;b&gt;its&lt;/b&gt; settings')
    expect(html).toContain('The first source had &lt;nothing&gt;')
  })

  it('names each status for assistive technology in the supplied language', () => {
    const html = planHtml(planDetail, {
      title: 'Plan',
      progress: (done, total) => `${done}/${total}`,
      revision: (revision) => `R${revision}`,
      reason: (reason) => `Why: ${reason}`,
      status: {
        pending: 'Pas commencée',
        in_progress: 'En cours',
        done: 'Terminée',
        blocked: 'Bloquée',
        skipped: 'Ignorée',
        returned: 'Rapportée',
      },
    })!

    expect(html).toContain('aria-label="En cours"')
    expect(html).toContain('2/5')
    expect(html).toContain('R3')
  })

  it('shows no reason line when none was given', () => {
    const html = planHtml(
      JSON.stringify({ revision: 1, steps: [{ step: 'Only', status: 'pending' }] }),
    )!

    expect(html).not.toContain('jooby-plan-reason')
  })

  it('reads where the run has got to, and copes without it', () => {
    const plan = parsePlan(
      JSON.stringify({
        current: 2,
        auto: true,
        replan: true,
        changes: [{ number: 1, from: 'in_progress', to: 'done' }],
        steps: [
          { number: 1, step: 'A', status: 'done' },
          { number: 2, step: 'B', status: 'in_progress', check: 'B is shown' },
        ],
      }),
    )!

    expect(plan.current).toBe(2)
    expect(plan.auto).toBe(true)
    expect(plan.replan).toBe(true)
    expect(plan.changes).toEqual([{ number: 1, from: 'in_progress', to: 'done' }])
    expect(plan.steps[1]!.check).toBe('B is shown')

    const bare = parsePlan(JSON.stringify({ steps: [{ step: 'A', status: 'in_progress' }] }))!

    expect(bare.current).toBe(1)
    expect(bare.changes).toEqual([])
  })

  it('folds a plan once every step is settled', () => {
    const html = planHtml(
      JSON.stringify({
        steps: [
          { step: 'A', status: 'done' },
          { step: 'B', status: 'skipped' },
        ],
      }),
    )!

    expect(html).toContain('<details class="jooby-plan jooby-plan-settled">')
  })

  it('treats an unknown status as pending and refuses a detail that is not a plan', () => {
    expect(
      parsePlan(JSON.stringify({ steps: [{ step: 'A', status: 'halfway' }] }))!.steps[0]!.status,
    ).toBe('pending')
    expect(planHtml('not json')).toBeUndefined()
    expect(planHtml(JSON.stringify({ steps: [] }))).toBeUndefined()
    expect(planHtml(null)).toBeUndefined()
  })
})
