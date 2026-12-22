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

export interface AskJoobyExample {
  area: string
  ask: string
  evidence: RegExp
  route?: RegExp
}

export const askJoobyExamples: AskJoobyExample[] = [
  {
    area: 'models',
    ask: 'List the models configured on this platform by name.',
    evidence: /Inline Script Events/,
  },
  {
    area: 'case workflows',
    ask: 'Describe the case workflow for the detailed account transactions model: its statuses, actions and who can use them.',
    evidence: /First Line Review|Gated Review|Not Fraudulent/,
  },
  {
    area: 'cases',
    ask: 'Find case SMK-CL-ALL-DONE-01 and tell me where it stands.',
    evidence: /status|priority|open|closed/i,
  },
  {
    area: 'sanctions',
    ask: 'Which sanctions lists do we screen against and how many entries does each have?',
    evidence: /SDN|BOE|US Restricted Parties/,
  },
  {
    area: 'calculation',
    ask: 'Three deposits of 9,900, 9,850 and 9,950 were made against a 10,000 threshold. As a percentage of the threshold, how far below it is each one?',
    evidence: /1\.50?\s?%/,
    route: /Passing the yoke to [^.]*Calculation Desk/,
  },
  {
    area: 'arithmetic',
    ask: 'A customer paid in 4,200, 3,150 and 2,975 this week. What do those come to altogether?',
    evidence: /10,?325/,
    route: /Passing the yoke to [^.]*Calculation Desk/,
  },
  {
    area: 'documentation',
    ask: 'What is a TTL Counter and when would I use one in a rule?',
    evidence: /time to live|expire|window|decrement/i,
  },
]
