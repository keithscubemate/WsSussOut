function stateCss(state: string) {
  switch (state.toLowerCase()) {
    case 'idle':        return 'state-idle'
    case 'running':     return 'state-running'
    case 'calibrating': return 'state-calibrating'
    case 'fault':       return 'state-fault'
    default:            return 'state-unknown'
  }
}

export function StateBadge({ state }: { state: string }) {
  return <span className={`state-badge ${stateCss(state)}`}>{state}</span>
}
