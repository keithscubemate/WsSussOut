import { useSignalR } from '../hooks/useSignalR'
import { StateBadge } from '../components/StateBadge'
import { CommandButtons } from '../components/CommandButtons'
import { HubConnectionState } from '@microsoft/signalr'

interface Props {
  hubUrl?: string
}

export function SignalRPanel({ hubUrl = '/hubs/machine' }: Props) {
  const {
    connectionState,
    machineState,
    motorPosition,
    diagnosticLog,
    updateCount,
    updatesPerSec,
    sendCommand,
  } = useSignalR(hubUrl)

  const connLabel =
    connectionState === HubConnectionState.Connected ? '🟢 Connected'
    : connectionState === HubConnectionState.Reconnecting ? '🟡 Reconnecting'
    : '🔴 Disconnected'

  return (
    <div className="panel signalr">
      <h3>SignalR (live push)</h3>
      <div style={{ fontSize: '.8rem', marginBottom: '.5rem', color: '#555' }}>{connLabel}</div>

      <StateBadge state={machineState?.state ?? 'Unknown'} />
      <div className="position">
        Position: <strong>{motorPosition?.position.toFixed(4) ?? '—'}</strong>
      </div>
      <div className="stats">
        Updates: {updateCount} | {updatesPerSec.toFixed(1)} /s
      </div>

      <CommandButtons
        onStart={() => sendCommand('StartMachine')}
        onStop={() => sendCommand('StopMachine')}
        onCalibrate={() => sendCommand('StartCalibration')}
        onFault={() => sendCommand('TriggerFault')}
        onClear={() => sendCommand('ClearFault')}
      />

      <h4>Diagnostic Log (last {diagnosticLog.length})</h4>
      <div className="diag-log">
        {diagnosticLog.length === 0 && (
          <div style={{ color: '#999' }}>No diagnostics yet — trigger Calibrate to see burst</div>
        )}
        {[...diagnosticLog].reverse().map((entry, i) => (
          <div key={i} className="diag-entry">
            [{new Date(entry.timestamp).toISOString().slice(11, 23)}] {entry.sensorId}:{' '}
            {entry.value.toFixed(4)}
          </div>
        ))}
      </div>
    </div>
  )
}
