import { useState, useRef, useEffect } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { StateBadge } from '../components/StateBadge'
import { CommandButtons } from '../components/CommandButtons'

interface Snapshot {
  state: string
  position: number
  timestamp: string
}

async function fetchSnapshot(): Promise<Snapshot> {
  const res = await fetch('/api/machine/snapshot')
  if (!res.ok) throw new Error('Snapshot fetch failed')
  return res.json()
}

async function sendCommand(command: string) {
  await fetch('/api/machine/command', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ command }),
  })
}

// 33ms ≈ 30Hz — matches SignalR's position push rate, making bandwidth the
// visible difference rather than smoothness. 0 = paused.
const INTERVALS = [0, 33, 100, 500, 1000]

export function PollingPanel() {
  const [intervalMs, setIntervalMs] = useState(500)
  const [updateCount, setUpdateCount] = useState(0)
  const [updatesPerSec, setUpdatesPerSec] = useState(0)
  const queryClient = useQueryClient()

  const rateRef = useRef({ lastCount: 0, windowStart: Date.now() })

  const { data } = useQuery({
    queryKey: ['machine-snapshot'],
    queryFn: fetchSnapshot,
    refetchInterval: intervalMs === 0 ? false : intervalMs,
    staleTime: 0,
  })

  // Track updates and rate when data changes
  useEffect(() => {
    if (!data) return
    setUpdateCount((c) => {
      const next = c + 1
      const now = Date.now()
      const elapsed = (now - rateRef.current.windowStart) / 1000
      if (elapsed >= 1) {
        setUpdatesPerSec((next - rateRef.current.lastCount) / elapsed)
        rateRef.current = { lastCount: next, windowStart: now }
      }
      return next
    })
  }, [data])

  const handleCommand = async (command: string) => {
    await sendCommand(command)
    // Immediately re-fetch so the UI reflects the command
    queryClient.invalidateQueries({ queryKey: ['machine-snapshot'] })
  }

  return (
    <div className="panel polling">
      <h3>REST Polling</h3>

      <StateBadge state={data?.state ?? 'Unknown'} />
      <div className="position">
        Position: <strong>{data?.position.toFixed(4) ?? '—'}</strong>
      </div>
      <div className="stats">
        Updates: {updateCount} | {updatesPerSec.toFixed(1)} /s
      </div>

      <div className="interval-row">
        Poll interval:
        <select
          value={intervalMs}
          onChange={(e) => setIntervalMs(Number(e.target.value))}
        >
          {INTERVALS.map((ms) => (
            <option key={ms} value={ms}>{ms === 0 ? 'paused' : `${ms} ms`}</option>
          ))}
        </select>
      </div>

      <CommandButtons
        onStart={() => handleCommand('start')}
        onStop={() => handleCommand('stop')}
        onCalibrate={() => handleCommand('calibrate')}
        onFault={() => handleCommand('fault')}
        onClear={() => handleCommand('clear')}
      />

      <div style={{ fontSize: '.8rem', color: '#999', marginTop: '.5rem' }}>
        {intervalMs === 0
          ? 'Polling paused — last snapshot frozen.'
          : `Note: diagnostic bursts happen at 200Hz inside the machine. Polling at ${intervalMs}ms
        will capture roughly 1 in ${Math.round(200 / (1000 / intervalMs))} diagnostic
        events — SignalR receives them all.`}
      </div>
    </div>
  )
}
