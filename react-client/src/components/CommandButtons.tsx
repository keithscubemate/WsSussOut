interface Props {
  onStart: () => void
  onStop: () => void
  onCalibrate: () => void
  onFault: () => void
  onClear: () => void
}

export function CommandButtons({ onStart, onStop, onCalibrate, onFault, onClear }: Props) {
  return (
    <div className="buttons">
      <button onClick={onStart}>Start</button>
      <button onClick={onStop}>Stop</button>
      <button onClick={onCalibrate}>Calibrate</button>
      <button onClick={onFault} className="btn-danger">Fault</button>
      <button onClick={onClear}>Clear Fault</button>
    </div>
  )
}
