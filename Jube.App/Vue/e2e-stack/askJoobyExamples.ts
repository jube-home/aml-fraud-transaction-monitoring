export interface AskJoobyExample {
  area: string
  ask: string
  evidence: RegExp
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
    ask: 'Three deposits of 9,900, 9,850 and 9,950 were made against a 10,000 threshold. How far below it is each one?',
    evidence: /1\.5\s?%/,
  },
  {
    area: 'documentation',
    ask: 'What is a TTL Counter and when would I use one in a rule?',
    evidence: /time to live|expire|window|decrement/i,
  },
]
