import { useEffect, useRef, useState, useCallback } from 'react'
import {
  HubConnectionBuilder,
  HubConnection,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr'

export interface MachineState {
  state: string
  previous?: string
  timestamp: string
}

export interface MotorPosition {
  position: number
  timestamp: string
}

export interface DiagnosticSample {
  sensorId: string
  value: number
  timestamp: string
}

export interface SignalRData {
  connectionState: HubConnectionState
  machineState: MachineState | null
  motorPosition: MotorPosition | null
  diagnosticLog: DiagnosticSample[]
  updateCount: number
  updatesPerSec: number
  sendCommand: (method: string) => Promise<void>
}

const MAX_DIAG = 20

export function useSignalR(hubUrl: string): SignalRData {
  const connectionRef = useRef<HubConnection | null>(null)
  const [connectionState, setConnectionState] = useState<HubConnectionState>(
    HubConnectionState.Disconnected
  )
  const [machineState, setMachineState] = useState<MachineState | null>(null)
  const [motorPosition, setMotorPosition] = useState<MotorPosition | null>(null)
  const [diagnosticLog, setDiagnosticLog] = useState<DiagnosticSample[]>([])
  const [updateCount, setUpdateCount] = useState(0)
  const [updatesPerSec, setUpdatesPerSec] = useState(0)

  // Rate tracking
  const rateRef = useRef({ lastCount: 0, windowStart: Date.now() })

  const trackUpdate = useCallback(() => {
    setUpdateCount((c) => {
      const now = Date.now()
      const elapsed = (now - rateRef.current.windowStart) / 1000
      if (elapsed >= 1) {
        const rate = (c - rateRef.current.lastCount) / elapsed
        setUpdatesPerSec(rate)
        rateRef.current = { lastCount: c, windowStart: now }
      }
      return c + 1
    })
  }, [])

  useEffect(() => {
    const connection = new HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build()

    connectionRef.current = connection

    connection.on('machineState', (data: MachineState) => {
      setMachineState(data)
    })

    connection.on('motorPosition', (data: MotorPosition) => {
      setMotorPosition(data)
      trackUpdate()
    })

    connection.on('diagnosticSample', (data: DiagnosticSample) => {
      setDiagnosticLog((prev) => {
        const next = [...prev, data]
        return next.length > MAX_DIAG ? next.slice(next.length - MAX_DIAG) : next
      })
    })

    connection.onreconnecting(() => setConnectionState(HubConnectionState.Reconnecting))
    connection.onreconnected(() => setConnectionState(HubConnectionState.Connected))
    connection.onclose(() => setConnectionState(HubConnectionState.Disconnected))

    connection.start().then(() => {
      setConnectionState(HubConnectionState.Connected)
    }).catch((err) => {
      console.error('SignalR connection failed:', err)
    })

    return () => {
      connection.stop()
    }
  }, [hubUrl, trackUpdate])

  const sendCommand = useCallback(async (method: string) => {
    if (connectionRef.current?.state === HubConnectionState.Connected) {
      await connectionRef.current.invoke(method)
    }
  }, [])

  return {
    connectionState,
    machineState,
    motorPosition,
    diagnosticLog,
    updateCount,
    updatesPerSec,
    sendCommand,
  }
}
